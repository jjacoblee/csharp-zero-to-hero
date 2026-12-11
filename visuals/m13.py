from lib import *


class M13E1(Ex):
    title = "13 · Exercise 1 · WeatherClient"
    goal = "Call another service and turn each kind of answer into the right C# result."

    def story(self):
        me = box("WeatherClient", BLUE, w=3.0, size=18).move_to([-4.2, 1.0, 0])
        api = box("weather API", PURPLE, w=3.0, size=18).move_to([4.2, 1.0, 0])
        self.show(me, api)
        url = mono('GET forecast/New%20York', 16, YELLOW).move_to([0, 1.75, 0])
        self.show(url)
        self.say("Escape the city: a space or slash in a name must not break the URL.")
        rows = [("200", GREEN, "Forecast from the JSON body"), ("404", YELLOW, "null: unknown city is a normal answer"), ("500", RED, "HttpRequestException: something is broken")]
        ys = [0.0, -0.75, -1.5]
        for (code, col, text), y in zip(rows, ys):
            self.travel(token("GET", BLUE, 13), me, api, t=0.3)
            self.travel(token(code, col, 14), api, me, t=0.3)
            r = VGroup(cell(code, col, 16, w=1.0), label(text, 17, col)).arrange(RIGHT, buff=0.3).move_to([0, y, 0])
            self.play(FadeIn(r), run_time=0.3)
        self.win("Check 404 first, then EnsureSuccessStatusCode(), then ReadFromJsonAsync<Forecast>(ct).")


class M13E2(Ex):
    title = "13 · Exercise 2 · ApiKeyHandler"
    goal = "Add a header to every outgoing request in one place."

    def story(self):
        boxes, arrs = chain(["WeatherClient", "ApiKeyHandler", "retry handler", "network"], BORDER, w=2.7, buff=0.45, size=16)
        g = VGroup(boxes, arrs).move_to([0, 0.9, 0])
        self.show(g)
        self.say("An HttpClient has its own pipeline. Each DelegatingHandler is outgoing middleware.")
        self.recolor(boxes[1], YELLOW)
        req = token("GET /forecast/Oslo", BLUE, 13).move_to(boxes[0].get_center() + DOWN * 0.9)
        self.play(FadeIn(req), run_time=0.3)
        self.play(req.animate.move_to(boxes[1].get_center() + DOWN * 0.9), run_time=0.5)
        req2 = token("GET /forecast/Oslo  + X-Api-Key", GREEN, 13).move_to(req)
        self.play(Transform(req, req2), run_time=0.4)
        self.say("Remove any existing X-Api-Key, add the configured one, then call base.SendAsync.")
        self.play(req.animate.move_to(boxes[3].get_center() + DOWN * 0.9), run_time=0.8)
        self.win("The client code never mentions the key. Every request gets it automatically.")


