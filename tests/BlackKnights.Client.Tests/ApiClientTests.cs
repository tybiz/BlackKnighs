using System.Net;
using System.Text;
using System.Text.Json;
using BlackKnights.Client.Online;
using BlackKnights.Contracts;
using Microsoft.Extensions.Time.Testing;

namespace BlackKnights.Client.Tests;

/// <summary>Answers requests like the server would, recording what was asked.</summary>
internal sealed class FakeServer : HttpMessageHandler
{
    public List<(string Path, string? Auth, string? Body)> Requests { get; } = [];
    public Func<string, HttpResponseMessage> Respond { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.NotFound);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.RequestUri!.PathAndQuery, request.Headers.Authorization?.Parameter, body));
        return Respond(request.RequestUri.AbsolutePath);
    }

    public static HttpResponseMessage Json(object body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(JsonSerializer.Serialize(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)), Encoding.UTF8, "application/json") };

    /// <summary>An unsigned JWT with only an <c>exp</c> claim, as the client only reads the expiry.</summary>
    public static string Jwt(DateTimeOffset expires, string marker = "a")
    {
        static string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{B64("{\"alg\":\"none\"}")}.{B64($"{{\"exp\":{expires.ToUnixTimeSeconds()},\"m\":\"{marker}\"}}")}.sig";
    }
}

public class ApiClientTests
{
    static readonly Uri Base = new("http://server.test");

    [Fact]
    public async Task Login_stores_tokens_with_the_expiry_from_the_jwt()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var expires = time.GetUtcNow().AddMinutes(15);
        var server = new FakeServer { Respond = _ => FakeServer.Json(new AuthResponse(FakeServer.Jwt(expires), "refresh-1")) };
        using var api = new ApiClient(Base, server, time);
        AuthTokens? changed = null;
        api.TokensChanged += t => changed = t;

        await api.LoginAsync("a@b.c", "pw", TestContext.Current.CancellationToken);

        Assert.True(api.IsLoggedIn);
        Assert.Equal(expires.ToUnixTimeSeconds(), api.Tokens!.AccessTokenExpiresAt.ToUnixTimeSeconds());
        Assert.Equal("refresh-1", changed!.RefreshToken);
        Assert.Contains("\"email\":\"a@b.c\"", server.Requests.Single().Body);
    }

    [Fact]
    public async Task An_expiring_access_token_is_refreshed_before_the_call()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var server = new FakeServer();
        server.Respond = path => path switch
        {
            "/auth/login" => FakeServer.Json(new AuthResponse(FakeServer.Jwt(time.GetUtcNow().AddMinutes(15), "old"), "refresh-1")),
            "/auth/refresh" => FakeServer.Json(new AuthResponse(FakeServer.Jwt(time.GetUtcNow().AddMinutes(15), "new"), "refresh-2")),
            "/players/me" => FakeServer.Json(new PlayerProfileResponse(Guid.NewGuid(), "me", 800, Core.RankTier.Copper, 0, 0, 0, 0)),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
        using var api = new ApiClient(Base, server, time);
        await api.LoginAsync("a@b.c", "pw", TestContext.Current.CancellationToken);
        var oldToken = api.Tokens!.AccessToken;

        time.Advance(TimeSpan.FromMinutes(14.5));
        await api.GetMyProfileAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["/auth/login", "/auth/refresh", "/players/me"], server.Requests.Select(r => r.Path));
        Assert.Contains("refresh-1", server.Requests[1].Body);
        Assert.NotEqual(oldToken, server.Requests[2].Auth);
        Assert.Equal(api.Tokens!.AccessToken, server.Requests[2].Auth);
    }

    [Fact]
    public async Task Error_responses_become_api_exceptions_with_the_code()
    {
        var server = new FakeServer
        {
            Respond = _ => FakeServer.Json(new ErrorResponse("Email is not confirmed", "email_not_confirmed"), HttpStatusCode.Forbidden),
        };
        using var api = new ApiClient(Base, server);

        var error = await Assert.ThrowsAsync<ApiException>(() => api.LoginAsync("a@b.c", "pw", TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
        Assert.Equal("email_not_confirmed", error.Code);
        Assert.False(api.IsLoggedIn);
    }

    [Fact]
    public async Task Calls_needing_login_fail_without_one()
    {
        using var api = new ApiClient(Base, new FakeServer());

        await Assert.ThrowsAsync<InvalidOperationException>(() => api.GetMyProfileAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("An unexpected error occurred invoking 'JoinQueue' on the server. HubException: unknown_knight: Unknown knight 'x'", "unknown_knight", "Unknown knight 'x'")]
    [InlineData("lobby_not_found: No open private match with this code", "lobby_not_found", "No open private match with this code")]
    [InlineData("Something broke: details", null, "Something broke: details")]
    public void Hub_errors_are_split_into_code_and_message(string text, string? code, string message) =>
        Assert.Equal((code, message), HubErrors.Parse(text));
}
