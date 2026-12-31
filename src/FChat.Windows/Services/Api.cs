using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace FChat.Windows.Services;

public sealed class ApiException : Exception
{
    public string? Code { get; }
    public string ServerMessage { get; }
    public int? RetryAfter { get; }
    public int Status { get; }

    public ApiException(string? code, string message, int? retryAfter = null, int status = 0) : base(message)
    {
        Code = code;
        ServerMessage = message;
        RetryAfter = retryAfter;
        Status = status;
    }
}

public sealed class ApiUser
{
    public string Id { get; init; } = "";
    public string? Email { get; init; }
    public string? DisplayName { get; init; }
    public bool HasPassword { get; init; }
    public string? Username { get; init; }
    public string? AvatarUrl { get; init; }
}

public sealed class StartResult
{
    public string DeliveredTo { get; init; } = "email";
    public int ExpiresIn { get; init; } = 600;
    public string? DevCode { get; init; }
}

public sealed class VerifyResult
{
    public string Token { get; init; } = "";
    public ApiUser User { get; init; } = new();
    public bool Created { get; init; }
}

/// <summary>HttpClient wrapper for the FChat REST API.</summary>
public sealed partial class Api
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private static string Meta(string key)
    {
        return typeof(Api).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == key)?.Value ?? "";
    }

    public static string ApiKey => Meta("FChatApiKey");
    internal static string BaseUrl => Meta("FChatApiBaseUrl").TrimEnd('/');
    internal static string Source
    {
        get
        {
            var source = Meta("FChatApiSource");
            return string.IsNullOrWhiteSpace(source) ? "windows" : source;
        }
    }

    private static async Task<JsonDocument> SendAsync(
        HttpMethod method,
        string path,
        object? body = null,
        string? token = null)
    {
        var cacheable = method.Method == "GET";
        if (!ApiCache.IsOnline())
        {
            if (cacheable)
            {
                var offline = ApiCache.Read(token, path);
                if (offline != null)
                {
                    try
                    {
                        ApiCache.MarkUsed();
                        return JsonDocument.Parse(offline);
                    }
                    catch
                    {
                        // Ignore a broken cache file.
                    }
                }
            }
            throw new ApiException("network", "Network error");
        }

        using var request = new HttpRequestMessage(method, BaseUrl + path);
        request.Headers.TryAddWithoutValidation("X-API-Key", ApiKey);
        request.Headers.TryAddWithoutValidation("X-Client-Source", Source);
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
        if (!string.IsNullOrEmpty(token))
            request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
        if (body != null)
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request).ConfigureAwait(false);
        }
        catch
        {
            if (cacheable)
            {
                var cached = ApiCache.Read(token, path);
                if (cached != null)
                {
                    try
                    {
                        ApiCache.MarkUsed();
                        return JsonDocument.Parse(cached);
                    }
                    catch
                    {
                        // Ignore a broken cache file.
                    }
                }
            }
            throw new ApiException("network", "Network error");
        }

        using (response)
        {
            var text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text);
            }
            catch (JsonException)
            {
                doc = JsonDocument.Parse("{}");
            }

            if (!response.IsSuccessStatusCode)
            {
                var root = doc.RootElement;
                var code = GetString(root, "code");
                var message = GetString(root, "error") ?? ("HTTP " + (int)response.StatusCode);
                int? retryAfter = null;
                if (root.ValueKind == JsonValueKind.Object &&
                    root.TryGetProperty("retryAfter", out var wait) &&
                    wait.TryGetInt32(out var seconds))
                    retryAfter = seconds;
                doc.Dispose();
                throw new ApiException(code, message, retryAfter, (int)response.StatusCode);
            }

            if (cacheable && !string.IsNullOrWhiteSpace(text)) ApiCache.Write(token, path, text);
            return doc;
        }
    }

    private static string? GetString(JsonElement root, string name)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;
        if (!root.TryGetProperty(name, out var el)) return null;
        if (el.ValueKind != JsonValueKind.String) return null;
        var value = el.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool GetBool(JsonElement root, string name)
    {
        if (root.ValueKind != JsonValueKind.Object) return false;
        if (!root.TryGetProperty(name, out var el)) return false;
        return el.ValueKind == JsonValueKind.True || el.ValueKind == JsonValueKind.False
            ? el.GetBoolean()
            : false;
    }

    private static ApiUser ParseUser(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("user", out var user))
            return new ApiUser();
        return new ApiUser
        {
            Id = GetString(user, "id") ?? "",
            Email = GetString(user, "email"),
            DisplayName = GetString(user, "displayName"),
            HasPassword = GetBool(user, "hasPassword"),
            Username = GetString(user, "username"),
            AvatarUrl = GetString(user, "avatarUrl"),
        };
    }

    private static Dictionary<string, object> AuthBody(string email, string? delivery, string? password)
    {
        var body = new Dictionary<string, object> { ["email"] = email };
        if (delivery != null) body["delivery"] = delivery;
        if (!string.IsNullOrEmpty(password)) body["password"] = password;
        return body;
    }

    private static StartResult ParseStart(JsonElement root)
    {
        return new StartResult
        {
            DeliveredTo = GetString(root, "deliveredTo") ?? "email",
            ExpiresIn = root.ValueKind == JsonValueKind.Object &&
                        root.TryGetProperty("expiresIn", out var exp) &&
                        exp.TryGetInt32(out var minutes)
                ? minutes
                : 600,
            DevCode = GetString(root, "devCode"),
        };
    }

    public async Task<StartResult> StartAsync(string email, string? delivery = null, string? password = null)
    {
        using var doc = await SendAsync(HttpMethod.Post, "/api/auth/start", AuthBody(email, delivery, password))
            .ConfigureAwait(false);
        return ParseStart(doc.RootElement);
    }

    public async Task<StartResult> ResendAsync(string email, string? delivery = null, string? password = null)
    {
        using var doc = await SendAsync(HttpMethod.Post, "/api/auth/resend", AuthBody(email, delivery, password))
            .ConfigureAwait(false);
        return ParseStart(doc.RootElement);
    }

    public async Task<VerifyResult> VerifyAsync(string email, string code)
    {
        var body = new Dictionary<string, object> { ["email"] = email, ["code"] = code };
        using var doc = await SendAsync(HttpMethod.Post, "/api/auth/verify", body).ConfigureAwait(false);
        var root = doc.RootElement;
        return new VerifyResult
        {
            Token = GetString(root, "token") ?? "",
            User = ParseUser(root),
            Created = GetBool(root, "created"),
        };
    }

    public async Task<ApiUser> MeAsync(string token)
    {
        using var doc = await SendAsync(HttpMethod.Get, "/api/auth/me", token: token).ConfigureAwait(false);
        return ParseUser(doc.RootElement);
    }

    public async Task<ApiUser> SetDisplayNameAsync(string token, string displayName)
    {
        var body = new Dictionary<string, object> { ["displayName"] = displayName };
        using var doc = await SendAsync(HttpMethod.Post, "/api/auth/display-name", body, token)
            .ConfigureAwait(false);
        return ParseUser(doc.RootElement);
    }

    public async Task LogoutAsync(string token)
    {
        try
        {
            using var _ = await SendAsync(
                HttpMethod.Post,
                "/api/auth/logout",
                new Dictionary<string, object>(),
                token).ConfigureAwait(false);
        }
        catch
        {
            // Signing out locally is enough when the network is down.
        }
    }
}
