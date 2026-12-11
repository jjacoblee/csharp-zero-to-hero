# Solutions explained · 19 · Security: authentication, authorization and handling secrets

Come here **after** you have tried the exercise. Each solution is walked through line by line: the
animation highlights one line at a time and shows the values while it runs, with a concrete example
input. Below it you find the same steps as text, and the reasons the solution is written this way.

The concepts are explained in the [module README](../README.md). The code is in this folder.

## Exercise 1

### TokenService.CreateToken

*Traced with user (id "u1", name "Ada", roles [admin])*

![Line-by-line walkthrough of TokenService.CreateToken](../media/sol1.gif)

<sub>[Open as a video](../media/sol1.mp4) to pause on any step.</sub>

```csharp
public sealed class TokenService(JwtSettings settings, TimeProvider time)
{
    public string CreateToken(AppUser user)
    {
        var now = time.GetUtcNow().UtcDateTime;
        List<Claim> claims = [new("sub", user.Id), new("name", user.Name),
            .. user.Roles.Select(role => new Claim("role", role))];

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now,
            expires: now + settings.Lifetime,
            signingCredentials: new SigningCredentials(settings.Key,
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 5 | The clock is injected, so expiry can be tested without waiting. | `now = 12:00:00 UTC` |
| 6 | Claims are statements about the user. '..' spreads one role claim per role into the list. | `sub = u1`<br>`name = Ada`<br>`role = admin` |
| 10 | Who issued the token, and who it is meant for. | `iss = my-api`<br>`aud = my-clients` |
| 14 | Valid from now until now + lifetime. Short lifetimes limit the damage of a stolen token. | `nbf = 12:00`<br>`exp = 12:15` |
| 15 | Sign header + payload with the secret key (HMAC-SHA256). | `signature = HMAC(key, header.payload)` |
| 18 | Serialise to three base64url parts joined by dots. | `eyJhbGci... . eyJzdWIi... . Xk9s...` |

**Why it is written this way**

- A JWT is **signed, not encrypted**: anyone can read the payload. Never put secrets in it. The signature only proves that it has not been altered.
- Because the token carries the claims, the API can check it without a database lookup. The price: it cannot easily be revoked before it expires, which is why lifetimes are short.
- In production the tokens usually come from an identity provider (Entra ID, Auth0, Keycloak). Creating one by hand shows what the API will later validate.

## Exercise 2

### AddAppSecurity

*What the API checks on every incoming token*

![Line-by-line walkthrough of AddAppSecurity](../media/sol2a.gif)

<sub>[Open as a video](../media/sol2a.mp4) to pause on any step.</sub>

```csharp
public static IServiceCollection AddAppSecurity(this IServiceCollection services,
    JwtSettings settings)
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
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Authentication answers 'who are you?'. The default scheme: bearer tokens in the Authorization header. | `scheme = Bearer` |
| 7 | Keep claim names exactly as they are in the token (sub, name, role) instead of long legacy names. | `claims keep short names` |
| 10 | Accept only tokens from OUR issuer... | `iss must be my-api` |
| 11 | ...that were issued FOR this API... | `aud must be my-clients` |
| 12 | ...and whose signature matches our key. A token changed by one character fails here. | `signature must verify` |
| 13 | By default expired tokens are tolerated for 5 minutes. Zero makes expiry exact. | `expired = rejected at once` |
| 15 | Tell the framework which claims mean 'name' and 'role', so IsInRole and Identity.Name work. | `User.IsInRole("admin") reads "role"` |
| 20 | Authorization answers 'may you do this?'. A named policy: requires the role admin. | `AdminOnly = role admin` |
| 22 | Register the handler for the per-document rule of exercise 3. | `handler registered` |

**Why it is written this way**

- Issuer, audience, signature and lifetime are all validated by default. The danger is switching one **off** to "make it work"; then anyone's token, or an expired one, is accepted.
- Named policies keep rules out of endpoints: the endpoint says *AdminOnly*; what that means is defined once.

### MapSecureEndpoints

*Four endpoints, four levels of protection*

![Line-by-line walkthrough of MapSecureEndpoints](../media/sol2b.gif)

<sub>[Open as a video](../media/sol2b.mp4) to pause on any step.</sub>

