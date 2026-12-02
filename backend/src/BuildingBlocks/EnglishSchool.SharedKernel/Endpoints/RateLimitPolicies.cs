namespace EnglishSchool.SharedKernel.Endpoints;

/// <summary>Names of the rate-limit policies the Host defines. Modules apply them with <c>RequireRateLimiting</c>.</summary>
public static class RateLimitPolicies
{
    /// <summary>Strict, per client IP: sign-in, registration, PIN and password-reset endpoints.</summary>
    public const string Auth = "auth";
}
