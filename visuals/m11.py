from lib import *


class M11E1(Ex):
    title = "11 · Exercise 1 · TrialService"
    goal = "Make time something you pass in, so a test can move the clock."

    def story(self):
        ln = Lanes(["trial"], total=16, x0=-4.6, x1=5.6, top=0.9)
        self.show(ln)
        bar = ln.bar(0, 0, 14, "14-day trial", BLUE)
        self.grow(bar, t=0.6)
        st = ln.mark(0, "StartedAt", GREEN, lanes=1); en = ln.mark(14, "ExpiresAt", RED, lanes=1)
        self.show(st, en)
        self.warn("With DateTimeOffset.UtcNow a test would have to wait 14 real days.")
        now = ln.mark(0.8, "now", YELLOW, lanes=1)
        now[1].next_to(now[0], DOWN, buff=0.08)
        self.show(now)
        code = mono("var clock = new FakeTimeProvider();   clock.Advance(TimeSpan.FromDays(13.2));", 15, YELLOW).move_to([0, -0.9, 0])
        self.show(code)
        self.play(now.animate.shift(RIGHT * (ln.x(13.2) - ln.x(0.8))), run_time=1.0)
        d = mono("DaysLeft = 1    (0.8 days left, rounded UP)", 18, GREEN).move_to([0, -1.7, 0])
        self.show(d)
        self.play(now.animate.shift(RIGHT * (ln.x(14) - ln.x(13.2))), run_time=0.5)
        self.win("At exactly ExpiresAt the trial IS expired: now >= ExpiresAt.")


class M11E2(Ex):
    title = "11 · Exercise 2 · FakeEmailSender and WelcomeService"
    goal = "A fake is a simple stand-in that records what happened so the test can look."

    def story(self):
        svc = box("WelcomeService", BLUE, w=3.2, size=18).move_to([-3.6, 0.6, 0])
        iface = box("IEmailSender", YELLOW, w=2.6, size=18, font=MONO).move_to([0.4, 0.6, 0])
        real = box("SmtpEmailSender", BORDER, w=3.2, size=17, sub="production").move_to([4.5, 1.4, 0])
        fake = box("FakeEmailSender", GREEN, w=3.2, size=17, sub="tests").move_to([4.5, -0.2, 0])
        self.show(svc, iface, real, fake, arrow(svc, iface), arrow(iface.get_right(), real.get_left()), arrow(iface.get_right(), fake.get_left()))
        self.say("The service only knows the interface, so a test can plug in the fake.")
        self.travel(token("Welcome, Ada!", GREEN, 14), svc, iface, fake, t=0.5)
        sent = mono('Sent = [ ("ada@x.test", "Welcome, Ada!", ...) ]', 16, GREEN).move_to([1.0, -1.4, 0])
        self.show(sent)
        self.say("The fake does not send anything. It adds the email to a list the test can assert on.")
        f = mono("fake.FailWith = new EmailDeliveryException(...)", 16, RED).move_to([1.0, -2.0, 0])
        self.show(f)
        self.win("Tell the fake to fail, and check the service returns false instead of crashing.")


class M11E3(Ex):
    title = "11 · Exercise 3 · ShippingSpec.Cases"
    goal = "Good test cases sit on the boundaries, where off-by-one bugs live."

    def story(self):
        ax = NumberLine(x_range=[0, 5, 1], length=9, color=DIM, include_numbers=False, stroke_width=2).move_to([0, 0.9, 0])
        nums = VGroup(*[mono(str(i), 16, DIM).next_to(ax.n2p(i), DOWN, buff=0.15) for i in range(6)])
        kg = label("weight (kg)", 16, DIM).next_to(ax, RIGHT, buff=0.2)
        base = Line(ax.n2p(0), ax.n2p(2), color=GREEN, stroke_width=8)
        step1 = Line(ax.n2p(2), ax.n2p(3), color=YELLOW, stroke_width=8); step2 = Line(ax.n2p(3), ax.n2p(4), color=ORANGE, stroke_width=8)
        self.show(ax, nums, kg)
        self.play(Create(base), Create(step1), Create(step2), run_time=0.7)
        l1 = label("4.99", 16, GREEN).next_to(base, UP, buff=0.15); l2 = label("6.49", 16, YELLOW).next_to(step1, UP, buff=0.15); l3 = label("7.99", 16, ORANGE).next_to(step2, UP, buff=0.15)
        self.show(l1, l2, l3)
        self.say("The price jumps at 2 kg, and again for every STARTED extra kg.")
        dots = VGroup(*[Dot(ax.n2p(v), radius=0.1, color=RED) for v in (2.0, 2.1, 3.0, 3.5)])
        self.play(LaggedStart(*[FadeIn(d, scale=2) for d in dots], lag_ratio=0.3), run_time=1.0)
        self.say("Test exactly ON the edge and just past it. A test at 1 kg cannot tell < from <=.")
        ms = label("mutants: wrong boundary · rounding down · express not doubled · express free · no weight check", 14, DIM).move_to([0, -1.2, 0])
        self.show(ms)
        self.say("Do the same for the other rule (free from 50.00) and for combinations (express + free).", color=ORANGE)
        self.win("A case list is good when every plausible bug makes at least one case fail.")


class M11E4(Ex):
    title = "11 · Exercise 4 · TaskTrackerFactory"
    goal = "Start the whole real API inside the test, with two parts swapped out."

    def story(self):
        outer = RoundedRectangle(corner_radius=0.2, width=8.6, height=2.9, stroke_color=BLUE, stroke_width=2.5, fill_color=BLUE, fill_opacity=0.05).move_to([1.3, 0.1, 0])
        ot = label("TaskTracker.Api, running in memory (WebApplicationFactory)", 15, BLUE).move_to(outer.get_top() + DOWN * 0.25)
        parts, arrs = chain(["middleware", "endpoints", "TaskService"], BORDER, w=2.2, buff=0.5, size=16)
        VGroup(parts, arrs).move_to([1.3, 0.6, 0])
        dbx = box("database", RED, w=2.6, size=16, sub="real file").move_to([-0.6, -0.75, 0])
        clk = box("TimeProvider", RED, w=2.6, size=16, sub="system clock").move_to([3.2, -0.75, 0])
        test = box("test", GREEN, w=1.6, size=18).move_to([-5.6, 0.6, 0])
        self.show(outer, ot, parts, arrs, dbx, clk, test)
        self.say("The test sends real HTTP requests through the real pipeline. No mocks in between.")
        d2 = box("database", GREEN, w=2.6, size=16, sub="private in-memory SQLite").move_to(dbx)
        c2 = box("TimeProvider", GREEN, w=2.6, size=16, sub="FakeTimeProvider").move_to(clk)
        self.play(ReplacementTransform(dbx, d2), run_time=0.5)
        self.say("UseSetting(\"ConnectionStrings:Tasks\", ...) points it at a database only this test sees.")
        self.play(ReplacementTransform(clk, c2), run_time=0.5)
        self.say("ConfigureTestServices: RemoveAll<TimeProvider>() then AddSingleton<TimeProvider>(Clock).")
        self.travel(token("POST /tasks", YELLOW, 14), test, parts[0], parts[1], parts[2], t=0.4)
        self.win("Everything else is production code. That is what makes the test worth trusting.")