```csharp
public static IEndpointRouteBuilder MapSecureEndpoints(this IEndpointRouteBuilder app,
    IReadOnlyList<Document> documents)
{
    app.MapGet("/public", () => "hello");

    app.MapGet("/me", (ClaimsPrincipal user) => new
    {
        id = user.FindFirstValue("sub"),
        name = user.Identity?.Name,
        roles = user.FindAll("role").Select(c => c.Value).ToArray(),
    }).RequireAuthorization();

    app.MapGet("/admin/stats", () => new { users = 3 }).RequireAuthorization(AdminOnly);

    app.MapGet("/documents/{id:int}", async (int id, ClaimsPrincipal user,
        IAuthorizationService authorization) =>
    {
        var document = documents.FirstOrDefault(d => d.Id == id);
        if (document is null) return Results.NotFound();

        var result = await authorization.AuthorizeAsync(user, document,
            new DocumentOwnerRequirement());
        return result.Succeeded ? Results.Ok(document) : Results.Forbid();
    }).RequireAuthorization();

    return app;
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | No requirement: anyone may call it. | `no token: 200` |
| 11 | /me: any VALID token. The ClaimsPrincipal parameter is the authenticated user. | `no token: 401`<br>`valid token: 200 { id, name, roles }` |
| 13 | /admin/stats: the token must also satisfy the AdminOnly policy. | `user token: 403 Forbidden`<br>`admin token: 200` |
| 18 | /documents/{id}: the rule depends on WHICH document. Load it first. | `document 2, owner u2` |
| 19 | Unknown id: 404. |  |
| 21 | Ask the authorization service: may THIS user access THIS document? | `user u1, owner u2` |
| 23 | The handler from exercise 3 decides. Not the owner and not an admin: 403. | `u1 on u2's document: 403`<br>`u2 or an admin: 200` |

**Why it is written this way**

- 401 means "I do not know who you are"; 403 means "I know, and the answer is no". Clients treat them differently (log in again versus give up).
- Role checks cannot express "only your own documents". That needs the resource in hand, hence the imperative `AuthorizeAsync` call inside the endpoint.
- Forgetting the ownership check is the most common serious API vulnerability (broken object-level authorization): logged-in users reading other users' data by changing an id.

## Exercise 3

### DocumentOwnerHandler

*Traced with user "u1" and a document owned by "u2"*

![Line-by-line walkthrough of DocumentOwnerHandler](../media/sol3.gif)

<sub>[Open as a video](../media/sol3.mp4) to pause on any step.</sub>

```csharp
public sealed class DocumentOwnerHandler : AuthorizationHandler<DocumentOwnerRequirement, Document>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        DocumentOwnerRequirement requirement, Document resource)
    {
        if (context.User.FindFirstValue("sub") == resource.OwnerId || context.User.IsInRole("admin"))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 1 | A handler for one requirement and one kind of resource. | `resource = Document(2, owner u2)` |
| 6 | Is the caller the owner? | `"u1" == "u2"?  no` |
| 6 | Or an admin? | `admin?  no` |
| 7 | Succeed is called only when a rule is met. Here it is not called. | `(not called)` |
| 9 | Not calling Succeed means 'not granted by me'. Nobody granted it, so the result is: denied. | `result.Succeeded = false` |

**Why it is written this way**

- Authorization is *deny by default*: access needs an explicit `Succeed`. A handler that forgets to act fails safe.
- The rule lives in one class and can be unit-tested with a fake user and a document, no web server needed.
- Handlers do not call `Fail()` for "not me": another handler for the same requirement may still grant access.

## Exercise 4

### PasswordService.Hash

*Traced with password = "correct horse"*

![Line-by-line walkthrough of PasswordService.Hash](../media/sol4a.gif)

<sub>[Open as a video](../media/sol4a.mp4) to pause on any step.</sub>

```csharp
public string Hash(string password)
{
    var salt = RandomNumberGenerator.GetBytes(SaltSize);
    var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256,
        HashSize);
    return $"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | A fresh random SALT for every password, from the cryptographic generator. | `salt = 16 random bytes` |
| 4 | PBKDF2 mixes password and salt 210 000 times. Deliberately slow. | `hash = 32 bytes   (~100 ms)` |
| 6 | Store everything needed to verify later, in one string: iterations, salt, hash. | `210000.q83v...==.Zk1x...=` |

