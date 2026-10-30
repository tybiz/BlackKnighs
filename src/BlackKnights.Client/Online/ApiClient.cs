using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlackKnights.Contracts;
using BlackKnights.Core;

namespace BlackKnights.Client.Online;

/// <summary>An error response of the REST API; <see cref="Code"/> is the machine-readable code (e.g. <c>email_not_confirmed</c>).</summary>
public sealed class ApiException(HttpStatusCode statusCode, string? code, string message, IReadOnlyList<string>? errors = null)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? Code { get; } = code;
    public IReadOnlyList<string> Errors { get; } = errors ?? [];
}

/// <summary>Tokens of the logged-in user. Persist <see cref="RefreshToken"/> to stay logged in across restarts.</summary>
public sealed record AuthTokens(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt);

/// <summary>
/// REST client: account, profile, history, replays, content. Refreshes the access token automatically
/// shortly before it expires. Thread-safe; methods may be awaited from the presentation's main thread.
/// </summary>
public sealed class ApiClient : IDisposable
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(1);

    readonly HttpClient _http;
    readonly TimeProvider _time;
    readonly SemaphoreSlim _refreshLock = new(1, 1);

    public ApiClient(Uri baseAddress, HttpMessageHandler? handler = null, TimeProvider? time = null)
    {
        BaseAddress = baseAddress;
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.BaseAddress = baseAddress;
        _time = time ?? TimeProvider.System;
    }

    public Uri BaseAddress { get; }
    public AuthTokens? Tokens { get; private set; }
    public bool IsLoggedIn => Tokens is not null;

    /// <summary>Raised after login, every refresh and logout (null). May run on a background thread.</summary>
    public event Action<AuthTokens?>? TokensChanged;

    // ---- Account ----

    /// <summary>Creates the account; a confirmation code is emailed. Log in with <see cref="ConfirmEmailAsync"/>.</summary>
    public Task<UserResponse> RegisterAsync(string username, string email, string password, CancellationToken cancellationToken = default) =>
        SendAsync<UserResponse>(HttpMethod.Post, "/auth/register", new RegisterRequest(username, email, password), authorized: false, cancellationToken);

    /// <summary>Confirms the email with the emailed code and logs in.</summary>
    public async Task ConfirmEmailAsync(string email, string code, CancellationToken cancellationToken = default) =>
        SetTokens(await SendAsync<AuthResponse>(HttpMethod.Post, "/auth/confirm-email", new ConfirmEmailRequest(email, code), authorized: false, cancellationToken));

    /// <exception cref="ApiException">With code <c>email_not_confirmed</c> until the email is confirmed.</exception>
    public async Task LoginAsync(string email, string password, CancellationToken cancellationToken = default) =>
        SetTokens(await SendAsync<AuthResponse>(HttpMethod.Post, "/auth/login", new LoginRequest(email, password), authorized: false, cancellationToken));

    /// <summary>Logs in again with a refresh token saved from an earlier session.</summary>
    public async Task RestoreAsync(string refreshToken, CancellationToken cancellationToken = default) =>
        SetTokens(await SendAsync<AuthResponse>(HttpMethod.Post, "/auth/refresh", new RefreshTokenRequest(refreshToken), authorized: false, cancellationToken));

    /// <summary>Revokes the refresh token on the server; locally logged out even if that call fails.</summary>
    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        if (Tokens is not { } tokens) return;
        try
        {
            await SendAsync<object>(HttpMethod.Post, "/auth/logout", new LogoutRequest(tokens.RefreshToken), authorized: false, cancellationToken);
        }
        finally
        {
            SetTokens(null);
        }
    }

    /// <summary>A valid access token, refreshed first if it expires within a minute.</summary>
    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var tokens = Tokens ?? throw new InvalidOperationException("Not logged in.");
        if (tokens.AccessTokenExpiresAt - _time.GetUtcNow() > RefreshMargin)
            return tokens.AccessToken;

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            tokens = Tokens ?? throw new InvalidOperationException("Not logged in.");
            if (tokens.AccessTokenExpiresAt - _time.GetUtcNow() <= RefreshMargin)
                await RestoreAsync(tokens.RefreshToken, cancellationToken);
            return Tokens!.AccessToken;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // ---- Game data ----

    public Task<GameContentResponse> GetContentAsync(CancellationToken cancellationToken = default) =>
        SendAsync<GameContentResponse>(HttpMethod.Get, "/content", null, authorized: false, cancellationToken);

    public Task<PlayerProfileResponse> GetMyProfileAsync(CancellationToken cancellationToken = default) =>
        SendAsync<PlayerProfileResponse>(HttpMethod.Get, "/players/me", null, authorized: true, cancellationToken);

    /// <returns>The profile, or null if there is no such player.</returns>
    public async Task<PlayerProfileResponse?> GetPlayerAsync(string username, CancellationToken cancellationToken = default)
    {
        try
        {
            return await SendAsync<PlayerProfileResponse>(HttpMethod.Get, $"/players/{Uri.EscapeDataString(username)}", null, authorized: true, cancellationToken);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public Task<IReadOnlyList<MatchHistoryEntry>> GetMatchHistoryAsync(int page = 1, int pageSize = 20, CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<MatchHistoryEntry>>(HttpMethod.Get, $"/matches/me?page={page}&pageSize={pageSize}", null, authorized: true, cancellationToken);

    public Task<IReadOnlyList<LiveMatchDto>> GetLiveMatchesAsync(CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<LiveMatchDto>>(HttpMethod.Get, "/matches/live", null, authorized: true, cancellationToken);

    /// <summary>Replay JSON of a match you played (kept 7 days); open it with <c>ReplaySession.FromJson</c>.</summary>
    public async Task<byte[]> GetReplayAsync(Guid matchId, CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(HttpMethod.Get, $"/matches/{matchId}/replay", null, authorized: true, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public void Dispose()
    {
        _http.Dispose();
        _refreshLock.Dispose();
    }

    // ---- Plumbing ----

    async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, bool authorized, CancellationToken cancellationToken)
    {
        using var response = await SendRawAsync(method, path, body, authorized, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object))
            return default!;
        return (await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken))!;
    }

    async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body, bool authorized, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);
        if (authorized)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetAccessTokenAsync(cancellationToken));

        var response = await _http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
            return response;

        using (response)
            throw await ToExceptionAsync(response, cancellationToken);
    }

    static async Task<ApiException> ToExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(Json, cancellationToken);
            if (error is not null)
                return new ApiException(response.StatusCode, error.Code, error.Error, error.Errors);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
        }
        return new ApiException(response.StatusCode, null, $"Request failed: {(int)response.StatusCode} {response.ReasonPhrase}");
    }

    void SetTokens(AuthResponse? auth)
    {
        Tokens = auth is null ? null : new AuthTokens(auth.AccessToken, auth.RefreshToken, ExpiryOf(auth.AccessToken));
        TokensChanged?.Invoke(Tokens);
    }

    /// <summary>Reads <c>exp</c> from the JWT payload; falls back to the server's 15 minutes.</summary>
    DateTimeOffset ExpiryOf(string accessToken)
    {
        try
        {
            var payload = accessToken.Split('.')[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using var json = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            return DateTimeOffset.FromUnixTimeSeconds(json.RootElement.GetProperty("exp").GetInt64());
        }
        catch (Exception ex) when (ex is FormatException or JsonException or KeyNotFoundException or IndexOutOfRangeException)
        {
            return _time.GetUtcNow().AddMinutes(15);
        }
    }
}
