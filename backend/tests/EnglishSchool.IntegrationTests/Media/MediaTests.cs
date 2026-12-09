using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Media.Domain;
using EnglishSchool.Modules.Media.Infrastructure;
using EnglishSchool.SharedKernel.Outbox;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.IntegrationTests.Media;

/// <summary>Creating videos, the local TUS upload, and Bunny webhooks: signatures, repeats and processing.</summary>
public sealed class MediaTests(ApiFactory factory) : IAsyncLifetime
{
    private const string Videos = "/api/v1/media/videos";
    private const string Webhook = "/api/v1/media/webhooks/bunny";
    private const string Secret = "test-webhook-secret";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    // ---- Local host (development and tests) ----

    [Fact]
    public async Task Admin_creates_a_video_and_gets_a_local_upload_ticket()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);

        var response = await admin.PostAsync(Videos, new { title = "Greetings" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("video").GetProperty("status").GetString().ShouldBe("Uploading");
        var upload = body.GetProperty("upload");
        upload.GetProperty("endpoint").GetString().ShouldBe("/api/v1/media/local-uploads");
        upload.GetProperty("metadata").GetProperty("videoId").GetString()
            .ShouldBe(body.GetProperty("video").GetProperty("id").GetGuid().ToString());
    }

    [Fact]
    public async Task A_resumable_local_upload_ends_with_a_ready_video_and_one_event()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var videoId = await CreateLocalVideoAsync(admin);
        var data = Encoding.ASCII.GetBytes(new string('v', 1000));

        var create = await Tus(admin, HttpMethod.Post, "/api/v1/media/local-uploads", null,
            ("Upload-Length", "1000"), ("Upload-Metadata", $"videoId {Convert.ToBase64String(Encoding.UTF8.GetBytes(videoId.ToString()))}"));
        create.StatusCode.ShouldBe(HttpStatusCode.Created);
        var location = create.Headers.Location!.ToString();

        (await Tus(admin, HttpMethod.Patch, location, data[..400], ("Upload-Offset", "0"))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var head = await admin.Http.SendAsync(new HttpRequestMessage(HttpMethod.Head, location), Ct);
        head.Headers.GetValues("Upload-Offset").Single().ShouldBe("400"); // resume point
        (await Tus(admin, HttpMethod.Patch, location, data[400..], ("Upload-Offset", "999")))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict); // wrong offset
        (await Tus(admin, HttpMethod.Patch, location, data[400..], ("Upload-Offset", "400"))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var eventId = await SingleWebhookEventAsync("local");
        await ProcessAsync(factory, eventId);
        await ProcessAsync(factory, eventId); // a retried job changes nothing

        (await StatusAsync(admin, videoId)).ShouldBe("Ready");
        (await OutboxCountAsync("VideoReady")).ShouldBe(1);
        (await Tus(admin, HttpMethod.Patch, location, data[..1], ("Upload-Offset", "1000")))
            .StatusCode.ShouldBe(HttpStatusCode.NotFound); // finished videos take no more bytes
    }

    [Fact]
    public async Task The_bunny_webhook_does_not_exist_while_the_local_host_is_in_use()
    {
        var response = await new ApiClient(factory.CreateClient()).PostWithoutAntiforgeryAsync(Webhook, new { VideoGuid = "x", Status = 3 });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Only_admins_may_create_videos()
    {
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(factory);
        var tutor = await TestStaff.SignedInTutorAsync(factory, admin);

        (await tutor.PostAsync(Videos, new { title = "x" })).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await new ApiClient(factory.CreateClient()).PostAsync(Videos, new { title = "x" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---- Bunny ----

    [Fact]
    public async Task With_bunny_the_ticket_carries_a_signature_and_never_the_api_key()
    {
        using var bunny = BunnyHost(new FakeBunny("new-guid", 0, 0));
        var (admin, _, _) = await TestStaff.SignedInAdminAsync(bunny);

        var response = await admin.PostAsync(Videos, new { title = "Greetings" });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        raw.ShouldNotContain("bunny-api-key");
        var upload = JsonDocument.Parse(raw).RootElement.GetProperty("upload");
        upload.GetProperty("endpoint").GetString().ShouldBe("https://video.bunnycdn.com/tusupload");
        var headers = upload.GetProperty("headers");
        headers.GetProperty("VideoId").GetString().ShouldBe("new-guid");
        headers.GetProperty("AuthorizationSignature").GetString().ShouldBe(BunnyVideoHost.UploadSignature(
            "77", "bunny-api-key", headers.GetProperty("AuthorizationExpire").GetString()!, "new-guid"));
    }

    [Fact]
    public async Task A_webhook_with_a_bad_or_missing_signature_is_refused_and_not_stored()
    {
        using var bunny = BunnyHost(new FakeBunny("abc", 3, 60));
        var client = bunny.CreateClient();
        var body = Notice("abc", 3);

        (await PostWebhookAsync(client, body, signature: null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await PostWebhookAsync(client, body, BunnyWebhookReader.Sign(body, "wrong-secret"))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await PostWebhookAsync(client, Notice("abc", 5), BunnyWebhookReader.Sign(body, Secret))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        (await WebhookCountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task A_repeated_webhook_is_acknowledged_but_stored_and_applied_once()
    {
        using var bunny = BunnyHost(new FakeBunny("abc", 3, 125));
        var videoId = await InsertVideoAsync("bunny", "abc");
        var client = bunny.CreateClient();
        var body = Notice("abc", 3);

        (await PostWebhookAsync(client, body, BunnyWebhookReader.Sign(body, Secret))).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostWebhookAsync(client, body, BunnyWebhookReader.Sign(body, Secret))).StatusCode.ShouldBe(HttpStatusCode.OK);

        var eventId = await SingleWebhookEventAsync("bunny");
        await ProcessAsync(bunny, eventId);
        await ProcessAsync(bunny, eventId);

        await using var scope = factory.Services.CreateAsyncScope();
        var video = await scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>().Videos.SingleAsync(v => v.Id == videoId, Ct);
        video.Status.ShouldBe(VideoStatus.Ready);
        video.DurationSeconds.ShouldBe(125); // read from Bunny's API, not the notice
        (await OutboxCountAsync("VideoReady")).ShouldBe(1);
    }

    [Fact]
    public async Task Notices_out_of_order_never_move_a_ready_video_back()
    {
        using var bunny = BunnyHost(new FakeBunny("abc", 3, 30));
        var videoId = await InsertVideoAsync("bunny", "abc");
        var client = bunny.CreateClient();

        foreach (var status in new[] { 3, 2, 5 })
        {
            var body = Notice("abc", status);
            (await PostWebhookAsync(client, body, BunnyWebhookReader.Sign(body, Secret))).StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var ids = await scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>().WebhookEvents
                .OrderBy(e => e.ReceivedAt).Select(e => e.Id).ToListAsync(Ct);
            foreach (var id in ids)
            {
                await ProcessAsync(bunny, id);
            }
        }

        await using var read = factory.Services.CreateAsyncScope();
        (await read.ServiceProvider.GetRequiredService<MediaModuleDbContext>().Videos.SingleAsync(v => v.Id == videoId, Ct))
            .Status.ShouldBe(VideoStatus.Ready);
        (await OutboxCountAsync("VideoFailed")).ShouldBe(0);
    }

    [Fact]
    public async Task A_notice_for_an_unknown_video_is_stored_and_ignored()
    {
        using var bunny = BunnyHost(new FakeBunny("ghost", 3, 1));
        var body = Notice("ghost", 3);

        (await PostWebhookAsync(bunny.CreateClient(), body, BunnyWebhookReader.Sign(body, Secret))).StatusCode.ShouldBe(HttpStatusCode.OK);
        await ProcessAsync(bunny, await SingleWebhookEventAsync("bunny"));

        (await OutboxCountAsync("VideoReady")).ShouldBe(0);
    }

    // ---- helpers ----

    [Fact]
    public async Task The_sweep_processes_notices_whose_job_never_ran_and_leaves_recent_ones()
    {
        var staleVideo = await InsertVideoAsync(LocalVideoHost.ProviderName, "stale-video");
        var freshVideo = await InsertVideoAsync(LocalVideoHost.ProviderName, "fresh-video");
        var now = DateTimeOffset.UtcNow;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>();
            db.WebhookEvents.Add(WebhookEvent.Receive(
                LocalVideoHost.ProviderName, "stale-video:ready", LocalVideoHost.ReadyPayload("stale-video"), now.AddHours(-1)));
            db.WebhookEvents.Add(WebhookEvent.Receive(
                LocalVideoHost.ProviderName, "fresh-video:ready", LocalVideoHost.ReadyPayload("fresh-video"), now));
            await db.SaveChangesAsync(Ct);
        }

        int swept;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            swept = await scope.ServiceProvider.GetRequiredService<WebhookSweep>().RunAsync(Ct);
        }

        swept.ShouldBe(1);
        await using var check = factory.Services.CreateAsyncScope();
        var media = check.ServiceProvider.GetRequiredService<MediaModuleDbContext>();
        (await media.Videos.SingleAsync(v => v.Id == staleVideo, Ct)).Status.ShouldBe(VideoStatus.Ready);
        (await media.Videos.SingleAsync(v => v.Id == freshVideo, Ct)).Status.ShouldBe(VideoStatus.Uploading);
        (await media.WebhookEvents.SingleAsync(e => e.Reference == "fresh-video:ready", Ct)).ProcessedAt.ShouldBeNull();

        // Running it again finds nothing: processed notices are never picked up twice.
        await using var again = factory.Services.CreateAsyncScope();
        (await again.ServiceProvider.GetRequiredService<WebhookSweep>().RunAsync(Ct)).ShouldBe(0);
    }

    private WebApplicationFactory<Program> BunnyHost(FakeBunny fake) =>
        factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("Media:Provider", "Bunny");
            b.UseSetting("Media:Bunny:LibraryId", "77");
            b.UseSetting("Media:Bunny:ApiKey", "bunny-api-key");
            b.UseSetting("Media:Bunny:WebhookSecret", Secret);
            b.ConfigureTestServices(s =>
                s.AddHttpClient<IVideoHost, BunnyVideoHost>().ConfigurePrimaryHttpMessageHandler(() => fake));
        });

    private static string Notice(string guid, int status) =>
        $$"""{"VideoLibraryId":77,"VideoGuid":"{{guid}}","Status":{{status}}}""";

    private static async Task<HttpResponseMessage> PostWebhookAsync(HttpClient client, string body, string? signature)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Webhook)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (signature is not null)
        {
            request.Headers.Add(BunnyWebhookReader.SignatureHeader, signature);
        }

        return await client.SendAsync(request, Ct);
    }

    private static async Task<Guid> CreateLocalVideoAsync(ApiClient admin)
    {
        var response = await admin.PostAsync(Videos, new { title = "Greetings" });
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("video").GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> Tus(ApiClient client, HttpMethod method, string path, byte[]? data, params (string Name, string Value)[] headers)
    {
        var all = headers.Append(("Tus-Resumable", "1.0.0")).ToArray();
        return await client.SendRawAsync(method, path, data, "application/offset+octet-stream", all);
    }

    private static async Task<string> StatusAsync(ApiClient admin, Guid videoId) =>
        (await admin.Http.GetFromJsonAsync<JsonElement>($"{Videos}/{videoId}", Ct)).GetProperty("status").GetString()!;

    private async Task<Guid> InsertVideoAsync(string provider, string providerVideoId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>();
        var video = Video.Create(Guid.CreateVersion7(), provider, providerVideoId, "Lesson", Guid.CreateVersion7(), DateTimeOffset.UtcNow);
        db.Videos.Add(video);
        await db.SaveChangesAsync(Ct);
        return video.Id;
    }

    private async Task<Guid> SingleWebhookEventAsync(string provider)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>().WebhookEvents
            .Where(e => e.Provider == provider).Select(e => e.Id).SingleAsync(Ct);
    }

    private async Task<int> WebhookCountAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>().WebhookEvents.CountAsync(Ct);
    }

    private async Task<int> OutboxCountAsync(string eventName)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<MediaModuleDbContext>().Set<OutboxMessage>()
            .CountAsync(m => m.Type.Contains(eventName), Ct);
    }

    /// <summary>Runs the Hangfire job body directly (the job server is off in tests).</summary>
    private static async Task ProcessAsync(WebApplicationFactory<Program> host, Guid eventId)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WebhookProcessor>().ProcessAsync(eventId, Ct);
    }

    /// <summary>Stands in for Bunny's API: creating a video and reading one.</summary>
    private sealed class FakeBunny(string guid, int status, int length) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Headers.GetValues("AccessKey").Single().ShouldBe("bunny-api-key");
            var json = JsonSerializer.Serialize(new { guid, status, length });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
            });
        }
    }
}
