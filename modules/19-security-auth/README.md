# 19 · Security: authentication, authorization and handling secrets

**Level:** expert · **Time:** 3 hours · **Prerequisites:** 07, 08, 09

<!-- real-world:start -->
## Real-world example

**The situation.** The SQL `sa` password is in `appsettings.json` on a shared drive. The internal
API checks a key that is hard-coded in three programs. The webhook endpoint accepts any request.

**What goes wrong.** Secrets end up in files and in Git history, where they stay forever. Home-made
login stores passwords as fast hashes that a laptop can reverse in hours. Anyone who finds the
webhook address can send it fake orders.

**The solved pattern.** **Use the standards, and keep secrets out of the code.** Signed tokens for
who you are, policies for what you may do, slow salted hashes for passwords, secrets supplied by the
server at runtime, and HMAC signatures on webhooks, checked in constant time. These are the same
building blocks every bank and cloud provider uses. Exercise 1 issues tokens, 2 and 3 decide access,
4 hashes passwords, and 5 checks a webhook signature.

**Interview version:** "Explain how HTTPS works."
**Job version:** nothing secret in the repository, and a copied file share gives an attacker nothing
they can use.
<!-- real-world:end -->

<!-- plain-words:start -->
## In plain words

> **New to C#, or never used TypeScript?** This section explains the topic from scratch, and it is
> all you need for the exercises. The TypeScript and Node comparisons elsewhere on this page are an
> optional shortcut for readers who know those. Unknown word? See the [glossary](../../docs/GLOSSARY.md).

Security for a web API comes down to two questions that are easy to mix up:

| Question | Name | Failure answer |
| --- | --- | --- |
| **Who are you?** | authentication ("authN") | `401 Unauthorized`: I do not know who you are |
| **Are you allowed to do this?** | authorization ("authZ") | `403 Forbidden`: I know who you are, and no |

Think of an office building. Showing your badge at the door is authentication. Whether that badge
opens the server room is authorization.

```mermaid
flowchart LR
    R["Request<br/>Authorization: Bearer eyJ..."] --> A{"Authentication<br/>is the token valid?"}
    A -- "no token / invalid" --> E1["401"]
    A -- "valid: now we know the user" --> Z{"Authorization<br/>may this user do this?"}
    Z -- no --> E2["403"]
    Z -- yes --> EP["Endpoint runs"]
```

### Tokens

An API does not show a login page. The caller logs in somewhere once and receives a **token**, a
signed piece of text, and sends it with every request in a header. The usual format is a **JWT**
(JSON Web Token, pronounced "jot"). It has three parts separated by dots:

```text
eyJhbGciOiJIUzI1NiJ9 . eyJzdWIiOiI0MiIsInJvbGUiOiJhZG1pbiJ9 . 3q2-7wEx...
       header                       payload                    signature
```

- The **payload** holds **claims**: statements about the user, such as `sub` (the user id),
  `name`, `role`, and `exp` (when the token expires).
- The **signature** is computed from the header, the payload and a secret key. Change a single
  character of the payload and the signature no longer fits.

A token is **signed, not encrypted**: anyone can read it (paste one into a JWT decoder), nobody
can change it. So never put secrets in a token.

```mermaid
sequenceDiagram
    participant U as User
    participant L as Login service
    participant A as Your API
    U->>L: name + password
    L-->>U: token (signed, expires in 15 min)
    U->>A: GET /documents/7 + token
    A->>A: check signature, issuer, audience, expiry
    A-->>U: 200 with the document, or 401 / 403
```

### Storing passwords and comparing secrets

- **Never store a password.** Store a **hash**: the result of a one-way function. To check a login
  you hash the entered password again and compare. Use a deliberately slow function made for
  passwords (PBKDF2, bcrypt, Argon2) so that guessing billions of passwords is too expensive.
- A **salt** is a random value added per user before hashing, so that two users with the same
  password get different hashes.
- When comparing secrets, a normal `==` stops at the first different character. An attacker can
  measure that tiny time difference. A **constant-time** comparison always takes equally long.
- An **HMAC** is a signature made with a shared secret: both sides can compute it, nobody else can.
  It is how a payment provider proves that a webhook call really comes from them.

### Key terms

