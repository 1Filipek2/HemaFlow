using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace HemaFlow.DemoClient;

public sealed record Reply(int Status, string? ETag, JsonNode? Body)
{
    public string? Code => (string?)Body?["code"];
    public override string ToString() => Code is null ? $"{Status}" : $"{Status} {Code}";
}

public sealed class ApiClient(Uri address)
{
    private const string DemoPassword = "HemaFlow2026!";
    private readonly HttpClient http = new() { BaseAddress = address };

    public bool Connected { get; set; } = true;

    public static async Task<ApiClient> LoginAsync(Uri address, string email)
    {
        var client = new ApiClient(address);
        var reply = await client.PostAsync("/api/auth/login", new { email, password = DemoPassword });
        if (reply.Status != 200) throw new InvalidOperationException($"Login of {email} failed: {reply}");

        client.http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (string?)reply.Body!["accessToken"]);
        return client;
    }

    public Task<Reply> GetAsync(string path) => SendAsync(HttpMethod.Get, path);

    public Task<Reply> PostAsync(string path, object? body = null) => SendAsync(HttpMethod.Post, path, body);

    public Task<Reply> PutAsync(string path, object body, string? etag) =>
        SendAsync(HttpMethod.Put, path, body, etag);

    public Task<Reply> DeleteAsync(string path) => SendAsync(HttpMethod.Delete, path);

    private async Task<Reply> SendAsync(HttpMethod method, string path, object? body = null, string? etag = null)
    {
        if (!Connected) throw new HttpRequestException("The client is offline.");

        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (etag is not null) request.Headers.IfMatch.Add(EntityTagHeaderValue.Parse(etag));

        using var response = await http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        return new Reply((int)response.StatusCode, response.Headers.ETag?.Tag,
            text.Length == 0 ? null : JsonNode.Parse(text));
    }
}