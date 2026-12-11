from lib import *


class M20E1(Ex):
    title = "20 · Exercise 1 · EnvConfig.Build"
    goal = "Same build everywhere. Settings come from the environment it runs in."

    def story(self):
        d = VGroup(label("defaults (appsettings)", 15, DIM), mono("ConnectionStrings:Tasks = local.db", 15, FG), mono("Logging:Level = Information", 15, FG)).arrange(DOWN, buff=0.15, aligned_edge=LEFT).move_to([-3.6, 1.1, 0])
        e = VGroup(label("environment variables", 15, DIM), mono("APP_ConnectionStrings__Tasks = prod-db", 15, ORANGE), mono("APP_LOGGING__LEVEL = Warning", 15, ORANGE), mono("PATH = /usr/bin", 15, DIM)).arrange(DOWN, buff=0.15, aligned_edge=LEFT).move_to([3.3, 1.0, 0])
        self.show(d, e)
        self.say("Environment variable names cannot contain ':', so '__' stands in for it.")
        steps = VGroup(mono("APP_ConnectionStrings__Tasks", 15, ORANGE), mono("ConnectionStrings__Tasks", 15, YELLOW), mono("ConnectionStrings:Tasks", 15, GREEN)).arrange(DOWN, buff=0.22, aligned_edge=RIGHT).move_to([-1.6, -0.55, 0])
        n1 = label("1. strip the prefix APP_", 15, DIM).next_to(steps[1], RIGHT, buff=0.5)
        n2 = label("2. replace __ with :", 15, DIM).next_to(steps[2], RIGHT, buff=0.5).align_to(n1, LEFT)
        self.show(steps[0])
        self.play(FadeIn(steps[1], shift=DOWN * 0.2), FadeIn(n1), run_time=0.4)
        self.play(FadeIn(steps[2], shift=DOWN * 0.2), FadeIn(n2), run_time=0.4)
        self.play(e[3].animate.set_opacity(0.25), run_time=0.3)
        self.say("No prefix (PATH)? Ignored. Keys are case-insensitive: LOGGING:LEVEL hits Logging:Level.")
        res = mono("ConnectionStrings:Tasks = prod-db      Logging:Level = Warning", 15, GREEN).move_to([0, -1.75, 0])
        self.show(res)
        self.win("Later sources win: add defaults first, then the environment on top.")


class M20E2(Ex):
    title = "20 · Exercise 2 · DependencyHealthCheck"
    goal = "Answer one question honestly: can I reach the thing I depend on?"

    def story(self):
        p = box("probe(ct)", BLUE, w=2.6, size=17, font=MONO, sub="e.g. SELECT 1").move_to([-4.6, 0.3, 0])
        self.show(p)
        rows = [("returns true", GREEN, "Healthy"), ("returns false", ORANGE, "Unhealthy: \"database is unavailable.\""), ("throws", RED, "Unhealthy + the exception attached"), ("cancelled", PURPLE, "let OperationCanceledException escape")]
        ys = [1.5, 0.7, -0.1, -0.9]
        for (a, col, b), y in zip(rows, ys):
            l = cell(a, col, 15, w=2.2).move_to([-1.2, y, 0])
            r = label(b, 16, col).next_to(l, RIGHT, buff=0.4)
            self.play(FadeIn(arrow(p.get_right(), l.get_left(), col)), FadeIn(l), FadeIn(r), run_time=0.45)
            self.wait(0.5)
        self.say("A health check must never crash the health endpoint. A throwing probe is just 'unhealthy'.")
        self.win("Cancellation is different: it is the host's decision, not a verdict on the dependency.")


