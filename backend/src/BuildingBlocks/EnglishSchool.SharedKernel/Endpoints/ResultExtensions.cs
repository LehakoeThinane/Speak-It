using EnglishSchool.SharedKernel.Results;
using Microsoft.AspNetCore.Http;

namespace EnglishSchool.SharedKernel.Endpoints;

/// <summary>Maps handler results to HTTP responses (RFC 9457 Problem Details for failures).</summary>
public static class ResultExtensions
{
    public static int ToStatusCode(this ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Locked => StatusCodes.Status423Locked,
        _ => StatusCodes.Status500InternalServerError,
    };

    /// <summary>Converts an <see cref="Error"/> into a Problem Details response with a stable <c>code</c> extension.</summary>
    public static IResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        if (error.Fields is { Count: > 0 } && error.Type == ErrorType.Validation)
        {
            return TypedResults.ValidationProblem(
                error.Fields,
                detail: error.Message,
                title: "One or more fields are invalid.",
                extensions: extensions);
        }

        // Other error types can still point at a field (for example a 409 "username taken"); keep the status.
        if (error.Fields is { Count: > 0 })
        {
            extensions["errors"] = error.Fields;
        }

        // Never leak internal messages for unexpected failures.
        var detail = error.Type == ErrorType.Failure ? null : error.Message;

        return TypedResults.Problem(
            statusCode: error.Type.ToStatusCode(),
            title: TitleFor(error.Type),
            detail: detail,
            extensions: extensions);
    }

    /// <summary>Returns <paramref name="onSuccess"/> for a success, otherwise Problem Details.</summary>
    public static IResult Match(this Result result, Func<IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess() : result.Error.ToProblem();
    }

    /// <summary>Returns <paramref name="onSuccess"/> applied to the value for a success, otherwise Problem Details.</summary>
    public static IResult Match<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(onSuccess);
        return result.IsSuccess ? onSuccess(result.Value) : result.Error.ToProblem();
    }

    private static string TitleFor(ErrorType type) => type switch
    {
        ErrorType.Validation => "The request is invalid.",
        ErrorType.Unauthorized => "You are not signed in, or the details are wrong.",
        ErrorType.Forbidden => "You are not allowed to do this.",
        ErrorType.NotFound => "Not found.",
        ErrorType.Conflict => "The request conflicts with the current state.",
        ErrorType.Locked => "Temporarily locked.",
        _ => "Something went wrong.",
    };
}
