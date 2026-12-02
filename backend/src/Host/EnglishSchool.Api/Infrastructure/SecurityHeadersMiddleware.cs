namespace EnglishSchool.Api.Infrastructure;

/// <summary>
/// Security headers on every response. API and health responses get a locked-down CSP; the Vue app gets a CSP that
/// allows only same-origin scripts, styles and connections. Development tools (Scalar, Hangfire) are exempt from the
/// CSP because they load their own scripts, and they only exist in Development.
/// </summary>
internal sealed class SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment environment)
{
    internal const string ApiCsp = "default-src 'none'; frame-ancestors 'none'";

    internal const string AppCsp =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; " +
        "connect-src 'self'; media-src 'self' blob:; object-src 'none'; base-uri 'self'; form-action 'self'; " +
        "frame-ancestors 'none'";

    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Permissions-Policy"] = "camera=(), geolocation=(), payment=(), usb=(), microphone=(self)";

            var csp = CspFor(context.Request.Path);
            if (csp is not null)
            {
                headers.ContentSecurityPolicy = csp;
            }

            return Task.CompletedTask;
        });

        return next(context);
    }

    private string? CspFor(PathString path)
    {
        if (environment.IsDevelopment() &&
            (path.StartsWithSegments("/scalar", StringComparison.OrdinalIgnoreCase) ||
             path.StartsWithSegments("/hangfire", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        var isApi = path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/openapi", StringComparison.OrdinalIgnoreCase)
            || path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);

        return isApi ? ApiCsp : AppCsp;
    }
}