| Term | Meaning in plain words |
| --- | --- |
| **authentication** | establishing who the caller is |
| **authorization** | deciding what that caller may do |
| **JWT** | a signed token carrying claims |
| **claim** | one statement about the user: `role = admin` |
| **bearer token** | "whoever carries this token is treated as its owner", so keep it secret |
| **issuer / audience** | who created the token / which API it is meant for |
| **policy** | a named authorization rule, e.g. `AdminOnly` |
| **resource-based authorization** | a rule that depends on the object itself: "is this *your* document?" |
| **hash** | a one-way fingerprint of data |
| **salt** | random data mixed in before hashing |
| **PBKDF2** | a slow, password-grade hash function built into .NET |
| **HMAC** | a hash that also needs a secret key: a signature both sides can compute |
| **constant-time comparison** | a comparison whose duration does not reveal where the difference is |
| **webhook** | an HTTP call another system makes to *you* when something happens |
<!-- plain-words:end -->

> **On .NET Framework** (the classic Windows-only runtime)
>
> The ASP.NET Core authentication and authorization middleware does not exist on Framework.
> Equivalents: OWIN/Katana security middleware (`Microsoft.Owin.Security.Jwt`, cookies, OpenID
> Connect), Windows authentication through IIS, or the older Forms authentication, with
> `[Authorize]` and `ClaimsPrincipal` on top. Policies become custom `AuthorizeAttribute` filters.
> For password hashing use `Rfc2898DeriveBytes` with an explicit iteration count and SHA-256
> (possible from 4.7.2), and never the old Membership defaults.
>
> More: [module 22, .NET Framework for modern .NET developers](../22-dotnet-framework/README.md).

## The short version, for experienced developers

Two words that get mixed up:

- **Authentication (authn):** who are you? Fails with **401 Unauthorized**.
- **Authorization (authz):** are you allowed to do this? Fails with **403 Forbidden**.

ASP.NET Core splits them into two middleware (`UseAuthentication`, `UseAuthorization`) and two
service registrations. Authentication turns a credential (cookie, bearer token, API key) into a
`ClaimsPrincipal` on `HttpContext.User`. Authorization evaluates policies against that principal.

## Coming from TypeScript

| Express / NestJS | ASP.NET Core |
| --- | --- |
| `passport` strategy | authentication **scheme** + handler (`AddJwtBearer`, `AddCookie`, `AddOpenIdConnect`) |
| `req.user` | `HttpContext.User` (a `ClaimsPrincipal`), or just a `ClaimsPrincipal` endpoint parameter |
| `jsonwebtoken.verify(token, key)` in middleware | `AddJwtBearer` with `TokenValidationParameters` |
| `@UseGuards(AuthGuard)` | `.RequireAuthorization()` / `[Authorize]` |
| `@Roles('admin')` + `RolesGuard` | `.RequireAuthorization("AdminOnly")` with a named **policy** |
| CASL / hand-written ownership checks | resource-based authorization: `IAuthorizationService` + `AuthorizationHandler<TRequirement, TResource>` |
| `bcrypt.hash` | `PasswordHasher<TUser>` (ASP.NET Core Identity) or `Rfc2898DeriveBytes.Pbkdf2` |
| `crypto.timingSafeEqual` | `CryptographicOperations.FixedTimeEquals` |
| `.env` + `dotenv` | user secrets in dev, environment variables / a vault in prod (module 08) |

## The pipeline

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://login.example.com";   // real apps: keys are fetched from the IdP
        options.Audience = "tasks-api";
    });
builder.Services.AddAuthorization(options =>
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("admin")));

app.UseAuthentication();   // who are you?  -> HttpContext.User
app.UseAuthorization();    // may you?      -> 401 / 403 / continue

