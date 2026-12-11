from lib import *


class M19E1(Deep):
    title = "19 · Exercise 1 · TokenService.CreateToken"
    goal = "Issue a signed token that says who the user is, and that nobody can alter."
    parts = ["The problem", "A token has three parts", "Why it cannot be forged", "What a token is not", "Remember"]

    def story(self):
        self.part()
        user = box("user", BLUE, w=1.8, size=17).move_to([-5.2, 0.3, 0])
        api = box("API", GREEN, w=2.0, size=17).move_to([0, 0.3, 0])
        db = box("user database", ORANGE, w=2.8, size=17).move_to([4.8, 0.3, 0])
        self.show(user, api, db, arrow(user, api), arrow(api, db))
        for _ in range(3):
            self.travel(token("request", YELLOW, 12), user, api, t=0.25)
            self.travel(token("who is this?", ORANGE, 11), api, db, t=0.25)
        self.say("An API must know who is calling, on every single request.")
        self.warn("Looking the user up each time is slow, and every server needs access to that database.")
        self.say("Better: give the user something to SHOW that proves who they are. Like a festival wristband.", color=GREEN)

        self.part()
        h = box("header", PURPLE, w=3.0, h=1.5, size=18, sub="which algorithm\nsigned this").move_to([-4.2, 0.4, 0])
        p = box("payload", BLUE, w=4.0, h=1.5, size=18, sub="who: user 1, Ada\nrole: admin · valid until 12:15").move_to([0, 0.4, 0])
        s = box("signature", YELLOW, w=3.0, h=1.5, size=18, sub="a seal over\nheader + payload").move_to([4.2, 0.4, 0])
        self.show(h)
        self.show(p)
        self.say("A token (JWT) is a short text with three parts. The middle part holds the 'claims':")
        self.say("statements such as who the user is, which roles they have, and when the token expires.")
        self.show(s)
        self.say("The third part is a signature: a seal computed from the first two AND a secret key.")
        jwt = mono("eyJhbGciOi…  .  eyJzdWIiOiJ1MSIs…  .  Xk9sT2Vr…", 17, DIM).move_to([0, -1.6, 0])
        self.show(jwt, t=0.3)
        self.say("On the wire it is the three parts, encoded and joined by dots.")

        self.part()
        key = box("secret key", RED, w=2.4, size=16, sub="only the server has it").move_to([0, 1.2, 0])
        good = box('role: "user"', BLUE, w=3.0, size=16, font=MONO).move_to([-3.8, -0.2, 0])
        sig = box("seal  7f3a…", YELLOW, w=2.6, size=16, font=MONO).move_to([3.8, -0.2, 0])
        self.show(key, good, sig)
        self.say("The server computes the seal from the content and its secret key, and hands out the token.")
        bad = box('role: "admin"', RED, w=3.0, size=16, font=MONO).move_to(good)
        self.play(Transform(good, bad), run_time=0.4)
        self.say("Someone edits the payload to make themselves an admin.", color=ORANGE)
        need = mono("content changed → seal must be  c91e…   but the token still says  7f3a…", 15, RED).move_to([0, -1.6, 0])
        self.show(need, t=0.3)
        self.warn("The seal no longer matches, and without the key they cannot compute the right one.")
        self.win("The API recomputes the seal on every request. A mismatch means: rejected. No database needed.")

        self.part()
        a = box("signed", GREEN, w=3.6, h=1.3, size=18, sub="cannot be changed").move_to([-3.4, 0.4, 0])
        b = box("NOT encrypted", RED, w=3.6, h=1.3, size=18, sub="anyone can read it").move_to([3.4, 0.4, 0])
        self.show(a, b)
        self.say("Signed does not mean secret. The payload is merely encoded; anyone holding the token can read it.")
        self.warn("Never put passwords or private data into a token.")
        self.say("And a token cannot easily be taken back once issued. So give it a short life: minutes, not months.", color=ORANGE)

        self.recap([
            "A token carries claims about the user, so the API needs no lookup.",
            "The signature proves the content was issued by you and not altered.",
            "Validate signature, issuer, audience and expiry on every request.",
            "Readable by anyone: no secrets inside.",
            "Short lifetimes limit the damage of a stolen token.",
        ])


