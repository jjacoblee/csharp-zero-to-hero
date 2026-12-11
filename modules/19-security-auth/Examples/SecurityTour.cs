using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace M19.Security.Examples;

public class SecurityTour
{
    [Fact]
    public void A_ClaimsPrincipal_is_who_the_caller_is()
    {
        // TS: req.user. In ASP.NET Core it is HttpContext.User, always present, possibly anonymous.
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        var ada = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "42"), new Claim(ClaimTypes.Role, "admin"), new Claim("scope", "tasks:read")],
            authenticationType: "Bearer"));      // passing an authenticationType is what makes it "authenticated"

        Assert.False(anonymous.Identity!.IsAuthenticated);
        Assert.True(ada.Identity!.IsAuthenticated);
        Assert.Equal("42", ada.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.True(ada.IsInRole("admin"));
        Assert.True(ada.HasClaim("scope", "tasks:read"));
    }

    [Fact]
    public void A_jwt_is_signed_not_encrypted()
    {
        // header.payload.signature, each part base64url. Anyone can READ the payload.
        // The signature only proves who issued it and that it was not modified.
        const string payloadJson = """{"sub":"42","role":"admin"}""";
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(payloadJson)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var decoded = Encoding.UTF8.GetString(Base64Url(payload));

        Assert.Equal(payloadJson, decoded);      // so: never put secrets in a token
    }

    [Fact]
    public void An_hmac_signature_detects_tampering()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var signature = HMACSHA256.HashData(key, "amount=10"u8);

        Assert.True(CryptographicOperations.FixedTimeEquals(signature, HMACSHA256.HashData(key, "amount=10"u8)));
        Assert.False(CryptographicOperations.FixedTimeEquals(signature, HMACSHA256.HashData(key, "amount=1000"u8)));
    }

    [Fact]
    public void Passwords_are_hashed_with_a_slow_salted_function_never_a_plain_hash()
    {
        // SHA-256 is FAST, which is exactly wrong for passwords: an attacker tries billions per second.
        // PBKDF2 / bcrypt / Argon2 are deliberately slow and salted (same password -> different hash).
        var salt1 = RandomNumberGenerator.GetBytes(16);
        var salt2 = RandomNumberGenerator.GetBytes(16);

        var hash1 = Rfc2898DeriveBytes.Pbkdf2("hunter2", salt1, 100_000, HashAlgorithmName.SHA256, 32);
        var hash2 = Rfc2898DeriveBytes.Pbkdf2("hunter2", salt2, 100_000, HashAlgorithmName.SHA256, 32);

        Assert.NotEqual(hash1, hash2);
        Assert.Equal(hash1, Rfc2898DeriveBytes.Pbkdf2("hunter2", salt1, 100_000, HashAlgorithmName.SHA256, 32));
    }

    [Fact]
    public void Use_the_cryptographic_rng_for_anything_secret()
    {
        // Random / Random.Shared are predictable. Tokens, salts, keys and reset codes use RandomNumberGenerator.
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var pin = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        Assert.Equal(64, token.Length);
        Assert.Equal(6, pin.Length);
    }

    private static byte[] Base64Url(string value)
    {
        var s = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