class M20E3(Deep):
    title = "20 · Exercise 3 · StartupGate"
    goal = "Tell the load balancer when to send traffic here, and when to stop."
    parts = ["Running is not ready", "Two different questions", "A deployment without dropped requests", "Remember"]

    def story(self):
        self.part()
        lb = box("load balancer", PURPLE, w=2.8, size=17).move_to([-4.6, 0.3, 0])
        old = box("instance A", GREEN, w=2.6, size=17, sub="serving").move_to([3.6, 1.1, 0])
        new = box("instance B", ORANGE, w=2.6, size=17, sub="just started: warming up").move_to([3.6, -0.9, 0])
        self.show(lb, old, new, arrow(lb.get_right(), old.get_left()), arrow(lb.get_right(), new.get_left()))
        self.say("A new copy of the app has started. The process runs, but it is still loading and connecting.")
        self.travel(token("request", YELLOW, 12), lb, new, t=0.5)
        err = label("503: not ready yet", 15, RED).next_to(new, DOWN, buff=0.15)
        self.show(err, t=0.3)
        self.warn("If traffic arrives now, real users get errors from a perfectly healthy deployment.")
        self.say("The same happens at the other end of its life, while it is shutting down.", color=ORANGE)

        self.part()
        live = box("Are you ALIVE?", BLUE, w=4.4, h=1.5, size=19, sub="no  →  restart me").move_to([-3.5, 0.4, 0])
        ready = box("Are you READY?", GREEN, w=4.4, h=1.5, size=19, sub="no  →  send traffic elsewhere").move_to([3.5, 0.4, 0])
        self.show(live)
        self.say("The platform keeps asking each instance two separate questions. Liveness: is the process stuck?")
        self.show(ready)
        self.say("Readiness: can you serve requests right now? 'No' is a normal, temporary answer.")
        self.warn("Mixing them up is costly: a busy or warming instance gets restarted, again and again.")

        self.part()
        ln = Lanes(["instance", "ready?", "traffic"], total=12, x0=-3.4, x1=6.2, top=1.2, gap=0.95, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.3, 2.8, "starting", ORANGE, 13), ln.bar(1, 0.3, 2.8, "no", RED, 13), t=0.5)
        self.say("Starting up: readiness answers 'no'. The load balancer sends nothing.")
        self.grow(ln.bar(0, 2.8, 8.2, "running", GREEN, 13), ln.bar(1, 2.8, 8.2, "yes", GREEN, 13), ln.bar(2, 3.2, 8.6, "requests flow", BLUE, 13), t=0.6)
        self.say("The app declares itself ready. From now on it receives traffic.")
        m = ln.mark(8.2, "stop signal", RED, 14)
        self.show(m, t=0.3)
        self.grow(ln.bar(0, 8.2, 11.0, "finishing work", YELLOW, 13), ln.bar(1, 8.2, 11.0, "no", RED, 13), t=0.5)
        self.say("A stop signal arrives. Readiness flips to 'no' IMMEDIATELY, before anything is torn down.")
        self.win("New requests go elsewhere while the ones in progress finish. Nobody sees an error.")

        self.recap([
            "'The process is up' and 'it can serve requests' are different facts.",
            "Liveness failing means restart. Readiness failing means no traffic for now.",
            "Not ready while starting, and again as soon as shutdown begins.",
            "Readiness may check dependencies. Liveness should not.",
            "This handshake is what makes zero-downtime deployments possible.",
        ])


class M20E4(Ex):
    title = "20 · Exercise 4 · AddOperations"
    goal = "Register the checks and label them, so each endpoint can pick its own set."

    def story(self):
        code = CodeBlock("""
services.AddSingleton<StartupGate>();
services.AddHealthChecks()
    .AddCheck<StartupGate>("startup", tags: ["ready"])
    .AddCheck("database", new DependencyHealthCheck(...), tags: ["ready"]);""", size=14).move_to([0, 1.1, 0])
        self.show(code)
        c1 = box("startup", GREEN, w=2.6, h=1.0, size=17, sub="tag: ready").move_to([-2.2, -0.9, 0])
        c2 = box("database", GREEN, w=2.6, h=1.0, size=17, sub="tag: ready").move_to([2.2, -0.9, 0])
        self.focus(code, 2); self.show(c1)
        self.say("AddCheck<StartupGate> resolves the check from DI: the SAME singleton your startup code marks ready.")
        self.focus(code, 3); self.show(c2)
        self.say("The database check is an instance you build yourself around the probe.")
        self.focus(code, 0, color=ORANGE)
        self.win("Tags are just labels. Exercise 5 uses them to choose which checks an endpoint runs.")


class M20E5(Ex):
    title = "20 · Exercise 5 · MapOperations"
    goal = "Three small endpoints that the platform and your colleagues rely on."

    def story(self):
        rows = [("/health/live", BLUE, "runs NO checks", "\"Is the process alive?\"  No: restart it."),
                ("/health/ready", GREEN, "runs checks tagged ready", "\"Send traffic here?\"  No: route elsewhere."),
                ("/version", ORANGE, "version, commit, environment", "\"What exactly is running?\"")]
        ys = [1.3, 0.1, -1.1]
        for (path, col, what, why), y in zip(rows, ys):
            b = box(path, col, w=3.2, h=0.9, size=17, font=MONO).move_to([-4.3, y, 0])
            w = label(what, 17, FG).move_to([-0.2, y + 0.18, 0]); w.align_to([-2.3, 0, 0], LEFT)
            q = label(why, 15, DIM).move_to([-0.2, y - 0.2, 0]); q.align_to([-2.3, 0, 0], LEFT)
            self.play(FadeIn(b), FadeIn(w), FadeIn(q), run_time=0.5)
            self.wait(0.9)
        self.warn("If liveness checked the database, a database outage would restart every healthy app.", wait=1.6)
        self.win("Predicate = _ => false for live.  Predicate = c => c.Tags.Contains(\"ready\") for ready.")
