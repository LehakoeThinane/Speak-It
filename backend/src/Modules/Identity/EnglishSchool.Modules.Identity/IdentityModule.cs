using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.Modules.Identity.Features.AcceptStaffInvitation;
using EnglishSchool.Modules.Identity.Features.AddChild;
using EnglishSchool.Modules.Identity.Features.InviteStaff;
using EnglishSchool.Modules.Identity.Features.ListStaff;
using EnglishSchool.Modules.Identity.Features.ResendStaffInvitation;
using EnglishSchool.Modules.Identity.Features.ConfirmEmail;
using EnglishSchool.Modules.Identity.Features.GetLearner;
using EnglishSchool.Modules.Identity.Features.GetRegistrationOptions;
using EnglishSchool.Modules.Identity.Features.ResetChildPin;
using EnglishSchool.Modules.Identity.Features.RegisterAdult;
using EnglishSchool.Modules.Identity.Features.RegisterGuardian;
using EnglishSchool.Modules.Identity.Features.ForgotPassword;
using EnglishSchool.Modules.Identity.Features.GetMe;
using EnglishSchool.Modules.Identity.Features.ResendConfirmation;
using EnglishSchool.Modules.Identity.Features.ResetPassword;
using EnglishSchool.Modules.Identity.Features.SignIn;
using EnglishSchool.Modules.Identity.Features.SignInChild;
using EnglishSchool.Modules.Identity.Features.TwoFactor;
using EnglishSchool.Modules.Identity.Features.SignOut;
using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Modules;
using EnglishSchool.SharedKernel.Outbox;
using EnglishSchool.SharedKernel.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EnglishSchool.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public string Name => IdentityModuleDbContext.Schema;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddIdentityModule(configuration);

    public void MapEndpoints(IEndpointRouteBuilder api) => api.MapIdentityEndpoints();
}

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database") ?? string.Empty;

        services.AddOptions<IdentityModuleOptions>()
            .Bind(configuration.GetSection(IdentityModuleOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.TryAddScoped<ICurrentAccount, ClaimsCurrentAccount>();

        services.AddDbContext<IdentityModuleDbContext>((sp, options) =>
            options.UseIdentityDatabase(connectionString).UseOutbox(sp));
        services.AddModuleDatabase<IdentityModuleDbContext>();
        services.AddModuleOutbox<IdentityModuleDbContext>();
        services.AddIdentityStores();
        services.AddSessions();

        services.AddScoped<IIdentityModule, IdentityModuleApi>();
        services.AddScoped<HolderRegistration>();
        services.AddScoped<RegisterAdultHandler>();
        services.AddScoped<RegisterGuardianHandler>();
        services.AddScoped<ConfirmEmailHandler>();
        services.AddScoped<ResendConfirmationHandler>();
        services.AddScoped<SignInHandler>();
        services.AddScoped<SignInChildHandler>();
        services.AddScoped<ForgotPasswordHandler>();
        services.AddScoped<ResetPasswordHandler>();
        services.AddScoped<GetMeHandler>();
        services.AddScoped<AddChildHandler>();
        services.AddScoped<GetLearnerHandler>();
        services.AddScoped<ResetChildPinHandler>();
        services.AddScoped<GetRegistrationOptionsHandler>();
        services.AddScoped<InviteStaffHandler>();
        services.AddScoped<ResendStaffInvitationHandler>();
        services.AddScoped<AcceptStaffInvitationHandler>();
        services.AddScoped<ListStaffHandler>();

        // Identity owns roles and two-factor, so it defines the shared staff policies: the right role AND a session
        // that was signed in with two-factor. A staff session without it can only reach two-factor set-up.
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthPolicies.Admin, p => p.RequireAuthenticatedUser().RequireRole(Roles.Admin)
                .RequireClaim(TwoFactorClaim.Type, TwoFactorClaim.Value))
            .AddPolicy(AuthPolicies.Staff, p => p.RequireAuthenticatedUser().RequireRole(Roles.Admin, Roles.Tutor)
                .RequireClaim(TwoFactorClaim.Type, TwoFactorClaim.Value));
        services.AddScoped<TwoFactorSignInHandler>();
        services.AddScoped<TwoFactorSetupHandler>();
        services.AddHostedService<DevelopmentSeeder>(); // after the Host's migrator; no-op unless enabled
        services.AddValidatorsFromAssemblyContaining<IdentityModule>(includeInternalTypes: true);

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth");
        auth.MapGetRegistrationOptions();
        auth.MapRegisterAdult();
        auth.MapRegisterGuardian();
        auth.MapConfirmEmail();
        auth.MapResendConfirmation();
        auth.MapSignIn();
        auth.MapSignInChild();
        auth.MapSignOut();
        auth.MapForgotPassword();
        auth.MapResetPassword();
        auth.MapAcceptStaffInvitation();
        auth.MapTwoFactorSignIn();
        auth.MapTwoFactorSetup();
        api.MapGetMe();

        var learners = api.MapGroup("/learners").WithTags("Learners");
        learners.MapAddChild();
        learners.MapGetLearner();
        learners.MapResetChildPin();

        var staff = api.MapGroup("/staff").WithTags("Staff");
        staff.MapInviteStaff();
        staff.MapListStaff();
        staff.MapResendStaffInvitation();
        return api;
    }
}
