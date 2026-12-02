using System.Diagnostics;
using Microsoft.Extensions.Primitives;
using Serilog.Context;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>
/// Takes a safe incoming <c>X-Correlation-Id</c> or creates one (the trace ID), stores it as the request's
/// <see cref="HttpContext.TraceIdentifier"/>, adds it to every log line, and returns it in the response header.
/// </summary>
internal sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";
    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Sanitize(context.Request.Headers[HeaderName])
            ?? Activity.Current?.TraceId.ToString()
            ?? Guid.CreateVersion7().ToString("N");

        context.TraceIdentifier = correlationId;

        // OnStarting, so the header survives the exception handler clearing the response.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }

    /// <summary>Accepts only short IDs of letters, digits, '-', '_' and '.', so log injection is impossible.</summary>
    internal static string? Sanitize(StringValues values)
    {
        if (values.Count != 1)
        {
            return null;
        }

        var value = values[0];
        if (string.IsNullOrEmpty(value) || value.Length > MaxLength)
        {
            return null;
        }

        foreach (var c in value)
        {
            if (!char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_' or '.'))
            {
                return null;
            }
        }

        return value;
    }
}