class M19E2(Ex):
    title = "19 · Exercise 2 · AddAppSecurity and MapSecureEndpoints"
    goal = "Two questions, two status codes: who are you (401), and may you do this (403)?"

    def story(self):
        boxes, arrs = chain(["request", "authentication", "authorization", "endpoint"], [BORDER, BLUE, PURPLE, GREEN], w=2.7, buff=0.45, size=16, subs=["Bearer token", "who are you?", "are you allowed?", "/admin/stats"], h=1.0)
        VGroup(boxes, arrs).move_to([0, 1.0, 0])
        self.show(boxes, arrs)
        rows = [("no token, or a bad one", RED, 1, "401 Unauthorized"), ("valid token, role: user", ORANGE, 2, "403 Forbidden"), ("valid token, role: admin", GREEN, 3, "200 OK")]
        y = -0.45
        for text, col, stop, res in rows:
            t = token(text, col, 13).move_to(boxes[0].get_center() + DOWN * 1.0)
            self.play(FadeIn(t), run_time=0.2)
            self.play(t.animate.move_to(boxes[stop].get_center() + DOWN * 1.0), run_time=0.5)
            r = VGroup(label(text, 16, col), mono(res, 16, col)).arrange(RIGHT, buff=0.5).move_to([0, y - 0.6, 0])
            self.play(FadeOut(t), FadeIn(r), run_time=0.3)
            y -= 0.5
        self.say("401: we do not know you. 403: we know you, and the answer is no.")
        self.win("RequireAuthorization() needs any valid token. RequireAuthorization(AdminOnly) needs the policy.")


class M19E3(Ex):
    title = "19 · Exercise 3 · DocumentOwnerHandler"
    goal = "Permission that depends on the thing itself: you may open YOUR documents."

    def story(self):
        doc = box("Document 7", BLUE, w=3.4, h=1.0, size=18, sub="OwnerId = alice").move_to([0, 1.55, 0])
        self.show(doc)
        users = [("alice", "sub = alice", GREEN, "owner: allowed"), ("bob", "sub = bob", RED, "not owner, not admin: 403"), ("carol", "role = admin", GREEN, "admin: allowed")]
        y = 0.45
        for name, claim, col, res in users:
            u = box(name, BORDER, w=2.4, h=0.62, size=15).move_to([-4.6, y, 0])
            c = mono(claim, 14, DIM).next_to(u, RIGHT, buff=0.25)
            v = cell(res, col, 14, w=4.0, h=0.55).move_to([3.6, y, 0])
            self.play(FadeIn(u), FadeIn(c), run_time=0.25)
            self.play(FadeIn(arrow(c.get_right(), v.get_left(), col)), FadeIn(v), run_time=0.45)
            y -= 0.72
        self.say("A role alone cannot express this. The handler needs to see the document.")
        code = mono("if (sub == resource.OwnerId || user.IsInRole(\"admin\")) context.Succeed(requirement);", 14, YELLOW).move_to([0, -1.95, 0])
        self.show(code)
        self.win("Succeed means yes. Doing nothing means \"not allowed by me\", and the result is 403.")