class M13E3(Deep):
    title = "13 · Exercise 3 · AddWeatherClient"
    goal = "Register the client, its handler and a retry rule, so a hiccup does not become an error."
    parts = ["Networks hiccup", "A chain of handlers", "Retry in action", "When not to retry", "Remember"]

    def story(self):
        self.part()
        app = box("your app", BLUE, w=2.2, size=18).move_to([-4.8, 0.3, 0])
        api = box("weather service", ORANGE, w=3.0, size=18).move_to([4.4, 0.3, 0])
        self.show(app, api, arrow(app, api))
        outcomes = [("200 OK", GREEN), ("200 OK", GREEN), ("503 busy", RED), ("200 OK", GREEN)]
        for text, c in outcomes:
            self.travel(token("GET", YELLOW, 12), app, api, t=0.25)
            self.travel(token(text, c, 12), api, app, t=0.25)
        self.say("Calls over a network fail now and then for reasons that pass by themselves.")
        self.say("A restart, a dropped connection, a moment of overload: 'transient' faults.", color=ORANGE)
        self.warn("If one such hiccup becomes an error page for your user, the app feels unreliable.")

        self.part()
        boxes, arrows = chain(["WeatherClient", "API key", "retry", "network"], color=[BLUE, PURPLE, YELLOW, ORANGE], w=2.5, buff=0.6, size=16,
                              subs=["your typed client", "adds a header", "tries again", "the real call"])
        VGroup(boxes, arrows).move_to([0, 0.3, 0])
        self.show(boxes[0])
        for i in range(1, 4):
            self.play(FadeIn(arrows[i - 1]), FadeIn(boxes[i]), run_time=0.35)
        self.say("An outgoing request passes through a chain of handlers, like middleware in reverse.")
        self.travel(token("request", YELLOW, 12), *boxes, t=0.4)
        self.say("Each handler does one job for every request. They run in the order they were added.")
        self.say("All of this is set up once, at registration. The client class stays three lines long.", color=GREEN)

        self.part()
        ln = Lanes(["caller", "retry handler", "weather service"], total=10, x0=-2.6, x1=6.2, top=1.1, gap=0.95, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.3, 8.4, "awaits ONE call", BLUE, 14), t=0.5)
        tries = [(0.6, 2.0, "503", RED), (3.0, 4.4, "503", RED), (5.4, 6.8, "200", GREEN)]
        for i, (a, b, t, c) in enumerate(tries):
            self.grow(ln.bar(1, a, b, f"attempt {i + 1}", YELLOW, 13), ln.bar(2, a + 0.2, b - 0.2, t, c, 13), t=0.4)
            if i < 2:
                self.grow(ln.bar(1, b, b + 1.0, "wait", BORDER, 12), t=0.25)
            if i == 0:
                self.say("Attempt 1 fails with 503. The retry handler waits a moment and sends it again.")
        self.say("Attempt 3 succeeds. The retry handler passes that answer up.")
        self.win("The caller made one call and got one good answer. It never saw the two failures.")

        self.part()
        good = VGroup(label("worth another try", 17, GREEN), bullets(["500, 502, 503, 504", "408 timeout, 429 slow down", "connection dropped"], 16)).arrange(DOWN, buff=0.25, aligned_edge=LEFT).move_to([-3.6, 0.1, 0])
        bad = VGroup(label("will fail again, every time", 17, RED), bullets(["400 bad request", "401 / 403 not allowed", "404 not found"], 16)).arrange(DOWN, buff=0.25, aligned_edge=LEFT).move_to([3.4, 0.1, 0])
        self.show(good)
        self.say("Retry only what can plausibly work the next time.")
        self.show(bad)
        self.say("A wrong request stays wrong. Retrying it only adds load and delay.", color=ORANGE)
        self.warn("And never blindly retry an action that must not happen twice, like a payment.")

        self.recap([
            "Expect transient faults on every network call.",
            "Handlers form a chain around the real call. Order = order of registration.",
            "A retry handler hides short hiccups from the caller completely.",
            "Limit the number of attempts, and wait between them (a little longer each time).",
            "Retry only transient failures, and only operations that are safe to repeat.",
        ])


