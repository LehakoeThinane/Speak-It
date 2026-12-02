using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Threading.RateLimiting;
using EnglishSchool.SharedKernel.Endpoints;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>Bound from <c>RateLimiting</c>. Tunable because schools and families share one IP.</summary>
internal sealed class RateLimitingOptions
{
    public const string Section = "RateLimiting";

    [Range(1, 10_000)]
    public int AuthPermitLimit { get; set; } = 20;

    [Range(1, 3_600)]
    public int AuthWindowSeconds { get; set; } = 60;
}

internal static class RateLimiting
{
    /// <summary>
    /// The <see cref="RateLimitPolicies.Auth"/> policy: a sliding window per client IP. Per-user protection comes from
    /// Identity lockout (see CLAUDE.md, settled decision 4). The limiter never reads the request body.
    /// </summary>
    public static IServiceCollection AddHostRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services.AddRateLimiter(options =>
        {
            options.OnRejected = WriteRejectionAsync;

            options.AddPolicy(RateLimitPolicies.Auth, http =>
            {
                var settings = http.RequestServices.GetRequiredService<IOptions<RateLimitingOptions>>().Value;
                var clientIp = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetSlidingWindowLimiter(clientIp, _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = settings.AuthPermitLimit,
                    Window = TimeSpan.FromSeconds(settings.AuthWindowSeconds),
                    SegmentsPerWindow = 6,
                    QueueLimit = 0,
                });
            });
        });
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            http.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var problemDetails = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Too many requests. Please wait a moment and try again.",
                Extensions = { ["code"] = "rate_limited" },
            },
        });
    }
}
