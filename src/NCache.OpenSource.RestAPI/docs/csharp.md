# C# Client — NCache Enterprise REST API

## Prerequisites

- .NET 6 or later
- `System.Net.Http.Json` (included in .NET 6+)

## Client Setup

```csharp
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

public class NCacheClient : IDisposable
{
    private readonly HttpClient _http;
    private string? _token;

    public NCacheClient(string baseUrl)
    {
        _http = new HttpClient { BaseAddress = new Uri(baseUrl) };
    }

    // ── Auth ─────────────────────────────────────────────────────────────────

    public async Task<string> ConnectAsync(string cacheName, string serverAddress,
        int serverPort = 9800, string? username = null, string? password = null)
    {
        var res = await _http.PostAsJsonAsync("/api/auth/connect", new
        {
            cacheName, serverAddress, serverPort,
            ncacheUsername = username,
            ncachePassword = password,
            tokenExpiryHours = 8
        });
        res.EnsureSuccessStatusCode();

        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        _token = body.GetProperty("data").GetProperty("token").GetString()!;
        _http.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);

        return _token;
    }

    public async Task DisconnectAsync()
    {
        await _http.DeleteAsync("/api/auth/disconnect");
        _http.DefaultRequestHeaders.Authorization = null;
        _token = null;
    }

    // ── CRUD ─────────────────────────────────────────────────────────────────

    public async Task<T?> GetAsync<T>(string key)
    {
        var res = await _http.GetAsync($"/api/cache/{Uri.EscapeDataString(key)}");
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return default;
        res.EnsureSuccessStatusCode();

        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        var valueEl = body.GetProperty("data").GetProperty("value");
        return JsonSerializer.Deserialize<T>(valueEl.GetRawText());
    }

    public async Task AddAsync(string key, object value, TimeSpan? absoluteExpiry = null)
    {
        var payload = BuildPayload(key, value, absoluteExpiry);
        var res = await _http.PostAsJsonAsync("/api/cache", payload);
        res.EnsureSuccessStatusCode();
    }

    public async Task InsertAsync(string key, object value, TimeSpan? absoluteExpiry = null)
    {
        var payload = BuildPayload(key, value, absoluteExpiry);
        var res = await _http.PutAsJsonAsync("/api/cache", payload);
        res.EnsureSuccessStatusCode();
    }

    public async Task<bool> RemoveAsync(string key)
    {
        var res = await _http.DeleteAsync($"/api/cache/{Uri.EscapeDataString(key)}");
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> ContainsAsync(string key)
    {
        var res = await _http.SendAsync(new HttpRequestMessage(
            HttpMethod.Head, $"/api/cache/{Uri.EscapeDataString(key)}"));
        return res.IsSuccessStatusCode;
    }

    // ── Bulk ─────────────────────────────────────────────────────────────────

    public async Task<Dictionary<string, JsonElement?>> GetBulkAsync(string[] keys)
    {
        var res = await _http.PostAsJsonAsync("/api/cache/bulk/get", new { keys });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return JsonSerializer.Deserialize<Dictionary<string, JsonElement?>>(
            body.GetProperty("data").GetProperty("items").GetRawText())!;
    }

    // ── Admin ─────────────────────────────────────────────────────────────────

    public async Task<long> CountAsync()
    {
        var body = await _http.GetFromJsonAsync<JsonElement>("/api/cache/admin/count");
        return body.GetProperty("data").GetInt64();
    }

    public async Task ClearAsync()
    {
        var res = await _http.PostAsync("/api/cache/admin/clear", null);
        res.EnsureSuccessStatusCode();
    }

    // ── Tags (Enterprise) ─────────────────────────────────────────────────────

    public async Task<IEnumerable<string>> GetKeysByTagAsync(string[] tags, string searchOption = "Any")
    {
        var res = await _http.PostAsJsonAsync("/api/cache/tags/keys",
            new { tags, searchOption });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return JsonSerializer.Deserialize<IEnumerable<string>>(body.GetProperty("data").GetRawText())!;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static object BuildPayload(string key, object value, TimeSpan? absoluteExpiry) => new
    {
        key,
        value,
        expiry = absoluteExpiry.HasValue
            ? new { type = "Absolute", duration = absoluteExpiry.Value.ToString(@"hh\:mm\:ss") }
            : null
    };

    public void Dispose() => _http.Dispose();
}
```

## Usage Examples

```csharp
await using var client = new NCacheClient("http://localhost:5000");

// Connect
await client.ConnectAsync("MyCache", "localhost");

// Store a user object
var user = new { Id = 1, Name = "Alice", Email = "alice@example.com" };
await client.InsertAsync("user:1", user, absoluteExpiry: TimeSpan.FromHours(1));

// Retrieve
var retrieved = await client.GetAsync<dynamic>("user:1");
Console.WriteLine(retrieved);

// Check existence
bool exists = await client.ContainsAsync("user:1");

// Bulk get
var bulk = await client.GetBulkAsync(new[] { "user:1", "user:2", "user:3" });
foreach (var (key, val) in bulk)
    Console.WriteLine($"{key}: {val}");

// Item count
long count = await client.CountAsync();

// Remove
await client.RemoveAsync("user:1");

// Tag operations
await client.GetKeysByTagAsync(new[] { "active", "premium" }, searchOption: "Any");

// Disconnect
await client.DisconnectAsync();
```

## Dependency Injection (ASP.NET Core)

```csharp
// Program.cs
builder.Services.AddHttpClient<NCacheClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["NCache:ApiUrl"]!));

// appsettings.json
{
  "NCache": { "ApiUrl": "http://localhost:5000" }
}
```
