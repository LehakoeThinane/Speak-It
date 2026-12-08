using EnglishSchool.Api;
using EnglishSchool.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddHostServices();
foreach (var module in ModuleRegistry.All)
{
    module.AddServices(builder.Services, builder.Configuration);
}

var app = builder.Build();

if (args is ["seed-admin", var adminEmail])
{
    return await AdminSeeder.RunAsync(app, adminEmail);
}

app.UseHostPipeline();

var api = app.MapGroup("/api/v1").AddEndpointFilter<AntiforgeryFilter>();
api.MapAntiforgeryEndpoint();
foreach (var module in ModuleRegistry.All)
{
    module.MapEndpoints(api);
}

app.MapHostEndpoints();

await app.RunAsync();
return 0;

/// <summary>Entry point. Public and partial so integration tests can use <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>
#pragma warning disable CA1515 // Must be public for WebApplicationFactory in the test project.
public partial class Program;
#pragma warning restore CA1515
