namespace EnglishSchool.Modules.Identity.Features.ConfirmEmail;

/// <summary>Values from the confirmation link.</summary>
/// <param name="UserId">The <c>userId</c> query value from the link.</param>
/// <param name="Token">The <c>token</c> query value from the link (base64url).</param>
public sealed record ConfirmEmailCommand(Guid UserId, string Token);
