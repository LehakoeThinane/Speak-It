using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace EnglishSchool.Modules.Identity.Infrastructure;

/// <summary>Identity tokens contain '+', '/' and '='; links carry them base64url-encoded.</summary>
internal static class UrlSafeToken
{
    public static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    public static string? TryDecode(string encoded)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encoded));
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
