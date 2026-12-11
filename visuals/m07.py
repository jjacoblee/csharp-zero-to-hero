from lib import *


def container(x=0, y=0, w=3.4, h=2.6, text="container"):
    r = RoundedRectangle(corner_radius=0.2, width=w, height=h, stroke_color=YELLOW, stroke_width=2.5, fill_color=YELLOW, fill_opacity=0.06).move_to([x, y, 0])
    t = label(text, 16, YELLOW).move_to(r.get_top() + DOWN * 0.25)
    return VGroup(r, t)


class M07E1(Ex):
    title = "07 · Exercise 1 · Every INotifier"
    goal = "Register several implementations. Ask for IEnumerable<T> and you get them all."

    def story(self):
        c = container(-3.6, 0, 4.2, 2.8, "registered as INotifier")
        e = box("EmailNotifier", GREEN, w=3.0, size=18).move_to([-3.6, 0.4, 0])
        s = box("SmsNotifier", GREEN, w=3.0, size=18).move_to([-3.6, -0.6, 0])
        self.show(c, e, s)
        self.say("Registering the same interface twice does not replace. It adds.")
        svc = box("NotificationService", BLUE, w=4.4, size=18, sub="(IEnumerable<INotifier> notifiers)").move_to([3.1, 0, 0])
        self.show(svc)
        self.play(GrowArrow(arrow(e.get_right(), svc.get_left(), color=GREEN)), GrowArrow(arrow(s.get_right(), svc.get_left(), color=GREEN)), run_time=0.6)
        self.say("The container builds every registered INotifier and hands over the whole set.")
        msg = token("Broadcast(\"hi\")")
        self.travel(msg, svc, e, t=0.5); self.travel(token("Broadcast(\"hi\")"), svc, s, t=0.5)
        self.win("Loop over them and call Send on each, in registration order.")


class M07E2(Ex):
    title = "07 · Exercise 2 · Keyed services"
    goal = "Two implementations of one interface, told apart by a name."

    def story(self):
        c = container(-3.6, 0, 4.4, 2.8, "IBlobStore, by key")
        l = box('"local"', BLUE, w=1.5, size=18, font=MONO).move_to([-4.9, 0.4, 0]); lv = box("LocalBlobStore", BORDER, w=2.4, size=16).move_to([-2.9, 0.4, 0])
        k = box('"cloud"', GREEN, w=1.5, size=18, font=MONO).move_to([-4.9, -0.6, 0]); kv = box("CloudBlobStore", GREEN, w=2.4, size=16).move_to([-2.9, -0.6, 0])
        self.show(c, l, lv, k, kv)
        self.say("AddKeyedSingleton<IBlobStore, CloudBlobStore>(\"cloud\") files it under that key.")
        svc = box("BackupService", BLUE, w=4.6, size=18, sub='([FromKeyedServices("cloud")] IBlobStore target)').move_to([3.2, 0, 0])
        self.show(svc)
        self.say("The attribute on the constructor parameter says which key to use.")
        self.play(GrowArrow(arrow(kv.get_right(), svc.get_left(), color=GREEN)), run_time=0.5)
        self.flash(kv, GREEN)
        self.win("BackupService receives the cloud store. The local one stays available to others.")


