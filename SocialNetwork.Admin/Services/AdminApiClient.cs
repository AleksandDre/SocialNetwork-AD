using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SocialNetwork.Admin.Services;

public sealed class AdminApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<(bool Success, string? AccessToken, string? Error)> LoginAsync(string email, string password, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/v1/auth/admin-login", new { email, password }, ct);
        if (!response.IsSuccessStatusCode)
            return (false, null, "Invalid email or password, or the account is inactive.");
        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(JsonOptions, ct);
        if (string.IsNullOrWhiteSpace(token?.AccessToken)) return (false, null, "The API did not return an access token.");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        return (true, token.AccessToken, null);
    }

    public void SetToken(string token) => http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    public async Task LogoutApiAsync(CancellationToken ct)
    {
        try { await http.PostAsync("api/v1/auth/logout", null, ct); }
        finally { http.DefaultRequestHeaders.Authorization = null; }
    }

    private sealed record TokenResponse(string AccessToken, int ExpiresIn, string? RefreshToken);
}
