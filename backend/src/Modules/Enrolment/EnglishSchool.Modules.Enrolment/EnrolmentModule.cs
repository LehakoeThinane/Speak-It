using System.ComponentModel.DataAnnotations;
using EnglishSchool.Modules.Enrolment.Contracts;
using EnglishSchool.Modules.Enrolment.Features;
using EnglishSchool.Modules.Enrolment.Infrastructure;
using EnglishSchool.SharedKernel.Modules;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.Modules.Enrolment;

/// <summary>
/// Enrolments, trials and access windows. The only module that answers "may this learner open this item?"
/// (CLAUDE.md); Billing (Stage 4) will feed paid access into it.
/// </summary>
public sealed class EnrolmentModule : IModule
{
    public string Name => EnrolmentModuleDbContext.Schema;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddEnrolmentModule(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var enrolments = api.MapGroup("/enrolments")
            .WithTags("Enrolment")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        enrolments.MapEnrolmentEndpoints();
    }
}

/// <summary>Settings under <c>Enrolment</c>.</summary>
public sealed class EnrolmentOptions
{
    public const string Section = "Enrolment";

    /// <summary>Length of the free trial (hld default: 14 days).</summary>
    [Range(1, 60)]
    public int TrialDays { get; set; } = 14;

    /// <summary>How long before the end the "your trial ends soon" email goes out.</summary>
    [Range(1, 14)]
    public int TrialEndingNoticeDays { get; set; } = 2;
}

public static class EnrolmentModuleExtensions
{
    public static IServiceCollection AddEnrolmentModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ?? string.Empty;

        services.AddOptions<EnrolmentOptions>()
            .Bind(configuration.GetSection(EnrolmentOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddDbContext<EnrolmentModuleDbContext>((sp, options) =>
            options.UseEnrolmentDatabase(connectionString).UseOutbox(sp));
        services.AddModuleDatabase<EnrolmentModuleDbContext>();
        services.AddModuleOutbox<EnrolmentModuleDbContext>();

        services.AddScoped<EnrolmentHandler>();
        services.AddScoped<TrialTimer>();
        services.AddHostedService<EnrolmentRecurringJobs>();
        services.AddScoped<IEnrolmentModule, EnrolmentModuleApi>();
        services.AddValidatorsFromAssemblyContaining<EnrolmentModule>(includeInternalTypes: true);
        return services;
    }
}
