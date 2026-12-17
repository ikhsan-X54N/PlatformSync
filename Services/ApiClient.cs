using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PlatformSync.Services;

public class ApiSettings
{
    public string BaseUrl { get; set; } = "";
    public string LoginPath { get; set; } = "";
    public string ActualPath { get; set; } = "";
    public string DummyPath { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public class ApiClient
{
    private readonly HttpClient _http;
    private readonly ApiSettings _s;

    public ApiClient(HttpClient http, ApiSettings settings)
    {
        _http = http;
        _s = settings;
        _http.BaseAddress = new Uri(settings.BaseUrl);
    }

    /// <summary>Step 1: login and return the bearer token.</summary>
    public async Task<string> LoginAsync()
    {
        var body = JsonSerializer.Serialize(new { username = _s.Username, password = _s.Password });
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var resp = await _http.PostAsync(_s.LoginPath, content);
        resp.EnsureSuccessStatusCode();

        var raw = (await resp.Content.ReadAsStringAsync()).Trim();

        // The API may return a bare string ("eyJ...") or a JSON object; handle both.
        if (raw.StartsWith('{'))
        {
            var obj = JsonNode.Parse(raw)?.AsObject();
            foreach (var key in new[] { "token", "access_token", "accessToken", "jwt" })
            {
                var hit = obj?.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));
                var val = hit?.Value?.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(val)) return val!;
            }
            throw new InvalidOperationException("Login response did not contain a token.");
        }
        return raw.Trim('"');
    }

    /// <summary>Step 2: call the platform/well endpoint with the bearer token.</summary>
    public async Task<JsonNode?> GetPlatformWellAsync(string token, bool dummy)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, dummy ? _s.DummyPath : _s.ActualPath);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var resp = await _http.SendAsync(req);
        resp.EnsureSuccessStatusCode();
        return JsonNode.Parse(await resp.Content.ReadAsStringAsync());
    }
}