**Why it is written this way**

- The salt makes two users with the same password get different hashes, and makes precomputed tables useless.
- Slowness is the point: a login pays 100 ms once, an attacker with a stolen database pays it for **every guess**.
- Storing the iteration count with the hash lets you raise it later without breaking existing passwords.
- Never use a fast hash (SHA-256, MD5) alone for passwords, and never encrypt them: nobody should be able to get them back.

### PasswordService.Verify

*Traced with the right password and the stored string from part 1*

![Line-by-line walkthrough of PasswordService.Verify](../media/sol4b.gif)

<sub>[Open as a video](../media/sol4b.mp4) to pause on any step.</sub>

```csharp
public bool Verify(string password, string stored)
{
    var parts = stored.Split('.');
    if (parts.Length != 3 || !int.TryParse(parts[0],
        out var storedIterations) || storedIterations <= 0) return false;

    var salt = new byte[SaltSize];
    var expected = new byte[HashSize];
    if (!Convert.TryFromBase64String(parts[1], salt,
        out var saltLength) || saltLength != SaltSize) return false;
    if (!Convert.TryFromBase64String(parts[2], expected,
        out var hashLength) || hashLength != HashSize) return false;

    var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, storedIterations,
        HashAlgorithmName.SHA256, HashSize);
    return CryptographicOperations.FixedTimeEquals(actual, expected);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 3 | Take the stored string apart. | `parts = [210000, salt, hash]` |
| 4 | Anything malformed is simply 'not verified': false, never an exception. | `3 parts, iterations = 210000: ok` |
| 9 | Decode the salt... | `salt: 16 bytes` |
| 11 | ...and the expected hash. | `expected: 32 bytes` |
| 14 | Hash the ENTERED password with the STORED salt and iteration count. | `actual: 32 bytes` |
| 16 | Compare in constant time: the comparison takes equally long wherever the first difference is. | `equal -> true` |

**Why it is written this way**

- A normal comparison stops at the first differing byte. Measuring response times then reveals how many leading bytes were right: a *timing attack*. `FixedTimeEquals` always looks at every byte.
- Using the stored iteration count (not the current setting) keeps old hashes verifiable after the setting is raised.
- In an ASP.NET Core application, prefer the built-in `PasswordHasher<T>`. This exercise shows what it does.

## Exercise 5

### Webhook.IsValidSignature

*Traced with header  "sha256=5d41..."  and our shared secret*

![Line-by-line walkthrough of Webhook.IsValidSignature](../media/sol5.gif)

<sub>[Open as a video](../media/sol5.mp4) to pause on any step.</sub>

```csharp
public static bool IsValidSignature(string body, string signatureHeader, string secret)
{
    const string prefix = "sha256=";
    var hex = signatureHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
        ? signatureHeader[prefix.Length..] : signatureHeader;

    var provided = new byte[HMACSHA256.HashSizeInBytes];
    if (hex.Length != provided.Length * 2 || Convert.FromHexString(hex, provided, out _,
        out _) != System.Buffers.OperationStatus.Done)
        return false;

    var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret),
        Encoding.UTF8.GetBytes(body));
    return CryptographicOperations.FixedTimeEquals(expected, provided);
}
```

| Lines | What happens | Values at that moment |
| --- | --- | --- |
| 4 | Senders usually prefix the algorithm. Strip it if present. | `hex = 5d41...  (64 characters)` |
| 7 | A SHA-256 signature is always 32 bytes. | `provided = 32 bytes` |
| 8 | Wrong length or not hex: reject. No exceptions for bad input. | `decoded: ok` |
| 12 | Compute what the signature SHOULD be: HMAC of the exact body bytes with the shared secret. | `expected = HMAC(secret, body)` |
| 14 | Compare in constant time. | `equal -> true`<br>`(body changed by 1 byte -> false)` |

**Why it is written this way**

- A webhook endpoint is public: anyone can post to it. Only the real sender knows the secret, so only they can produce a signature that matches the body.
- Sign the **raw** body exactly as received. Parsing the JSON and serialising it again changes spacing and breaks the signature.
- Real providers also sign a timestamp, and you reject old ones, so that a captured request cannot be replayed later.