class M13E4(Deep):
    title = "13 · Exercise 4 · CircuitBreaker"
    goal = "Stop calling a service that is down, then test it carefully before trusting it again."
    parts = ["When retrying hurts", "Three states", "A day in its life", "Remember"]

    def story(self):
        self.part()
        callers = VGroup(*[box(f"request {i + 1}", BLUE, w=1.9, h=0.5, size=13) for i in range(5)]).arrange(DOWN, buff=0.12).move_to([-5.0, -0.2, 0])
        svc = box("payment service", RED, w=3.0, size=18, sub="down: answers after 30 s").move_to([3.8, -0.2, 0])
        self.show(callers, svc)
        self.play(LaggedStart(*[FadeIn(arrow(c.get_right(), svc.get_left(), RED)) for c in callers], lag_ratio=0.2), run_time=1.2)
        self.say("A service is down. Every call to it hangs for 30 seconds before failing.")
        self.warn("Your requests pile up waiting. Soon YOUR app runs out of threads and connections too.")
        self.say("And the struggling service is hammered with traffic exactly when it needs a rest.", color=ORANGE)
        self.say("One broken service takes its callers down with it: a cascading failure.", color=RED)

        self.part()
        c = box("CLOSED", GREEN, w=2.6, size=19, sub="calls pass through").move_to([-4.4, 0.7, 0])
        o = box("OPEN", RED, w=2.6, size=19, sub="calls refused at once").move_to([4.4, 0.7, 0])
        h = box("HALF-OPEN", YELLOW, w=2.6, size=19, sub="one trial call allowed").move_to([0, -1.5, 0])
        self.show(c)
        self.say("A circuit breaker sits in front of the service and counts failures. Normally it is CLOSED.")
        a1 = arrow(c.get_right(), o.get_left(), RED, text="too many failures in a row")
        self.show(o, a1)
        self.say("Too many failures: it OPENS. Calls now fail instantly, without contacting the service.")
        a2 = arrow(o.get_bottom() + RIGHT * 0.6, h.get_right() + DOWN * 0.15, YELLOW)
        a2l = label("after a pause", 15, YELLOW).move_to([4.7, -1.0, 0])
        self.show(h, a2, a2l)
        self.say("After a pause it lets ONE call through, as a test: HALF-OPEN.")
        a3 = arrow(h.get_left(), c.get_bottom(), GREEN)
        a3l = label("trial works", 15, GREEN).move_to([-4.3, -1.0, 0])
        a4 = arrow(h.get_top() + RIGHT * 0.6, o.get_left() + DOWN * 0.3, RED)
        a4l = label("trial fails", 15, RED).move_to([0.9, 0.0, 0])
        self.show(a3, a3l)
        self.show(a4, a4l)
        self.say("The trial succeeds: back to CLOSED. It fails: OPEN again, and another pause.")

        self.part()
        ln = Lanes(["state", "calls"], total=12, x0=-4.6, x1=6.2, top=0.9, gap=1.3, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.2, 3.4, "closed", GREEN, 14), t=0.4)
        calls = [(0.4, "✓", GREEN), (1.2, "✓", GREEN), (2.0, "✗", RED), (2.8, "✗", RED)]
        for t0, s, col in calls:
            self.grow(ln.bar(1, t0, t0 + 0.6, s, col, 14), t=0.18)
        self.say("Two failures in a row reach the threshold (here: 2).")
        self.grow(ln.bar(0, 3.4, 7.6, "open: 30 seconds", RED, 14), t=0.4)
        for t0 in (3.9, 4.9, 5.9, 6.9):
            self.grow(ln.bar(1, t0, t0 + 0.3, "", BORDER), t=0.12)
        fast = label("refused in microseconds", 14, DIM).move_to([ln.x(5.5), -1.05, 0])
        self.show(fast, t=0.3)
        self.say("While open, callers get an immediate 'circuit open' error and can show a fallback.")
        self.grow(ln.bar(0, 7.6, 8.8, "half", YELLOW, 14), ln.bar(1, 7.8, 8.6, "trial ✓", GREEN, 13), t=0.4)
        self.grow(ln.bar(0, 8.8, 11.8, "closed", GREEN, 14), t=0.4)
        for t0 in (9.2, 10.0, 10.8):
            self.grow(ln.bar(1, t0, t0 + 0.6, "✓", GREEN, 14), t=0.15)
        self.win("The service recovered during the pause. One careful trial, then business as usual.")

        self.recap([
            "A slow, failing dependency can drag down everything that calls it.",
            "Failing FAST is kinder than waiting: to your users and to the broken service.",
            "Closed: count failures.  Open: refuse.  Half-open: allow one trial.",
            "A success resets the count. A failed trial reopens the circuit.",
            "Retry handles brief hiccups. A circuit breaker handles real outages. Use both.",
        ])
