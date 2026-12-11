from lib import *


class S19E1(Sol):
    title = "19 · Solution 1 · TokenService.CreateToken"
    goal = 'Traced with user (id "u1", name "Ada", roles [admin])'
    module, anchor = "19", "class TokenService("
    steps = [
        ("time.GetUtcNow()", "The clock is injected, so expiry can be tested without waiting.", "now = 12:00:00 UTC"),
        ("List<Claim> claims", "Claims are statements about the user. '..' spreads one role claim per role into the list.", "sub = u1\nname = Ada\nrole = admin"),
        ("issuer:", "Who issued the token, and who it is meant for.", "iss = my-api\naud = my-clients"),
        ("expires:", "Valid from now until now + lifetime. Short lifetimes limit the damage of a stolen token.", "nbf = 12:00\nexp = 12:15"),
        ("SigningCredentials", "Sign header + payload with the secret key (HMAC-SHA256).", "signature = HMAC(key, header.payload)"),
        ("WriteToken", "Serialise to three base64url parts joined by dots.", "eyJhbGci... . eyJzdWIi... . Xk9s..."),
    ]
    why = [
        "A JWT is **signed, not encrypted**: anyone can read the payload. Never put secrets in it. The signature only proves that it has not been altered.",
        "Because the token carries the claims, the API can check it without a database lookup. The price: it cannot easily be revoked before it expires, which is why lifetimes are short.",
        "In production the tokens usually come from an identity provider (Entra ID, Auth0, Keycloak). Creating one by hand shows what the API will later validate.",
    ]


class S19E2a(Sol):
    title = "19 · Solution 2 · AddAppSecurity"
    goal = "What the API checks on every incoming token"
    module, anchor = "19", "AddAppSecurity("
    steps = [
        ("AddAuthentication", "Authentication answers 'who are you?'. The default scheme: bearer tokens in the Authorization header.", "scheme = Bearer"),
        ("MapInboundClaims = false", "Keep claim names exactly as they are in the token (sub, name, role) instead of long legacy names.", "claims keep short names"),
        ("ValidIssuer", "Accept only tokens from OUR issuer...", "iss must be my-api"),
        ("ValidAudience", "...that were issued FOR this API...", "aud must be my-clients"),
        ("IssuerSigningKey", "...and whose signature matches our key. A token changed by one character fails here.", "signature must verify"),
        ("ClockSkew", "By default expired tokens are tolerated for 5 minutes. Zero makes expiry exact.", "expired = rejected at once"),
        ("RoleClaimType", "Tell the framework which claims mean 'name' and 'role', so IsInRole and Identity.Name work.", 'User.IsInRole("admin") reads "role"'),
        ("AddPolicy", "Authorization answers 'may you do this?'. A named policy: requires the role admin.", "AdminOnly = role admin"),
        ("DocumentOwnerHandler", "Register the handler for the per-document rule of exercise 3.", "handler registered"),
    ]
    why = [
        "Issuer, audience, signature and lifetime are all validated by default. The danger is switching one **off** to \"make it work\"; then anyone's token, or an expired one, is accepted.",
        "Named policies keep rules out of endpoints: the endpoint says *AdminOnly*; what that means is defined once.",
    ]


class S19E2b(Sol):
    title = "19 · Solution 2 and 3 · MapSecureEndpoints"
    goal = "Four endpoints, four levels of protection"
    module, anchor = "19", "MapSecureEndpoints("
    steps = [
        ('"/public"', "No requirement: anyone may call it.", "no token: 200"),
        ("}).RequireAuthorization();", "/me: any VALID token. The ClaimsPrincipal parameter is the authenticated user.", "no token: 401\nvalid token: 200 { id, name, roles }"),
        ("RequireAuthorization(AdminOnly)", "/admin/stats: the token must also satisfy the AdminOnly policy.", "user token: 403 Forbidden\nadmin token: 200"),
        ("documents.FirstOrDefault", "/documents/{id}: the rule depends on WHICH document. Load it first.", "document 2, owner u2"),
        ("Results.NotFound()", "Unknown id: 404.", ""),
        ("authorization.AuthorizeAsync", "Ask the authorization service: may THIS user access THIS document?", "user u1, owner u2"),
        ("Results.Forbid()", "The handler from exercise 3 decides. Not the owner and not an admin: 403.", "u1 on u2's document: 403\nu2 or an admin: 200"),
    ]
    why = [
        "401 means \"I do not know who you are\"; 403 means \"I know, and the answer is no\". Clients treat them differently (log in again versus give up).",
        "Role checks cannot express \"only your own documents\". That needs the resource in hand, hence the imperative `AuthorizeAsync` call inside the endpoint.",
        "Forgetting the ownership check is the most common serious API vulnerability (broken object-level authorization): logged-in users reading other users' data by changing an id.",
    ]


