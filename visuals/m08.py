from lib import *


class M08E1(Ex):
    title = "08 · Exercise 1 · Validated SmtpOptions"
    goal = "Turn loose settings text into a typed object, and refuse to start if it is wrong."

    def story(self):
        js = CodeBlock("""
"Smtp": {
  "Host": "mail.acme.test",
  "Port": 587
}""", size=18).move_to([-4.0, 0.4, 0])
        jt = label("appsettings.json", 16, DIM).next_to(js, UP, buff=0.12)
        cls = CodeBlock("""
class SmtpOptions
{
    [Required]        string? Host
    [Range(1, 65535)] int Port
}""", size=18).move_to([2.6, 0.4, 0])
        self.show(js, jt)
        self.say("Configuration is a tree of text keys and values.")
        self.play(FadeIn(arrow(js, cls, text="Bind")), FadeIn(cls), run_time=0.6)
        self.say("Bind copies each value onto the property with the same name.")
        self.focus(cls, 2, 3)
        self.say("Attributes state the rules. ValidateDataAnnotations() checks them.")
        bad = label('"Port": 0   →   the app refuses to start', 20, RED).move_to([0, -1.6, 0])
        self.show(bad)
        self.win("ValidateOnStart() fails at startup, not at 3 a.m. on first use.")


class M08E2(Ex):
    title = "08 · Exercise 2 · FeatureFlags.Read"
    goal = "Walk the children of a configuration section."

    def story(self):
        root = box("Features", YELLOW, w=2.4, size=20).move_to([-4.2, 0.3, 0])
        kids = [("NewCheckout", '"true"', True), ("DarkMode", '"false"', False), ("Beta", '"maybe"', False)]
        rows = VGroup()
        for i, (k, v, on) in enumerate(kids):
            y = 1.2 - i * 0.9
            kb = box(k, BLUE, w=2.6, size=18, font=MONO).move_to([-0.6, y, 0])
            vb = box(v, PURPLE, w=1.6, size=18, font=MONO).move_to([1.9, y, 0])
            rb = box("true" if on else "false", GREEN if on else RED, w=1.4, size=18, font=MONO).move_to([4.6, y, 0])
            rows.add(VGroup(kb, vb, rb, arrow(root.get_right(), kb.get_left()), arrow(vb, rb)))
        self.show(root)
        self.play(*[FadeIn(r[0]) for r in rows], *[FadeIn(r[1]) for r in rows], *[GrowArrow(r[3]) for r in rows], run_time=0.7)
        self.say("GetSection(\"Features\").GetChildren() gives one entry per flag: a Key and a Value.")
        for r in rows: self.play(GrowArrow(r[4]), FadeIn(r[2]), run_time=0.4)
        self.say("Values are text. bool.TryParse turns \"true\" into true; anything odd counts as false.")
        self.win("ToDictionary(child => child.Key, child => bool.TryParse(child.Value, out var on) && on)")


class M08E3(Ex):
    title = "08 · Exercise 3 · Named options"
    goal = "One options class, several named sets of values."

    def story(self):
        s = box("Payments:Stripe", BLUE, w=3.2, size=18, font=MONO).move_to([-4.3, 0.9, 0])
        p = box("Payments:Paypal", PURPLE, w=3.2, size=18, font=MONO).move_to([-4.3, -0.4, 0])
        so = box('PaymentOptions "Stripe"', BLUE, w=4.0, size=17, sub="BaseUrl = https://stripe.test").move_to([0.9, 0.9, 0])
        po = box('PaymentOptions "Paypal"', PURPLE, w=4.0, size=17, sub="BaseUrl = https://paypal.test").move_to([0.9, -0.4, 0])
        self.show(s, p)
        self.play(GrowArrow(arrow(s, so)), GrowArrow(arrow(p, po)), FadeIn(so), FadeIn(po), run_time=0.7)
        self.say("services.Configure<PaymentOptions>(\"Stripe\", section) binds a section under a name.")
        ask = mono('options.Get("Paypal")', 20, YELLOW).move_to([4.6, -1.6, 0])
        self.show(ask)
        self.flash(po, YELLOW)
        self.say("IOptionsMonitor<T>.Get(name) fetches the instance with that name.")
        self.win("Same class, same code, different values per provider.")


class M08E4(Ex):
    title = "08 · Exercise 4 · RetryOptionsValidator"
    goal = "Rules that compare two settings need code, not attributes."

    def story(self):
        opts = CodeBlock("""
MaxAttempts = 0
BaseDelay   = 10 s
MaxDelay    = 1 s""", size=20, plain=True).move_to([-3.9, 0.4, 0])
        self.show(opts)
        r1 = box("1 ≤ MaxAttempts ≤ 10 ?", BLUE, w=4.6, size=18).move_to([2.4, 1.0, 0])
        r2 = box("MaxDelay ≥ BaseDelay ?", BLUE, w=4.6, size=18).move_to([2.4, -0.2, 0])
        self.show(r1, r2)
        self.focus(opts, 0); self.recolor(r1, RED)
        self.focus(opts, 1, 2); self.recolor(r2, RED)
        self.say("Check every rule and collect every failure. Do not stop at the first.")
        res = VGroup(label("Fail:", 18, RED), label("• MaxAttempts must be between 1 and 10.", 17, RED), label("• MaxDelay must not be less than BaseDelay.", 17, RED)).arrange(DOWN, buff=0.14, aligned_edge=LEFT).move_to([1.2, -1.75, 0])
        self.show(res)
        self.win("One start-up error that lists everything to fix beats three restarts.")


class M08E5(Ex):
    title = "08 · Exercise 5 · LiveGreeter"
    goal = "A singleton that sees configuration changes without a restart."

    def story(self):
        ln = Lanes(["config file", "IOptions<T>", "IOptionsMonitor<T>"], total=10, x0=-2.4, top=1.2, gap=0.85)
        self.show(ln)
        c1 = ln.bar(0, 0, 5, 'Text = "Hello"', BLUE); c2 = ln.bar(0, 5, 10, 'Text = "Howdy"', ORANGE)
        self.grow(c1, t=0.5)
        o1 = ln.bar(1, 0, 10, '"Hello" for ever (read once, then frozen)', RED)
        m1 = ln.bar(2, 0, 5, '"Hello"', GREEN)
        self.grow(o1, m1, t=0.7)
        edit = ln.mark(5, "file edited")
        self.show(edit)
        self.grow(c2, t=0.5)
        m2 = ln.bar(2, 5, 10, '"Howdy"', GREEN)
        self.grow(m2, t=0.5)
        self.say("IOptions<T> is a snapshot taken once. IOptionsMonitor<T>.CurrentValue is always the latest.")
        self.win("In a singleton, inject IOptionsMonitor<T> and read CurrentValue each time you need it.")