class M07E3(Deep):
    title = "07 · Exercise 3 · A caching decorator"
    goal = "Wrap a service in another that has the same interface and adds behaviour."
    parts = ["The problem", "The idea: wrap it", "Watch two calls", "Wiring it up", "Remember"]

    def story(self):
        self.part()
        caller = box("checkout", BLUE, w=2.2, size=18).move_to([-4.6, 0.3, 0])
        slow = box("SlowPriceService", ORANGE, w=3.6, size=18, sub="asks a remote system: 2 s").move_to([2.8, 0.3, 0])
        a = arrow(caller, slow)
        self.show(caller, slow, a)
        for i in range(3):
            self.travel(token('price of "ABC"?', YELLOW, 12), caller, slow, t=0.4)
        cnt = mono("3 identical questions  =  6 seconds", 18, RED).move_to([0, -1.5, 0])
        self.show(cnt, t=0.3)
        self.warn("The same question is asked again and again, and each time it costs 2 seconds.")
        self.say("We could add a cache INSIDE the price service. But then one class does two jobs.", color=ORANGE)

        self.part()
        face = box("IPriceService", PURPLE, w=3.0, size=18, sub="the contract").move_to([0, 1.2, 0])
        real = box("SlowPriceService", ORANGE, w=3.2, size=17).move_to([3.6, -0.9, 0])
        deco = box("CachedPriceService", GREEN, w=3.4, size=17).move_to([-3.6, -0.9, 0])
        self.show(face, real)
        self.play(FadeIn(arrow(real.get_top(), face.get_bottom() + RIGHT * 0.6, DIM, text="implements")), run_time=0.3)
        self.say("The real service fulfils a contract: 'give me a product code, I give you a price'.")
        self.show(deco)
        self.play(FadeIn(arrow(deco.get_top(), face.get_bottom() + LEFT * 0.6, DIM, text="implements")), run_time=0.3)
        self.say("A decorator fulfils the SAME contract. From outside, it looks like any price service.")
        inner = arrow(deco.get_right(), real.get_left(), YELLOW, text="holds one inside")
        self.show(inner, t=0.3)
        self.say("And it holds another price service inside, to which it passes the real work.", color=YELLOW)

        self.part()
        caller = box("checkout", BLUE, w=2.0, size=17).move_to([-5.4, 0.6, 0])
        deco = box("cache wrapper", GREEN, w=2.8, h=1.3, size=17).move_to([-1.2, 0.6, 0])
        real = box("slow service", ORANGE, w=2.6, size=17).move_to([4.2, 0.6, 0])
        mem = mono("remembered: (nothing)", 16, YELLOW).move_to([-1.2, -0.9, 0])
        calls = mono("slow calls: 0", 16, ORANGE).move_to([4.2, -0.9, 0])
        self.show(caller, deco, real, mem, calls, arrow(caller, deco), arrow(deco, real))
        self.travel(token("ABC?", YELLOW, 12), caller, deco, t=0.4)
        self.say("Call 1. The wrapper looks in its memory: nothing there.")
        self.travel(token("ABC?", YELLOW, 12), deco, real, t=0.4)
        self.play(Transform(calls, mono("slow calls: 1", 16, ORANGE).move_to(calls)), run_time=0.2)
        self.travel(token("4.50", GREEN, 12), real, deco, t=0.4)
        self.play(Transform(mem, mono("remembered: ABC = 4.50", 16, YELLOW).move_to(mem)), run_time=0.2)
        self.travel(token("4.50", GREEN, 12), deco, caller, t=0.4)
        self.say("So it asks the real service, remembers the answer, and passes it back.")
        self.travel(token("ABC?", YELLOW, 12), caller, deco, t=0.4)
        self.flash(mem)
        self.travel(token("4.50", GREEN, 12), deco, caller, t=0.4)
        self.win("Call 2. Found in memory: answered at once. The slow service is not even contacted.")

        self.part()
        ask = box("anyone who asks for\nIPriceService", BLUE, w=3.6, h=1.2, size=16).move_to([-4.6, 0.2, 0])
        deco = box("cache wrapper", GREEN, w=2.8, size=17).move_to([0.2, 0.2, 0])
        real = box("slow service", ORANGE, w=2.6, size=17).move_to([4.6, 0.2, 0])
        self.show(ask, deco, real)
        self.play(FadeIn(arrow(ask, deco, GREEN, text="receives")), FadeIn(arrow(deco, real, DIM, text="wraps")), run_time=0.4)
        self.say("The container is told: for IPriceService, hand out the wrapper, with the real one inside.")
        loop = label("If the wrapper asked the container for 'IPriceService', it would be given ITSELF.", 16, RED).move_to([0, -1.5, 0])
        self.show(loop, t=0.3)
        self.say("So the real service is registered under its own class name, and the wrapper asks for that.", color=YELLOW)

        self.recap([
            "A decorator has the same interface as the thing it wraps.",
            "It adds one behaviour (here: remembering) and delegates the rest.",
            "Neither the caller nor the wrapped service changes, or even knows.",
            "Logging, retries, timing and permission checks fit the same shape.",
            "Register the inner service by its class, or the wrapper will wrap itself.",
        ])


class M07E4(Ex):
    title = "07 · Exercise 4 · Open generics"
    goal = "One registration that covers IRepository<T> for every T."

    def story(self):
        reg = mono("AddSingleton(typeof(IRepository<>), typeof(InMemoryRepository<>))", 17, YELLOW).move_to([0, 1.4, 0])
        self.show(reg)
        self.say("The empty <> means \"for whatever type is asked for\".")
        asks = ["IRepository<Customer>", "IRepository<Order>", "IRepository<Invoice>"]
        gets = ["InMemoryRepository<Customer>", "InMemoryRepository<Order>", "InMemoryRepository<Invoice>"]
        for i, (a, g) in enumerate(zip(asks, gets)):
            y = 0.4 - i * 0.85
            l = box(a, BLUE, w=4.3, size=16, font=MONO).move_to([-3.7, y, 0])
            r = box(g, GREEN, w=5.2, size=16, font=MONO).move_to([3.2, y, 0])
            self.show(l, t=0.3)
            self.play(GrowArrow(arrow(l, r)), FadeIn(r), run_time=0.45)
        self.say("The container fills in the T for you, the first time each one is requested.")
        self.win("Singleton here means one repository PER T, not one for all of them.")