class S19E3(Sol):
    title = "19 · Solution 3 · DocumentOwnerHandler"
    goal = 'Traced with user "u1" and a document owned by "u2"'
    module, anchor = "19", "class DocumentOwnerHandler"
    steps = [
        ("AuthorizationHandler<DocumentOwnerRequirement, Document>", "A handler for one requirement and one kind of resource.", "resource = Document(2, owner u2)"),
        ('FindFirstValue("sub")', "Is the caller the owner?", '"u1" == "u2"?  no'),
        ('IsInRole("admin")', "Or an admin?", "admin?  no"),
        ("context.Succeed", "Succeed is called only when a rule is met. Here it is not called.", "(not called)"),
        ("Task.CompletedTask", "Not calling Succeed means 'not granted by me'. Nobody granted it, so the result is: denied.", "result.Succeeded = false"),
    ]
    why = [
        "Authorization is *deny by default*: access needs an explicit `Succeed`. A handler that forgets to act fails safe.",
        "The rule lives in one class and can be unit-tested with a fake user and a document, no web server needed.",
        "Handlers do not call `Fail()` for \"not me\": another handler for the same requirement may still grant access.",
    ]


class S19E4a(Sol):
    title = "19 · Solution 4 · PasswordService.Hash"
    goal = 'Traced with password = "correct horse"'
    module, anchor = "19", "string Hash(string password)"
    steps = [
        ("RandomNumberGenerator.GetBytes", "A fresh random SALT for every password, from the cryptographic generator.", "salt = 16 random bytes"),
        ("Rfc2898DeriveBytes.Pbkdf2", "PBKDF2 mixes password and salt 210 000 times. Deliberately slow.", "hash = 32 bytes   (~100 ms)"),
        ("return $", "Store everything needed to verify later, in one string: iterations, salt, hash.", "210000.q83v...==.Zk1x...="),
    ]
    why = [
        "The salt makes two users with the same password get different hashes, and makes precomputed tables useless.",
        "Slowness is the point: a login pays 100 ms once, an attacker with a stolen database pays it for **every guess**.",
        "Storing the iteration count with the hash lets you raise it later without breaking existing passwords.",
        "Never use a fast hash (SHA-256, MD5) alone for passwords, and never encrypt them: nobody should be able to get them back.",
    ]


class S19E4b(Sol):
    title = "19 · Solution 4 · PasswordService.Verify"
    goal = "Traced with the right password and the stored string from part 1"
    module, anchor = "19", "bool Verify(string password, string stored)"
    steps = [
        ("stored.Split('.')", "Take the stored string apart.", "parts = [210000, salt, hash]"),
        ("parts.Length != 3", "Anything malformed is simply 'not verified': false, never an exception.", "3 parts, iterations = 210000: ok"),
        ("parts[1], salt", "Decode the salt...", "salt: 16 bytes"),
        ("parts[2], expected", "...and the expected hash.", "expected: 32 bytes"),
        ("Rfc2898DeriveBytes.Pbkdf2", "Hash the ENTERED password with the STORED salt and iteration count.", "actual: 32 bytes"),
        ("FixedTimeEquals", "Compare in constant time: the comparison takes equally long wherever the first difference is.", "equal -> true"),
    ]
    why = [
        "A normal comparison stops at the first differing byte. Measuring response times then reveals how many leading bytes were right: a *timing attack*. `FixedTimeEquals` always looks at every byte.",
        "Using the stored iteration count (not the current setting) keeps old hashes verifiable after the setting is raised.",
        "In an ASP.NET Core application, prefer the built-in `PasswordHasher<T>`. This exercise shows what it does.",
    ]


class S19E5(Sol):
    title = "19 · Solution 5 · Webhook.IsValidSignature"
    goal = 'Traced with header  "sha256=5d41..."  and our shared secret'
    module, anchor = "19", "bool IsValidSignature("
    steps = [
        ("StartsWith(prefix", "Senders usually prefix the algorithm. Strip it if present.", "hex = 5d41...  (64 characters)"),
        ("new byte[HMACSHA256.HashSizeInBytes]", "A SHA-256 signature is always 32 bytes.", "provided = 32 bytes"),
        ("Convert.FromHexString", "Wrong length or not hex: reject. No exceptions for bad input.", "decoded: ok"),
        ("HMACSHA256.HashData", "Compute what the signature SHOULD be: HMAC of the exact body bytes with the shared secret.", "expected = HMAC(secret, body)"),
        ("FixedTimeEquals", "Compare in constant time.", "equal -> true\n(body changed by 1 byte -> false)"),
    ]
    why = [
        "A webhook endpoint is public: anyone can post to it. Only the real sender knows the secret, so only they can produce a signature that matches the body.",
        "Sign the **raw** body exactly as received. Parsing the JSON and serialising it again changes spacing and breaks the signature.",
        "Real providers also sign a timestamp, and you reject old ones, so that a captured request cannot be replayed later.",
    ]
