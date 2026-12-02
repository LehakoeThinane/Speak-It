using System.Diagnostics;

namespace EnglishSchool.Api.Infrastructure;

internal static class ProblemDetailsSetup
{
    /// <summary>
    /// RFC 9457 Problem Details for every error: validation, status codes without a body, and unhandled exceptions.
    /// Each response carries a stable <c>code</c>, the <c>correlationId</c> and the <c>traceId</c>.
    /// Exception details are never included (the developer exception page covers Development).
    /// </summary>
    public static IServiceCollection AddHostProblemDetails(this IServiceCollection services) =>
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            var http = context.HttpContext;

            problem.Instance ??= $"{http.Request.Method} {http.Request.Path}";
            problem.Extensions["correlationId"] = http.TraceIdentifier;
            problem.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier;

            if (!problem.Extensions.ContainsKey("code"))
            {
                problem.Extensions["code"] = context.Exception is not null ? "server.error" : CodeFor(problem.Status);
            }

            if (context.Exception is not null)
            {
                problem.Title = "Something went wrong.";
                problem.Detail = null;
            }
        });

    private static string CodeFor(int? status) => status switch
    {
        StatusCodes.Status400BadRequest => "bad_request",
        StatusCodes.Status401Unauthorized => "unauthorized",
        StatusCodes.Status403Forbidden => "forbidden",
        StatusCodes.Status404NotFound => "not_found",
        StatusCodes.Status405MethodNotAllowed => "method_not_allowed",
        StatusCodes.Status415UnsupportedMediaType => "unsupported_media_type",
        StatusCodes.Status429TooManyRequests => "rate_limited",
        _ => "server.error",
    };
}