class M07E5(Deep):
    title = "07 · Exercise 5 · Fix a captive dependency"
    goal = "A long-lived object must not hold on to a short-lived one."
    parts = ["Three lifetimes", "The trap", "The way out", "Remember"]

    def story(self):
        self.part()
        ln = Lanes(["singleton", "scoped", "transient"], total=10, x0=-3.4, x1=6.2, top=1.1, gap=0.95, size=17)
        self.show(ln)
        marks = VGroup(*[ln.mark(t, "", BORDER) for t in (0.3, 3.4, 6.5, 9.6)])
        ml = VGroup(*[label(f"request {i + 1}", 14, DIM).move_to([ln.x(1.85 + i * 3.1), 1.75, 0]) for i in range(3)])
        self.show(marks, ml, t=0.3)
        s = ln.bar(0, 0.3, 9.6, "one object for the whole application", PURPLE, 14)
        self.grow(s, t=0.6)
        self.say("Singleton: created once, lives until the application stops.")
        sc = [ln.bar(1, 0.4 + i * 3.1, 3.3 + i * 3.1, "one per request", BLUE, 14) for i in range(3)]
        self.grow(*sc, t=0.6)
        self.say("Scoped: one per piece of work (a web request). Thrown away, and cleaned up, at its end.")
        tr = [ln.bar(2, 0.5 + i * 1.02, 1.3 + i * 1.02, "", GREEN) for i in range(9)]
        self.grow(*tr, t=0.6)
        self.say("Transient: a new object every single time someone asks for one.")

        self.part()
        ln = Lanes(["scheduler (singleton)", "unit of work (scoped)"], total=10, x0=-2.2, x1=6.2, top=0.9, gap=1.2, size=16)
        self.show(ln)
        s = ln.bar(0, 0.3, 9.7, "lives forever", PURPLE, 14)
        self.grow(s, t=0.5)
        u = ln.bar(1, 0.5, 3.0, "intended life", BLUE, 14)
        self.grow(u, t=0.5)
        hold = arrow(np.array([ln.x(1.7), 0.6, 0]), np.array([ln.x(1.7), -0.02, 0]), RED, text="keeps a reference", size=14)
        self.show(hold, t=0.3)
        self.say("The scheduler receives a unit of work in its constructor, and keeps it.")
        ghost = ln.bar(1, 3.0, 9.7, "...but can never be released", RED, 14)
        self.grow(ghost, t=0.8)
        self.warn("The short-lived object is now held captive: it lives as long as the singleton.")
        self.say("Stale data, a database connection that never closes, two runs sharing one transaction.", color=ORANGE)
        self.say("With scope validation switched on, the container refuses this at startup. Good.", color=YELLOW)

        self.part()
        ln = Lanes(["scheduler (singleton)", "scope", "unit of work (scoped)"], total=10, x0=-2.2, x1=6.2, top=1.2, gap=0.95, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.3, 9.7, "keeps only a scope FACTORY", PURPLE, 14), t=0.5)
        self.say("The singleton keeps something that is safe to keep: a factory that can open scopes.")
        for i, t0 in enumerate((0.8, 4.0, 7.2)):
            sc = ln.bar(1, t0, t0 + 2.2, f"scope {i + 1}", YELLOW, 13)
            uw = ln.bar(2, t0 + 0.2, t0 + 2.0, "fresh", BLUE, 13)
            self.grow(sc, t=0.3)
            self.grow(uw, t=0.3)
            if i == 0:
                self.say("Each run opens a scope, asks THE SCOPE for a unit of work, and uses it.")
        self.say("When the run ends, the scope is disposed, and everything it created goes with it.")
        self.win("Every run gets its own fresh unit of work. Nothing short-lived is held captive.")

        self.recap([
            "A lifetime says how long the container keeps one object alive.",
            "Rule: an object may only depend on things that live at least as long as itself.",
            "Singleton holding scoped = captive dependency. The container can detect it.",
            "Fix: keep a scope factory, and open a short scope for each piece of work.",
            "Web requests get a scope automatically. Background work must open its own.",
        ])


class M07E6(Ex):
    title = "07 · Exercise 6 · ReplaceWithFake<T>"
    goal = "The service collection is just a list. Tests can edit it before the app is built."

    def story(self):
        t = label("IServiceCollection (a list of registrations)", 18, DIM).move_to([0, 1.85, 0])
        rows = ["ILogger → ConsoleLogger", "IEmailSender → SmtpEmailSender", "IClock → SystemClock"]
        lst = VGroup(*[box(r, BLUE, w=5.6, size=18, font=MONO) for r in rows]).arrange(DOWN, buff=0.14).move_to([0, 0.3, 0])
        self.show(t, lst)
        self.say("Real app: sending email in a test would be slow, flaky and embarrassing.")
        self.play(lst[1].rect.animate.set_stroke(RED).set_fill(RED, 0.2), run_time=0.3)
        r1 = mono("services.RemoveAll<IEmailSender>();", 18, RED).move_to([0, -1.6, 0])
        self.show(r1)
        self.play(FadeOut(lst[1]), run_time=0.4)
        fake = box("IEmailSender → FakeEmailSender (instance)", GREEN, w=5.6, size=16, font=MONO).move_to(lst[1])
        r2 = mono("services.AddSingleton(fake);", 18, GREEN).move_to([0, -2.2, 0])
        self.show(r2)
        self.play(FadeIn(fake), run_time=0.4)
        self.win("Everything that asks for IEmailSender now gets your fake. Nothing else changed.")
