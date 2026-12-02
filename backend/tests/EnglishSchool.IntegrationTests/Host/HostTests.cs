using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.IntegrationTests.Host;

public sealed class HostTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Liveness_is_healthy()
    {
        var response = await _client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Readiness_checks_postgres_and_is_healthy()
    {
        var response = await _client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Readiness_is_unhealthy_when_postgres_is_unreachable()
    {
        using var broken = factory.WithWebHostBuilder(b => b
            .UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=1;Username=x;Password=x;Timeout=1")
            .UseSetting("Database:MigrateOnStartup", "false"));
        using var client = broken.CreateClient();

        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Unknown_api_route_returns_problem_details_404()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/does-not-exist", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = await ReadJsonAsync(response);
        problem.GetProperty("code").GetString().ShouldBe("api.not_found");
        problem.GetProperty("correlationId").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Unhandled_exception_returns_problem_details_500_without_internal_details()
    {
        using var throwing = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<IAntiforgery, ThrowingAntiforgery>()));
        using var client = throwing.CreateClient();

        var response = await client.GetAsync(new Uri("/api/v1/antiforgery", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldNotContain(ThrowingAntiforgery.SecretMessage);
        body.ShouldNotContain("at EnglishSchool");
        var problem = JsonDocument.Parse(body).RootElement;
        problem.GetProperty("code").GetString().ShouldBe("server.error");
        response.Headers.Contains("X-Correlation-Id").ShouldBeTrue();
    }

    [Fact]
    public async Task Correlation_id_is_echoed_when_safe()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-Id", "abc-123_x.y");

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        response.Headers.GetValues("X-Correlation-Id").Single().ShouldBe("abc-123_x.y");
    }

    [Fact]
    public async Task Unsafe_correlation_id_is_replaced()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.TryAddWithoutValidation("X-Correlation-Id", "bad value; drop table");

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        var id = response.Headers.GetValues("X-Correlation-Id").Single();
        id.ShouldNotBe("bad value; drop table");
        id.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Security_headers_are_set_on_api_responses()
    {
        var response = await _client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        response.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
        response.Headers.GetValues("X-Frame-Options").Single().ShouldBe("DENY");
        response.Headers.GetValues("Referrer-Policy").Single().ShouldBe("strict-origin-when-cross-origin");
        response.Headers.GetValues("Content-Security-Policy").Single().ShouldBe("default-src 'none'; frame-ancestors 'none'");
    }

    [Fact]
    public async Task OpenApi_document_is_served()
    {
        var response = await _client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var doc = await ReadJsonAsync(response);
        doc.GetProperty("paths").TryGetProperty("/api/v1/antiforgery", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Scalar_ui_is_not_exposed_outside_development()
    {
        var response = await _client.GetAsync(new Uri("/scalar", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Antiforgery_endpoint_returns_a_token_and_sets_the_cookie()
    {
        var response = await _client.GetAsync(new Uri("/api/v1/antiforgery", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        body.GetProperty("headerName").GetString().ShouldBe("X-XSRF-TOKEN");
        body.GetProperty("token").GetString().ShouldNotBeNullOrEmpty();
        response.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith("es_xsrf=", StringComparison.Ordinal));
        response.Headers.CacheControl?.NoStore.ShouldBeTrue();
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private sealed class ThrowingAntiforgery : IAntiforgery
    {
        public const string SecretMessage = "secret-internal-detail";

        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext) => throw new InvalidOperationException(SecretMessage);

        public AntiforgeryTokenSet GetTokens(HttpContext httpContext) => throw new InvalidOperationException(SecretMessage);

        public Task<bool> IsRequestValidAsync(HttpContext httpContext) => throw new InvalidOperationException(SecretMessage);

        public Task ValidateRequestAsync(HttpContext httpContext) => throw new InvalidOperationException(SecretMessage);

        public void SetCookieTokenAndHeader(HttpContext httpContext) => throw new InvalidOperationException(SecretMessage);
    }
}