class M19E4(Deep):
    title = "19 · Exercise 4 · PasswordService"
    goal = "Store something that lets you CHECK a password but not read it."
    parts = ["Never store the password", "Problem 1: same password, same hash", "Problem 2: guessing is too fast", "Checking a login", "Remember"]

    def story(self):
        self.part()
        tbl = VGroup(mono("ada    hunter2", 18, RED), mono("bob    letmein", 18, RED), mono("cy     hunter2", 18, RED)).arrange(DOWN, buff=0.18, aligned_edge=LEFT).move_to([-3.6, 0.2, 0])
        tl = label("users table, as plain text", 15, DIM).next_to(tbl, UP, buff=0.25)
        self.show(tbl, tl)
        self.warn("If passwords are stored as they are, one leaked database exposes every user, everywhere.")
        fn = box("one-way function", PURPLE, w=3.4, h=1.2, size=17, sub="easy forwards, impossible back").move_to([1.6, 0.2, 0])
        out = mono("9f86d0…", 18, GREEN).move_to([5.2, 0.2, 0])
        self.show(fn, arrow(tbl.get_right(), fn.get_left()), t=0.4)
        self.play(FadeIn(arrow(fn.get_right(), out.get_left())), FadeIn(out), run_time=0.4)
        self.say("Instead, store a HASH: the output of a one-way function. Same input, same output.")
        self.say("At login, hash what the user typed and compare. The password itself is never kept.", color=GREEN)

        self.part()
        rows = VGroup(mono("ada    hunter2  →  f52fbd…", 17, FG), mono("cy     hunter2  →  f52fbd…", 17, FG)).arrange(DOWN, buff=0.2, aligned_edge=LEFT).move_to([0, 1.0, 0])
        self.show(rows)
        self.warn("Equal passwords give equal hashes. Attackers use huge ready-made lists: hash → password.")
        salted = VGroup(mono("ada    hunter2 + q8Zx  →  1c7e09…", 17, GREEN), mono("cy     hunter2 + Lm3p  →  b44a71…", 17, GREEN)).arrange(DOWN, buff=0.2, aligned_edge=LEFT).move_to([0, -0.8, 0])
        self.show(salted)
        self.say("So mix in a SALT: random bytes, different for every user, stored next to the hash.")
        self.win("Now the same password gives different hashes, and ready-made lists are worthless.")

        self.part()
        ln = Lanes(["fast hash", "slow hash"], total=10, x0=-3.0, x1=6.2, top=0.9, gap=1.3, size=17)
        self.show(ln)
        fast = [ln.bar(0, 0.2 + i * 0.32, 0.42 + i * 0.32, "", RED) for i in range(30)]
        self.play(LaggedStart(*[FadeIn(b) for b in fast], lag_ratio=0.03), run_time=1.2)
        f1 = label("billions of guesses per second", 15, RED).move_to([ln.x(5), 0.25, 0])
        self.show(f1, t=0.3)
        self.warn("Ordinary hash functions are built to be fast. That helps the attacker guess.")
        self.grow(ln.bar(1, 0.2, 3.2, "1 guess", GREEN, 13), ln.bar(1, 3.3, 6.3, "1 guess", GREEN, 13), ln.bar(1, 6.4, 9.4, "1 guess", GREEN, 13), t=0.8)
        f2 = label("repeat the mixing 210 000 times: about 0.1 s per guess", 15, GREEN).move_to([ln.x(5), -1.05, 0])
        self.show(f2, t=0.3)
        self.say("A password hash is deliberately SLOW. One login barely notices a tenth of a second.")
        self.win("An attacker trying a billion guesses needs years instead of seconds.")

        self.part()
        stored = box("stored", BLUE, w=5.2, h=1.0, size=16, font=MONO, sub="rounds . salt . hash").move_to([-3.2, 1.0, 0])
        typed = box("typed password", YELLOW, w=3.0, size=16).move_to([-4.3, -1.0, 0])
        fn = box("same rounds,\nsame salt", PURPLE, w=2.8, h=1.2, size=15).move_to([0.2, -1.0, 0])
        cmp_ = box("equal?", GREEN, w=2.0, size=17).move_to([4.6, 0.0, 0])
        self.show(stored)
        self.say("Everything needed to check later is stored together: the round count, the salt, the hash.")
        self.show(typed, fn, arrow(typed, fn), arrow(stored.get_bottom() + RIGHT * 1.2, fn.get_top(), DIM), t=0.4)
        self.say("At login: hash the typed password with the STORED salt and round count.")
        self.show(cmp_, arrow(fn.get_right(), cmp_.get_bottom() + LEFT * 0.3), arrow(stored.get_right(), cmp_.get_top() + LEFT * 0.3), t=0.4)
        self.say("Then compare the two hashes, always looking at every byte, even after a difference is found.")
        self.win("A comparison that takes equally long either way leaks nothing through its timing.")

        self.recap([
            "Store a hash, never the password, and never something you can decrypt.",
            "A random salt per user defeats precomputed tables.",
            "A deliberately slow function makes guessing expensive.",
            "Keep the parameters with the hash so they can be raised later.",
            "Compare in constant time. Better still: use the framework's password hasher.",
        ])


class M19E5(Ex):
    title = "19 · Exercise 5 · Webhook.IsValidSignature"
    goal = "Prove an incoming call really comes from the partner who shares your secret."

    def story(self):
        snd = box("payment provider", PURPLE, w=3.2, h=1.0, size=16, sub="knows the secret").move_to([-4.3, 1.1, 0])
        me = box("your API", BLUE, w=3.0, h=1.0, size=16, sub="knows the secret").move_to([4.3, 1.1, 0])
        self.show(snd, me)
        msg = VGroup(token('body: {"paid": true}', ORANGE, 13), token("X-Signature: sha256=9f2c...", GREEN, 13)).arrange(DOWN, buff=0.08).move_to(snd)
        self.play(FadeIn(msg), run_time=0.2)
        self.play(msg.animate.move_to([0, 1.1, 0]), run_time=0.6)
        self.say("The sender signs the body: HMAC-SHA256(secret, body), sent as hex in a header.")
        self.play(msg.animate.move_to(me.get_center() + DOWN * 1.2), run_time=0.5)
        calc = mono("expected = HMACSHA256.HashData(secret, body)", 15, YELLOW).move_to([0, -1.0, 0])
        cmp_ = mono("FixedTimeEquals(expected, provided)", 15, GREEN).move_to([0, -1.5, 0])
        self.show(calc); self.show(cmp_)
        self.say("You compute the same thing and compare. A forger without the secret cannot match it.")
        self.win("Strip an optional \"sha256=\", decode the hex, and return false for anything malformed.")