app.MapGet("/me", (ClaimsPrincipal user) => ...).RequireAuthorization();
app.MapGet("/admin", () => ...).RequireAuthorization("AdminOnly");
```

In production you almost never **issue** tokens yourself: an identity provider (Entra ID, Auth0,
Keycloak, Duende) does, signing with an asymmetric key, and your API only validates using the
provider's published keys (`Authority`). Exercise 1 has you issue one with a symmetric key because
building a token by hand is the fastest way to understand what the validator checks.

## What a JWT validator checks

Signature (was it issued by who we trust, unmodified), **issuer**, **audience** (was it meant for
*this* API), lifetime (`nbf`/`exp`, with a default 5 minute `ClockSkew`). The tests forge a token
for each of those and expect 401. A JWT is **signed, not encrypted**: anyone can read the payload.

## Policies beat roles, resources beat policies

- **Role checks** (`RequireRole`) are the bluntest tool.
- **Policies** name a rule (`"CanApproveInvoices"`) and keep the definition in one place, so it can
  change from "role = manager" to "claim + business hours" without touching endpoints.
- **Resource-based** checks answer "may *this user* touch *this record*?", which is where real bugs
  live. A route that is `[Authorize]` but returns any id you ask for is **IDOR / broken object
  level authorization**, number one on the OWASP API Security Top 10. Exercise 3 is the fix.

## Passwords, secrets and comparisons

- Hash passwords with a **slow, salted** function (PBKDF2, bcrypt, Argon2). Store the work factor
  with the hash so you can raise it later (the tests check this).
- Compare secrets in **constant time** (`FixedTimeEquals`); `==` returns early and leaks position.
- Random secrets come from `RandomNumberGenerator`, never `Random`.
- Secrets never live in `appsettings.json` or git. Dev: `dotnet user-secrets`. Prod: environment
  variables, Key Vault / Secrets Manager, managed identity.

## Supply chain

Building this module produces a real example. `Microsoft.AspNetCore.Authentication.JwtBearer`
transitively pulls an older `Microsoft.Bcl.Cryptography` that NuGet flags (`NU1903`, a known
advisory). The root `Directory.Packages.props` pins the patched version with
`CentralPackageTransitivePinningEnabled`: the equivalent of npm `overrides`. Remove the pin and
run `dotnet restore` to see the warning. `dotnet list package --vulnerable --include-transitive`
is the `npm audit` of .NET, and belongs in CI.

## Run it

```bash
dotnet test --project modules/19-security-auth --filter-namespace "*.Examples"
dotnet test --project modules/19-security-auth --filter-namespace "*.Tests"
```

## Exercises, step by step

Open `Exercises/Security.cs`. This module teaches you to use the security building blocks of .NET correctly. In real projects, never invent your own cryptography: always compose the proven pieces, as you do here.

Each exercise has an animation of the **idea** (no solution code in it), a plan in plain words, and
hints you can open one at a time. Try for at least ten minutes before opening a hint. When your
tests are green, or when you are truly stuck, each exercise links to its **solution explained line
by line**, with a second animation that steps through the finished code.

### Exercise 1 · `TokenService.CreateToken`

![Animated explanation of exercise 1](media/ex1.gif)

<sub>Too fast? [Open the same clip as a video](media/ex1.mp4) that you can pause and step through.</sub>

Create a signed JWT for a user. It contains the user's id, name and roles, says who issued it and for whom, and expires after the configured lifetime.

**New ideas you will use**

- A claim is a name and a value: `new Claim("sub", user.Id)`. A user with two roles gets two `role` claims.
- The current time comes from the injected `TimeProvider` (module 11), so tests can check expiry without waiting.
- `SigningCredentials(key, SecurityAlgorithms.HmacSha256)` describes how to sign.

**A plan in plain words**

1. Build the list of claims: `sub`, `name`, and one `role` per role.
2. Create a `JwtSecurityToken` with issuer, audience, claims, `notBefore: now`, `expires: now + settings.Lifetime` and the signing credentials.
3. Return `new JwtSecurityTokenHandler().WriteToken(token)`.

<details>
<summary>Hint 1</summary>

`var now = time.GetUtcNow().UtcDateTime;` because the token classes want a `DateTime`.

</details>

<details>
<summary>Hint 2</summary>

`List<Claim> claims = [new("sub", user.Id), new("name", user.Name), .. user.Roles.Select(r => new Claim("role", r))];`

</details>

**Common mistakes**

- `DateTime.UtcNow`. The tests use a fake clock and would see wrong expiry times.
- One claim with all roles joined by commas. The framework expects one claim per role.

**Check it:** `make test M=19 EX=1` &nbsp;·&nbsp; Windows: `.\course test 19 1`

**Solution explained:** passed, or truly stuck? [Watch exercise 1 solved line by line](Solutions/README.md#exercise-1).

### Exercise 2 · `AddAppSecurity` and `MapSecureEndpoints`

![Animated explanation of exercise 2](media/ex2.gif)

<sub>Too fast? [Open the same clip as a video](media/ex2.mp4) that you can pause and step through.</sub>

Teach the application to accept those tokens, define an "admin only" rule, and create endpoints with three levels of protection: open to all, any logged-in user, admins only.

**New ideas you will use**

- `AddAuthentication(...).AddJwtBearer(options => ...)` configures how incoming tokens are checked: expected issuer, expected audience, the key.
- `ClockSkew = TimeSpan.Zero` removes the default five minutes of tolerance, so "expired" means expired.
- `MapInboundClaims = false` keeps the short claim names (`sub`, `role`). `NameClaimType` and `RoleClaimType` tell the framework which claims are "the name" and "the roles".
- On an endpoint, `.RequireAuthorization()` demands any valid token; `.RequireAuthorization("AdminOnly")` demands that policy.

**A plan in plain words**

1. Configure JWT bearer with the six `TokenValidationParameters` listed in the exercise comment.
2. `AddAuthorization(options => options.AddPolicy(AdminOnly, policy => policy.RequireRole("admin")))`.
3. Register `DocumentOwnerHandler` as a singleton `IAuthorizationHandler` (needed for exercise 3).
4. Map `/public` (no requirement), `/me` (any token; return id, name and roles from the `ClaimsPrincipal`), `/admin/stats` (policy).
5. Map `/documents/{id:int}`: 404 if unknown; otherwise ask `IAuthorizationService.AuthorizeAsync(user, document, new DocumentOwnerRequirement())` and return the document or `Results.Forbid()`.

<details>
<summary>Hint 1</summary>

An endpoint can take `ClaimsPrincipal user` as a parameter. `user.FindFirstValue("sub")` reads one claim, `user.FindAll("role")` all of a kind.

</details>

<details>
<summary>Hint 2</summary>

You never write code that returns 401. The framework does it when `RequireAuthorization` meets a request without a valid token.

</details>

**Common mistakes**

- Forgetting `RoleClaimType = "role"`. Tokens validate, but `RequireRole("admin")` never matches and admins get 403.
- Returning 404 for "exists but is not yours" is sometimes done on purpose to hide existence. Here the tests expect 403.

**Check it:** `make test M=19 EX=2` &nbsp;·&nbsp; Windows: `.\course test 19 2`

**Solution explained:** passed, or truly stuck? [Watch exercise 2 solved line by line](Solutions/README.md#exercise-2).

### Exercise 3 · `DocumentOwnerHandler`

![Animated explanation of exercise 3](media/ex3.gif)

<sub>Too fast? [Open the same clip as a video](media/ex3.mp4) that you can pause and step through.</sub>

A role cannot express "you may read *your own* documents". Write an authorization handler that looks at the document: access is allowed when the caller owns it, or is an admin.

**New ideas you will use**

- The handler receives the user (`context.User`), a requirement (a marker object) and the resource (the `Document`).
- To allow, call `context.Succeed(requirement)`. To not allow, do nothing. Other handlers may still say yes.

**A plan in plain words**

1. Compare the user's `sub` claim with `resource.OwnerId`, or check `context.User.IsInRole("admin")`.
2. If either holds, `context.Succeed(requirement)`.
3. Return `Task.CompletedTask`.

<details>
<summary>Hint 1</summary>

`context.User.FindFirstValue("sub") == resource.OwnerId`

</details>

**Common mistakes**

- Calling `context.Fail()` when the user is not the owner. `Fail` is a veto that overrides every other handler; "do nothing" is the correct neutral answer.

**Check it:** `make test M=19 EX=3` &nbsp;·&nbsp; Windows: `.\course test 19 3`

**Solution explained:** passed, or truly stuck? [Watch exercise 3 solved line by line](Solutions/README.md#exercise-3).

### Exercise 4 · `PasswordService`

![Animated explanation of exercise 4](media/ex4.gif)

<sub>Too fast? [Open the same clip as a video](media/ex4.mp4) that you can pause and step through.</sub>

Hash a password for storage, and later verify a login attempt against the stored value. The stored text has three parts: `iterations.salt.hash`.

**New ideas you will use**

- `RandomNumberGenerator.GetBytes(16)` gives a cryptographically random salt. Never use `Random` for security.
- `Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32)` computes the hash.
- Storing the iteration count inside the value lets you raise it later: old hashes still verify with their own count.
- `CryptographicOperations.FixedTimeEquals(a, b)` compares in constant time.

**A plan in plain words**

1. `Hash`: make a salt, compute the hash, return `$"{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}"`.
2. `Verify`: split on `.`. If there are not exactly three parts, or the count is not a positive number, or the Base64 is invalid, return `false`.
3. Recompute the hash with the **stored** count and salt, and compare with `FixedTimeEquals`.

<details>
<summary>Hint 1</summary>

`Convert.TryFromBase64String(text, buffer, out var written)` returns `false` instead of throwing on bad input.

</details>

**Common mistakes**

- Verifying with the service's current iteration count. After you raise the count, nobody can log in.
- `Convert.FromBase64String` (without `Try`): garbage in the database then becomes an exception and a 500 error, instead of a failed login.

**Check it:** `make test M=19 EX=4` &nbsp;·&nbsp; Windows: `.\course test 19 4`

**Solution explained:** passed, or truly stuck? [Watch exercise 4 solved line by line](Solutions/README.md#exercise-4).

### Exercise 5 · `Webhook.IsValidSignature`

![Animated explanation of exercise 5](media/ex5.gif)

<sub>Too fast? [Open the same clip as a video](media/ex5.mp4) that you can pause and step through.</sub>

Another system calls your API when something happens (a payment succeeded). Anyone on the internet could fake such a call. The real sender proves itself by signing the body with a secret you both know. Check that signature.

**New ideas you will use**

- Expected signature: `HMACSHA256.HashData(secretBytes, bodyBytes)`, 32 bytes.
- The header carries the signature as 64 hex characters, sometimes prefixed with `sha256=`, in upper or lower case.

**A plan in plain words**

1. Remove the `sha256=` prefix if present.
2. If the remaining text is not exactly 64 characters of valid hex, return `false`.
3. Compute the expected HMAC over the UTF-8 bytes of the body with the UTF-8 bytes of the secret.
4. Compare with `CryptographicOperations.FixedTimeEquals`.

<details>
<summary>Hint 1</summary>

`Convert.FromHexString(hex, destination, out _, out _)` returns a status instead of throwing; `OperationStatus.Done` means all of it was valid. It accepts both upper and lower case.

</details>

**Common mistakes**

- Comparing the hex **strings** with `==`. It is not constant-time, and it fails on upper-case signatures.
- Parsing the JSON body first and re-serialising it before hashing. The signature covers the exact bytes that were sent; any reformatting breaks it.

**Check it:** `make test M=19 EX=5` &nbsp;·&nbsp; Windows: `.\course test 19 5`

**Solution explained:** passed, or truly stuck? [Watch exercise 5 solved line by line](Solutions/README.md#exercise-5).

Still stuck after the hints? Read [what to do when you are stuck](../../docs/STUCK.md), then compare with
`Solutions/`. Reading a solution is not cheating; copying it without understanding is.

## Things a senior would point out

- **Secure by default:** set a `FallbackPolicy` that requires an authenticated user, and opt
  *out* with `.AllowAnonymous()`. A forgotten attribute then fails closed.
- **Don't build your own identity system.** Use ASP.NET Core Identity or an external IdP; the
  exercises here teach the mechanics, not a product.
- `MapInboundClaims = false` keeps claim names as issued (`sub`, `role`). The default rewrites them
  to long legacy URIs, the usual cause of "my role check never matches".
- Bearer tokens for APIs, **cookies** (HttpOnly, Secure, SameSite) for browser apps via a
  backend-for-frontend. Tokens in `localStorage` are readable by any XSS.
- Validate all input, parameterise all SQL (EF Core does; `FromSqlRaw` with string concatenation
  does not), encode all output, set CORS to named origins, add rate limiting (`AddRateLimiter`).
- Never log tokens, passwords or personal data. Structured logging (module 12) makes this easy to
  get wrong: `{@Request}` will happily serialise a password field.
- Keep tokens short-lived and prefer rotation over long expiry: a JWT cannot be revoked without
  extra infrastructure.
