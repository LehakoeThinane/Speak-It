using System.Net.Http.Json;
using System.Text.Json;
using EnglishSchool.IntegrationTests.Infrastructure;
using EnglishSchool.Modules.Catalogue.Infrastructure.Demo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace EnglishSchool.IntegrationTests.Catalogue;

/// <summary>The development demo courses publish through the domain rules, appear in the catalogue, and seed once.</summary>
public sealed class DemoCourseTests(ApiFactory factory) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Demo_courses_are_published_once_and_learners_can_browse_them()
    {
        await SeedAsync();
        await SeedAsync(); // a restart changes nothing

        var api = new ApiClient(factory.CreateClient());
        var email = await TestUsers.ConfirmedAdultAsync(factory, api);
        (await api.PostAsync("/api/v1/auth/sign-in", new { email, password = TestUsers.Password, rememberMe = false }))
            .EnsureSuccessStatusCode();

        var courses = await api.Http.GetFromJsonAsync<JsonElement>("/api/v1/courses", Ct);
        courses.EnumerateArray().Select(c => c.GetProperty("slug").GetString())
            .ShouldBe(DemoCourses.All.Select(d => d.Slug), ignoreOrder: true);
    }

    [Fact]
    public async Task Demo_courses_refuse_to_seed_in_production()
    {
        await Should.ThrowAsync<InvalidOperationException>(() => SeedAsync(Environments.Production));
    }

    private async Task SeedAsync(string environmentName = "Development")
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:SeedDevelopmentData"] = "true" })
            .Build();
        var seeder = new DemoCourseSeeder(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            configuration,
            new FakeEnvironment(environmentName),
            TimeProvider.System,
            NullLogger<DemoCourseSeeder>.Instance);
        await seeder.StartAsync(Ct);
    }

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "EnglishSchool.Api";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
