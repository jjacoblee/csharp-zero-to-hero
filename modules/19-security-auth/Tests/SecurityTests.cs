using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using M19.Security.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.Tokens;

namespace M19.Security.Tests;

public static class Fixture
{
    public static readonly JwtSettings Settings = new("https://issuer.test", "tasks-api", "test-signing-key-at-least-32-bytes-long!", TimeSpan.FromMinutes(30));
    public static readonly AppUser Ada = new("u-ada", "Ada", ["admin", "user"]);
    public static readonly AppUser Bob = new("u-bob", "Bob", ["user"]);

    public static readonly Document[] Documents = [new(1, "u-ada", "Ada's plan"), new(2, "u-bob", "Bob's notes")];

    public static Task<TestApp> StartAsync() => TestApp.StartAsync(
        app =>
        {
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapSecureEndpoints(Documents);
        },
        services => services.AddAppSecurity(Settings));

    public static HttpRequestMessage Get(string url, string? token = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    public static string TokenFor(AppUser user, JwtSettings? settings = null, TimeProvider? time = null) =>
        new TokenService(settings ?? Settings, time ?? TimeProvider.System).CreateToken(user);
}

public class TokenServiceTests
{
    [Fact]
    public void Ex1_Token_carries_the_expected_claims()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.Zero));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(Fixture.TokenFor(Fixture.Ada, time: time));

        Assert.Equal("u-ada", jwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal("Ada", jwt.Claims.Single(c => c.Type == "name").Value);
        Assert.Equal(["admin", "user"], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
        Assert.Equal("https://issuer.test", jwt.Issuer);
        Assert.Equal(["tasks-api"], jwt.Audiences);
        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.SignatureAlgorithm);
    }

    [Fact]
    public void Ex1_Token_lifetime_comes_from_settings_and_the_clock()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.Zero));

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(Fixture.TokenFor(Fixture.Bob, time: time));

        Assert.Equal(new DateTime(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc), jwt.ValidFrom);
        Assert.Equal(new DateTime(2026, 5, 1, 12, 30, 0, DateTimeKind.Utc), jwt.ValidTo);
    }

    [Fact]
    public void Ex1_Token_signature_validates_with_the_key_and_only_that_key()
    {
        var token = Fixture.TokenFor(Fixture.Ada);
        var handler = new JwtSecurityTokenHandler();
        TokenValidationParameters With(SecurityKey key) => new()
        {
            ValidIssuer = Fixture.Settings.Issuer,
            ValidAudience = Fixture.Settings.Audience,
            IssuerSigningKey = key,
        };

        handler.ValidateToken(token, With(Fixture.Settings.Key), out _);
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(token, With(new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-completely-different-key-of-32-bytes!!"))), out _));
    }
}

public class EndpointSecurityTests
{
    private sealed record Me(string Id, string Name, string[] Roles);

    [Fact]
    public async Task Ex2_Public_endpoints_need_no_token()
    {
        await using var app = await Fixture.StartAsync();

        Assert.Equal("hello", await app.Client.GetStringAsync("/public"));
    }

    [Theory]
    [InlineData("/me")]
    [InlineData("/admin/stats")]
    [InlineData("/documents/1")]
    public async Task Ex2_Protected_endpoints_reject_anonymous_callers_with_401(string url)
    {
        await using var app = await Fixture.StartAsync();

        var response = await app.Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task Ex2_Me_returns_the_callers_claims()
    {
        await using var app = await Fixture.StartAsync();

        var response = await app.Client.SendAsync(Fixture.Get("/me", Fixture.TokenFor(Fixture.Ada)));
        var me = await response.Content.ReadFromJsonAsync<Me>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(("u-ada", "Ada"), (me!.Id, me.Name));
        Assert.Equal(["admin", "user"], me.Roles);
    }

    [Fact]
    public async Task Ex2_Admin_policy_403_for_users_200_for_admins()
    {
        await using var app = await Fixture.StartAsync();

        var asBob = await app.Client.SendAsync(Fixture.Get("/admin/stats", Fixture.TokenFor(Fixture.Bob)));
        var asAda = await app.Client.SendAsync(Fixture.Get("/admin/stats", Fixture.TokenFor(Fixture.Ada)));

        Assert.Equal(HttpStatusCode.Forbidden, asBob.StatusCode);      // authenticated, but not allowed
        Assert.Equal(HttpStatusCode.OK, asAda.StatusCode);
    }

    [Fact]
    public async Task Ex2_Expired_tokens_are_rejected()
    {
        await using var app = await Fixture.StartAsync();
        var yesterday = new FakeTimeProvider(DateTimeOffset.UtcNow.AddDays(-1));

        var response = await app.Client.SendAsync(Fixture.Get("/me", Fixture.TokenFor(Fixture.Ada, time: yesterday)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Ex2_Tokens_from_another_issuer_key_or_audience_are_rejected()
    {
        await using var app = await Fixture.StartAsync();
        string[] forged =
        [
            Fixture.TokenFor(Fixture.Ada, Fixture.Settings with { SigningKey = "an-attackers-own-signing-key-32-bytes!!!" }),
            Fixture.TokenFor(Fixture.Ada, Fixture.Settings with { Issuer = "https://evil.test" }),
            Fixture.TokenFor(Fixture.Ada, Fixture.Settings with { Audience = "some-other-api" }),
        ];

        foreach (var token in forged)
        {
            var response = await app.Client.SendAsync(Fixture.Get("/me", token));
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task Ex2_A_tampered_payload_breaks_the_signature()
    {
        await using var app = await Fixture.StartAsync();
        var parts = Fixture.TokenFor(Fixture.Bob).Split('.');
        var json = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[1])).Replace("\"user\"", "\"admin\"");
        var tampered = $"{parts[0]}.{Base64UrlEncoder.Encode(json)}.{parts[2]}";

        var response = await app.Client.SendAsync(Fixture.Get("/admin/stats", tampered));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Ex3_Owners_can_read_their_own_documents_only()
    {
        await using var app = await Fixture.StartAsync();
        var bob = Fixture.TokenFor(Fixture.Bob);

        var own = await app.Client.SendAsync(Fixture.Get("/documents/2", bob));
        var someoneElses = await app.Client.SendAsync(Fixture.Get("/documents/1", bob));
        var missing = await app.Client.SendAsync(Fixture.Get("/documents/99", bob));

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal("Bob's notes", (await own.Content.ReadFromJsonAsync<Document>())!.Title);
        Assert.Equal(HttpStatusCode.Forbidden, someoneElses.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Ex3_Admins_can_read_every_document()
    {
        await using var app = await Fixture.StartAsync();

        var response = await app.Client.SendAsync(Fixture.Get("/documents/2", Fixture.TokenFor(Fixture.Ada)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public class PasswordServiceTests
{
    private readonly PasswordService _passwords = new(iterations: 1_000);   // low only to keep tests fast

    [Fact]
    public void Ex4_Round_trip()
    {
        var stored = _passwords.Hash("correct horse battery staple");

        Assert.True(_passwords.Verify("correct horse battery staple", stored));
        Assert.False(_passwords.Verify("correct horse battery stapl", stored));
        Assert.DoesNotContain("correct", stored);
    }

    [Fact]
    public void Ex4_Same_password_hashes_differently_every_time()
    {
        Assert.NotEqual(_passwords.Hash("hunter2"), _passwords.Hash("hunter2"));
    }

    [Fact]
    public void Ex4_Format_is_iterations_salt_hash()
    {
        var parts = _passwords.Hash("hunter2").Split('.');

        Assert.Equal(3, parts.Length);
        Assert.Equal("1000", parts[0]);
        Assert.Equal(16, Convert.FromBase64String(parts[1]).Length);
        Assert.Equal(32, Convert.FromBase64String(parts[2]).Length);
    }

    [Fact]
    public void Ex4_Old_hashes_still_verify_after_the_work_factor_is_raised()
    {
        var old = new PasswordService(iterations: 500).Hash("hunter2");

        Assert.True(new PasswordService(iterations: 2_000).Verify("hunter2", old));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("1000.only-two")]
    [InlineData("abc.AAAA.AAAA")]
    [InlineData("1000.!!!.???")]
    [InlineData("0.AAAAAAAAAAAAAAAAAAAAAA==.AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
    public void Ex4_Malformed_stored_values_are_false_not_exceptions(string stored) =>
        Assert.False(_passwords.Verify("hunter2", stored));
}

public class WebhookTests
{
    private const string Secret = "whsec_test";
    private const string Body = """{"event":"task.completed","id":7}""";
    private static readonly string Hex = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(Body)));

    [Fact]
    public void Ex5_Accepts_a_valid_signature_in_any_supported_form()
    {
        Assert.True(Webhook.IsValidSignature(Body, Hex, Secret));
        Assert.True(Webhook.IsValidSignature(Body, Hex.ToLowerInvariant(), Secret));
        Assert.True(Webhook.IsValidSignature(Body, "sha256=" + Hex.ToLowerInvariant(), Secret));
    }

    [Fact]
    public void Ex5_Rejects_a_changed_body_or_secret()
    {
        Assert.False(Webhook.IsValidSignature(Body.Replace("7", "8"), Hex, Secret));
        Assert.False(Webhook.IsValidSignature(Body, Hex, "another-secret"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("sha256=")]
    [InlineData("zzzz")]
    [InlineData("sha256=abcd")]
    public void Ex5_Rejects_malformed_signatures_without_throwing(string header) =>
        Assert.False(Webhook.IsValidSignature(Body, header, Secret));
}
