using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace M19.Security.Solutions;

public sealed record JwtSettings(string Issuer, string Audience, string SigningKey, TimeSpan Lifetime)
{
    public SymmetricSecurityKey Key => new(Encoding.UTF8.GetBytes(SigningKey));
}

public sealed record AppUser(string Id, string Name, IReadOnlyList<string> Roles);

// EXERCISE 1: Issue a signed JWT.
//   Claims: "sub" = user.Id, "name" = user.Name, one "role" claim per role.
//   Issuer and audience from settings; notBefore = now; expires = now + Lifetime (now comes from TimeProvider);
//   signed with settings.Key using HMAC-SHA256 (SecurityAlgorithms.HmacSha256).
//   Return the compact string (JwtSecurityTokenHandler.WriteToken).
public sealed class TokenService(JwtSettings settings, TimeProvider time)
{
    public string CreateToken(AppUser user)
    {
        var now = time.GetUtcNow().UtcDateTime;
        List<Claim> claims = [new("sub", user.Id), new("name", user.Name), .. user.Roles.Select(role => new Claim("role", role))];

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now,
            expires: now + settings.Lifetime,
            signingCredentials: new SigningCredentials(settings.Key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public sealed record Document(int Id, string OwnerId, string Title);

/// <summary>The requirement is a marker; the handler below holds the logic.</summary>
public sealed class DocumentOwnerRequirement : IAuthorizationRequirement;

// EXERCISE 3: Resource-based authorization. The caller may access a document when they own it
//   (their "sub" claim equals document.OwnerId) OR they are in the "admin" role.
//   Call context.Succeed(requirement) to allow. Doing nothing means "not allowed by me".
public sealed class DocumentOwnerHandler : AuthorizationHandler<DocumentOwnerRequirement, Document>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, DocumentOwnerRequirement requirement, Document resource)
    {
        if (context.User.FindFirstValue("sub") == resource.OwnerId || context.User.IsInRole("admin"))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

public static class SecuritySetup
{
    public const string AdminOnly = "AdminOnly";

    // EXERCISE 2a: Wire up authentication and authorization.
    //   - AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...) with
    //       options.MapInboundClaims = false   (keep "sub"/"role" as-is instead of long XML-era URIs)
    //       TokenValidationParameters: ValidIssuer, ValidAudience, IssuerSigningKey from settings,
    //       ClockSkew = TimeSpan.Zero, NameClaimType = "name", RoleClaimType = "role"
    //   - AddAuthorization with a policy named AdminOnly that requires the "admin" role
    //   - register DocumentOwnerHandler as a singleton IAuthorizationHandler
    public static IServiceCollection AddAppSecurity(this IServiceCollection services, JwtSettings settings)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = settings.Issuer,
                    ValidAudience = settings.Audience,
                    IssuerSigningKey = settings.Key,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = "name",
                    RoleClaimType = "role",
                };
            });

        services.AddAuthorization(options =>
            options.AddPolicy(AdminOnly, policy => policy.RequireRole("admin")));

        services.AddSingleton<IAuthorizationHandler, DocumentOwnerHandler>();
        return services;
    }

    // EXERCISE 2b + 3: Map the endpoints (the test host has already called UseAuthentication/UseAuthorization).
    //   GET /public          -> 200 "hello", no token needed
    //   GET /me              -> requires a valid token; returns { id = sub claim, name, roles = all role claims }
    //   GET /admin/stats     -> requires the AdminOnly policy; returns { users = 3 }
    //   GET /documents/{id}  -> requires a valid token; 404 when the id is unknown;
    //                           otherwise ask IAuthorizationService.AuthorizeAsync(user, document, new DocumentOwnerRequirement())
    //                           and return the document, or 403 (Results.Forbid()) when it fails.
    public static IEndpointRouteBuilder MapSecureEndpoints(this IEndpointRouteBuilder app, IReadOnlyList<Document> documents)
    {
        app.MapGet("/public", () => "hello");

        app.MapGet("/me", (ClaimsPrincipal user) => new
        {
            id = user.FindFirstValue("sub"),
            name = user.Identity?.Name,
            roles = user.FindAll("role").Select(c => c.Value).ToArray(),
        }).RequireAuthorization();

        app.MapGet("/admin/stats", () => new { users = 3 }).RequireAuthorization(AdminOnly);

        app.MapGet("/documents/{id:int}", async (int id, ClaimsPrincipal user, IAuthorizationService authorization) =>
        {
            var document = documents.FirstOrDefault(d => d.Id == id);
            if (document is null) return Results.NotFound();

            var result = await authorization.AuthorizeAsync(user, document, new DocumentOwnerRequirement());
            return result.Succeeded ? Results.Ok(document) : Results.Forbid();
        }).RequireAuthorization();

        return app;
    }
}

// EXERCISE 4: Password hashing with PBKDF2.
//   Hash(password): random 16-byte salt (RandomNumberGenerator), Rfc2898DeriveBytes.Pbkdf2 with
//     HMAC-SHA256 and a 32-byte output; return "{iterations}.{saltBase64}.{hashBase64}".
//   Verify(password, stored): parse the three parts (anything malformed -> false, never throw),
//     recompute with the STORED iteration count and salt, compare with
//     CryptographicOperations.FixedTimeEquals (a normal comparison leaks timing information).
public sealed class PasswordService(int iterations = 210_000)
{
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var storedIterations) || storedIterations <= 0) return false;

        var salt = new byte[SaltSize];
        var expected = new byte[HashSize];
        if (!Convert.TryFromBase64String(parts[1], salt, out var saltLength) || saltLength != SaltSize) return false;
        if (!Convert.TryFromBase64String(parts[2], expected, out var hashLength) || hashLength != HashSize) return false;

        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, storedIterations, HashAlgorithmName.SHA256, HashSize);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

// EXERCISE 5: Verify a webhook signature (how Stripe, GitHub and friends authenticate callbacks).
//   The sender computes HMAC-SHA256(secret, body) and sends it as lowercase or uppercase hex,
//   optionally prefixed with "sha256=". Return true only for a matching signature.
//   Malformed input -> false. Compare in constant time.
public static class Webhook
{
    public static bool IsValidSignature(string body, string signatureHeader, string secret)
    {
        const string prefix = "sha256=";
        var hex = signatureHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? signatureHeader[prefix.Length..] : signatureHeader;

        var provided = new byte[HMACSHA256.HashSizeInBytes];
        if (hex.Length != provided.Length * 2 || Convert.FromHexString(hex, provided, out _, out _) != System.Buffers.OperationStatus.Done)
            return false;

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body));
        return CryptographicOperations.FixedTimeEquals(expected, provided);
    }
}
