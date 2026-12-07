using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EnglishSchool.Api.Infrastructure;

/// <summary>
/// Turns <see cref="BadHttpRequestException"/> (unreadable JSON, wrong value types, missing body) into a 400
/// Problem Details with code <c>bad_request</c>. Minimal APIs throw it in Development and answer with a bare 400
/// elsewhere; either way the client should get the same well-formed 400, never a 500.
/// </summary>
internal sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        httpContext.Response.StatusCode = badRequest.StatusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = badRequest.StatusCode,
                Title = "The request could not be read. Check that the body is valid JSON with the expected fields.",
                Extensions = { ["code"] = "bad_request" },
            },
        });
    }
}
