namespace EnglishSchool.SharedKernel.Results;

/// <summary>The kind of failure, which decides the HTTP status it maps to.</summary>
public enum ErrorType
{
    /// <summary>Unexpected failure. HTTP 500.</summary>
    Failure = 0,

    /// <summary>The request is invalid. HTTP 400.</summary>
    Validation = 1,

    /// <summary>The caller is not signed in, or the credentials are wrong. HTTP 401.</summary>
    Unauthorized = 2,

    /// <summary>The caller is signed in but may not do this. HTTP 403.</summary>
    Forbidden = 3,

    /// <summary>The resource does not exist, or the caller may not know it exists. HTTP 404.</summary>
    NotFound = 4,

    /// <summary>The request conflicts with the current state. HTTP 409.</summary>
    Conflict = 5,

    /// <summary>The resource (for example, a user) is temporarily locked. HTTP 423.</summary>
    Locked = 6,
}

/// <summary>
/// An expected failure. <see cref="Code"/> is stable and machine-readable (for example
/// <c>identity.email_not_confirmed</c>); <see cref="Message"/> is a short English description for logs and developers.
/// User-facing text is chosen by the front end from the code.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    /// <summary>Field-level messages for validation errors, keyed by field name.</summary>
    public IReadOnlyDictionary<string, string[]>? Fields { get; init; }

    public static Error Failure(string code, string message) => new(code, message, ErrorType.Failure);

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error Validation(string code, string message, IReadOnlyDictionary<string, string[]> fields) =>
        new(code, message, ErrorType.Validation) { Fields = fields };

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Locked(string code, string message) => new(code, message, ErrorType.Locked);
}
