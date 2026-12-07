using System.Net.Http.Json;
using System.Text.Json;

namespace EnglishSchool.IntegrationTests.Infrastructure;

/// <summary>
/// Talks to the API the way the browser will: keeps cookies, fetches the antiforgery token once, and sends it on
/// every write.
/// </summary>
public sealed class ApiClient(HttpClient http)
{
    private string? _antiforgeryToken;

    public HttpClient Http => http;

    public async Task<HttpResponseMessage> PostAsync(string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-XSRF-TOKEN", await AntiforgeryTokenAsync());
        return await http.SendAsync(request);
    }

    public async Task<HttpResponseMessage> PutAsync(string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-XSRF-TOKEN", await AntiforgeryTokenAsync());
        return await http.SendAsync(request);
    }

    /// <summary>A write without the antiforgery header, to prove it's rejected.</summary>
    public Task<HttpResponseMessage> PostWithoutAntiforgeryAsync(string path, object body) =>
        http.PostAsJsonAsync(path, body);

    /// <summary>Tokens are bound to the signed-in user; call after signing in or out.</summary>
    public void ForgetAntiforgeryToken() => _antiforgeryToken = null;

    private async Task<string> AntiforgeryTokenAsync()
    {
        if (_antiforgeryToken is null)
        {
            var response = await http.GetFromJsonAsync<JsonElement>("/api/v1/antiforgery");
            _antiforgeryToken = response.GetProperty("token").GetString();
        }

        return _antiforgeryToken!;
    }

    public static async Task<JsonElement> ProblemAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
}
