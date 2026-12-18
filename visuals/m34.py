from lib import *


def row_box(text, sub, color=TEAL, w=4.0, h=1.15):
    """A caption and a second line in mono that is large enough to read."""
    t = Text(text, font=SANS, font_size=16, color=FG, disable_ligatures=True)
    u = Text(sub, font=MONO, font_size=15, color=YELLOW, disable_ligatures=True)
    content = VGroup(t, u).arrange(DOWN, buff=0.14)
    r = RoundedRectangle(corner_radius=0.14, width=max(w, content.width + 0.6), height=h,
                         stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=0.14)
    content.move_to(r)
    g = VGroup(r, content)
    g.rect, g.text, g.sub = r, t, u
    return g


def lines(rows, size=16, color=FG):
    return VGroup(*[mono(r, size, color) for r in rows]).arrange(DOWN, buff=0.1, aligned_edge=LEFT)


def mark(ok, pos, size=26):
    return Text("✓" if ok else "✗", font=SANS, font_size=size, color=GREEN if ok else RED).move_to(pos)


class M34E1(Deep):
    title = "34 · Exercise 1 · Record before you touch"
    goal = "LabelPrinter.cs: 4,000 lines from 2009, no tests. The forklift app reads its labels."
    parts = ["Change it and hope", "Record what it does", "Compare after every step", "Remember"]

    def story(self):
        self.part()
        old = lines(["W: 2.0 KG"], 18).move_to([-3.6, 0.3, 0])
        new = lines(["W: 2 KG"], 18, RED).move_to([0.4, 0.3, 0])
        fork = row_box("forklift app", "cannot parse weight", RED, w=3.0).move_to([4.4, 0.3, 0])
        self.show(old)
        self.say("A small tidy-up of the weight format. It looks harmless, and the labels still print.")
        self.play(Create(arrow(old, new)), FadeIn(new), run_time=0.5)
        self.play(Create(arrow(new, fork)), FadeIn(fork), run_time=0.5)
        self.warn("Monday: nobody knew the forklift app parsed the decimal point.")

        self.part()
        orders = VGroup(*[box(t, BLUE, w=2.6, h=0.5, size=14, font=MONO) for t in
                          ("#1001 Bosch DE 1.25", "#1002 acme US 12", "#1005 Acme uk 2")]).arrange(DOWN, buff=0.15).move_to([-4.6, 0.2, 0])
        pr = row_box("old printer", "unchanged", ORANGE, w=2.4).move_to([-1.2, 0.2, 0])
        snap = lines(["== #1001 Bosch DE 1.25kg", "ORDER 00001001", "TO: BOSCH / DE", "W: 1.3 KG", "SVC: STANDARD",
                      "== #1002 acme US 12kg", "EXPRESS ORDER 00001002", "..."], 14).move_to([3.6, 0.2, 0])
        frame = SurroundingRectangle(snap, color=GREEN, buff=0.18, corner_radius=0.1)
        lab = mono("approved.txt", 15, GREEN).next_to(frame, UP, buff=0.1)
        self.show(orders, pr)
        self.play(*[Create(arrow(o, pr)) for o in orders], run_time=0.5)
        self.say("Run the OLD code over many inputs, and save everything it prints, as text.")
        self.play(Create(arrow(pr, frame)), FadeIn(snap), Create(frame), FadeIn(lab), run_time=0.7)
        self.say("Bugs included. You record what it does, not what it should do.")
        self.win("That file goes into the repository: today's behaviour, approved.")

        self.part()
        a = lines(["== #1001 Bosch", "ORDER 00001001", "W: 1.3 KG", "== #1005 Acme", "W: 2.0 KG"], 15).move_to([-3.6, 0.1, 0])
        b = lines(["== #1001 Bosch", "ORDER 00001001", "W: 1.3 KG", "== #1005 Acme", "W: 2 KG"], 15).move_to([0.6, 0.1, 0])
        ha = mono("approved", 15, GREEN).next_to(a, UP, buff=0.25)
        hb = mono("after the change", 15, YELLOW).next_to(b, UP, buff=0.25)
        self.show(a, b, ha, hb)
        self.say("After every change, record again and compare, input by input.")
        self.play(a[4].animate.set_color(RED), b[4].animate.set_color(RED), run_time=0.4)
        diff = VGroup(mono("#1005 Acme, line 1:", 15, RED), mono("expected 'W: 2.0 KG'", 15, RED), mono("but got 'W: 2 KG'", 15, RED)).arrange(DOWN, buff=0.1, aligned_edge=LEFT).move_to([4.6, 0.1, 0])
        self.show(diff)
        self.win("Caught in a second, on your machine, before any label is printed.")
        self.say("Intended? Approve the new file in the same commit. Not intended? Undo.")

        self.recap([
            "Legacy code is code without tests, whatever its age.",
            "Before changing it, record what it does for many inputs.",
            "Exceptions are behaviour too: record them.",
            "Compare after every step; approve changes on purpose.",
        ])


class M34E2(Deep):
    title = "34 · Exercise 2 · Find the corners"
    goal = "Which orders should the golden master try? Not the ten you can think of."
    parts = ["Typical orders", "Values at every limit", "Every combination", "Remember"]

    def axis(self, y=-0.2):
        x0, x1 = -5.8, 5.8

        def px(v):
            return x0 + v / 32 * (x1 - x0)

        line = Line([px(0), y, 0], [px(32), y, 0], stroke_color=BORDER, stroke_width=2)
        ticks = VGroup(*[mono(str(v), 14, DIM).move_to([px(v), y - 0.75, 0]) for v in (0, 10, 20, 30)])
        return px, VGroup(line, ticks)

    def story(self):
        self.part()
        px, ax = self.axis()
        self.show(ax)
        self.say("Typical orders: 1 kg, 5 kg, 12 kg, 20 kg. All print fine.")
        dots = VGroup(*[Dot([px(v), -0.2, 0], radius=0.1, color=BLUE) for v in (1, 5, 12, 20)])
        self.play(FadeIn(dots), run_time=0.4)
        lims = VGroup(*[DashedLine([px(v), 0.6, 0], [px(v), -0.5, 0], color=ORANGE) for v in (0.5, 10, 30)])
        tags = VGroup(mono("< 0.5", 14, ORANGE).move_to([px(0.5) + 0.3, 0.85, 0]), mono("< 10", 14, ORANGE).move_to([px(10), 0.85, 0]),
                      mono("> 30", 14, ORANGE).move_to([px(30), 0.85, 0]))
        self.show(lims, tags)
        self.warn("But the code decides at 0.5, 10 and 30 kg. No typical order is near them.")

        self.part()
        px, ax = self.axis()
        self.show(ax)
        lims = VGroup(*[DashedLine([px(v), 0.6, 0], [px(v), -0.5, 0], color=ORANGE) for v in (0.5, 10, 30)])
        self.show(lims)
        self.say("For every limit: just below, exactly at, just above.")
        for v in (0.5, 10, 30):
            trio = VGroup(*[Dot([px(v) + d, -0.2, 0], radius=0.08, color=c) for d, c in ((-0.14, YELLOW), (0, GREEN), (0.14, YELLOW))])
            self.play(FadeIn(trio, scale=0.5), run_time=0.35)
        vals = mono("0.49  0.5  0.51   9.99  10  10.01   29.99  30  30.01", 16, YELLOW).move_to([0, -1.7, 0])
        self.show(vals)
        self.win("Is it > 30 or >= 30? The three values tell you, whichever the code says.")

        self.part()
        cols = VGroup(
            VGroup(label("weight", 16, DIM), mono("9 values", 16, YELLOW)).arrange(DOWN, buff=0.15),
            mono("×", 22, DIM),
            VGroup(label("country", 16, DIM), mono("DE UK uk US", 16, YELLOW)).arrange(DOWN, buff=0.15),
            mono("×", 22, DIM),
            VGroup(label("express", 16, DIM), mono("no yes", 16, YELLOW)).arrange(DOWN, buff=0.15),
            mono("×", 22, DIM),
            VGroup(label("customer", 16, DIM), mono("3 names", 16, YELLOW)).arrange(DOWN, buff=0.15),
        ).arrange(RIGHT, buff=0.4).move_to([0, 0.7, 0])
        self.show(cols)
        total = row_box("216 orders", "recorded in a few milliseconds", GREEN, w=3.6).move_to([0, -1.0, 0])
        self.play(FadeIn(total, shift=UP * 0.2), run_time=0.5)
        self.say("Every combination of a few values per field. The real spellings too: UK and uk.")
        self.say("It found that 10 kg prints as \"10\" not \"10.0\", and \"uk\" is not mapped to GB.")

        self.recap([
            "Surprises live at the limits the code checks.",
            "Take values just below, at and just above each limit.",
            "Combine a few values per field, including real-world spellings.",
            "Hundreds of inputs cost milliseconds. Use them.",
        ])


class M34E3(Deep):
    title = "34 · Exercise 3 · Cut a seam"
    goal = "The shift report asks the server's clock and PLANT-SQL-01, in the middle of a long method."
    parts = ["Cannot run here", "Extract, then override", "What the test controls", "Remember"]

    def story(self):
        self.part()
        rep = row_box("LegacyShiftReport.Build", "long method", ORANGE, w=3.4).move_to([-2.6, 0.2, 0])
        clk = row_box("DateTime.Now", "a different answer every run", RED, w=3.4).move_to([2.8, 1.0, 0])
        db = row_box("PLANT-SQL-01", "not reachable from here", RED, w=3.4).move_to([2.8, -0.7, 0])
        self.show(rep, clk, db)
        self.play(Create(arrow(rep, clk)), Create(arrow(rep, db)), run_time=0.5)
        self.warn("On a build server it throws. At night it reports a different shift. It cannot be tested.")

        self.part()
        a = lines(["string Build(lineId)", "{", "  var now = DateTime.Now;", "  // 200 lines", "  var rows = Sql.Query(...);", "}"], 16).move_to([-3.6, 0.0, 0])
        b = lines(["string Build(lineId)", "{", "  var now = Now();", "  // 200 lines", "  var rows = LoadCounts(...);", "}",
                   "protected virtual DateTime Now()", "protected virtual ... LoadCounts(...)"], 16).move_to([2.6, 0.0, 0])
        self.show(a)
        self.say("Step one: \"Extract Method\" on the two calls. Visual Studio does it; nothing else changes.")
        self.play(TransformFromCopy(a, b), run_time=0.8)
        self.play(b[2].animate.set_color(YELLOW), b[4].animate.set_color(YELLOW), b[6].animate.set_color(GREEN), b[7].animate.set_color(GREEN), run_time=0.4)
        self.win("Two seams: virtual methods a subclass may replace. Build itself is untouched.")

        self.part()
        base = row_box("LegacyShiftReport", "Build: the real 2009 logic", ORANGE, w=3.8).move_to([0, 1.0, 0])
        sub = row_box("TestableShiftReport", "Now() and LoadCounts() overridden", GREEN, w=3.8).move_to([0, -0.8, 0])
        self.show(base, sub)
        self.play(Create(Arrow(sub.get_top(), base.get_bottom(), buff=0.1, color=DIM)), run_time=0.4)
        t1 = mono("Now = 2026-03-15 02:00", 15, YELLOW).move_to([-4.4, -0.8, 0])
        t2 = VGroup(mono("rows in memory", 15, YELLOW), mono("asked: 22:00 to 06:00 ?", 15, GREEN)).arrange(DOWN, buff=0.1).move_to([4.6, -0.8, 0])
        self.show(t1, t2)
        self.say("The test fixes the time, supplies the rows, and checks which shift window was asked for.")
        out = mono("Line L1 · shift C · 2026-03-14", 16, GREEN).move_to([0, -2.2, 0])
        self.show(out)
        self.win("2 a.m. belongs to the night shift that started the day before. Now that is a test.")

        self.recap([
            "A seam: a place to change behaviour without editing the code there.",
            "Make the first cut with a safe, mechanical refactoring.",
            "Test the real method; replace only the clock and the database.",
            "Prefer constructor injection when you can; override when you must.",
        ])


class M34E4(Deep):
    title = "34 · Exercise 4 · Grow the new feature beside the old code"
    goal = "Acme wants an 18-digit GS1 SSCC on every pallet label from March."
    parts = ["Into the big method?", "A sprout", "The check digit", "The proof", "Remember"]

    def story(self):
        self.part()
        big = Rectangle(width=3.2, height=3.4, stroke_color=ORANGE, fill_color=ORANGE, fill_opacity=0.1).move_to([-2.2, -0.3, 0])
        bl = mono("Print(): 600 lines", 16, ORANGE).next_to(big, UP, buff=0.1)
        stripes = VGroup(*[Line([-3.6, y, 0], [-0.8 - (i % 3) * 0.4, y, 0], stroke_color=DIM, stroke_width=2) for i, y in enumerate([0.9 - k * 0.3 for k in range(9)])])
        self.show(big, bl, stripes)
        new = Rectangle(width=2.6, height=0.4, stroke_color=RED, fill_color=RED, fill_opacity=0.25).move_to([-2.2, -0.6, 0])
        self.play(FadeIn(new), run_time=0.4)
        self.warn("Barcode code in the middle of the big method: untestable, and mixed with everything else.")

        self.part()
        big = Rectangle(width=3.2, height=3.4, stroke_color=ORANGE, fill_color=ORANGE, fill_opacity=0.1).move_to([-3.4, -0.3, 0])
        bl = mono("Print(): unchanged", 16, ORANGE).next_to(big, UP, buff=0.1)
        call = mono("+ SSCC: barcode(order)", 15, GREEN).move_to([-3.4, -0.6, 0])
        sprout = row_box("Sscc (new class)", "CheckDigit · Build · ForAcme", GREEN, w=3.6).move_to([2.8, -0.3, 0])
        tests = mono("20 tests", 16, GREEN).next_to(sprout, DOWN, buff=0.2)
        self.show(big, bl)
        self.play(FadeIn(sprout), FadeIn(tests), run_time=0.5)
        self.play(FadeIn(call), Create(arrow(call, sprout)), run_time=0.5)
        self.win("New code in a new, small, fully tested class. The old method gets one call.")

        self.part()
        digits = "10614141123456789"
        cells_ = VGroup(*[cell(d, BLUE, size=16, w=0.48, h=0.5) for d in digits]).arrange(RIGHT, buff=0.05).move_to([-0.3, 0.7, 0])
        ws = VGroup(*[mono("3" if (16 - i) % 2 == 0 else "1", 14, YELLOW).next_to(cells_[i], DOWN, buff=0.12) for i in range(17)])
        self.show(cells_)
        self.say("From the RIGHTMOST digit: multiply by 3, 1, 3, 1, ... and add it all up.")
        self.play(LaggedStart(*[FadeIn(w) for w in reversed(ws)], lag_ratio=0.08), run_time=1.2)
        s = mono("sum = 143", 18, FG).move_to([-1.4, -0.9, 0])
        c = mono("check = (10 - 143 % 10) % 10 = 7", 18, GREEN).move_to([1.8, -0.9, 0])
        self.show(s)
        self.show(c)
        chk = cell("7", GREEN, size=16, w=0.48, h=0.5).next_to(cells_, RIGHT, buff=0.05)
        self.play(FadeIn(chk, scale=0.6), run_time=0.4)
        self.say("A scanner redoes this sum. One wrong digit, and the pallet is rejected at the dock.")

        self.part()
        rows = VGroup(
            VGroup(mono("216 labels", 17, FG), mono("144 unchanged", 17, GREEN), mono("72 Acme: + 1 line", 17, YELLOW)).arrange(RIGHT, buff=0.7),
        ).move_to([0, 0.6, 0])
        self.show(rows)
        d = mono("#5001 acme DE 0.49kg, line 5: unexpected 'SSCC: 040123450000050011'", 15, YELLOW).move_to([0, -0.6, 0])
        self.show(d)
        self.win("The golden master shows exactly one new line per Acme label, and nothing else.")

        self.recap([
            "New behaviour goes into new code, not into the big method.",
            "Test the sprout fully; it is small and has no legacy around it.",
            "Change the old code in one place, to call it.",
            "Let the golden master prove nothing else changed.",
        ])


class M34E5(Deep):
    title = "34 · Exercise 5 · Move one operation at a time"
    goal = "The label service moves to a new server. Print, reprint, void, and whatever else calls it."
    parts = ["The big switch", "A router in front", "Move, and move back", "The forgotten caller", "Remember"]

    def setup_(self):
        r = box("router", DIM, w=1.8, h=0.6, size=18).move_to([-3.6, 0.0, 0])
        old = row_box("old service", "2009", ORANGE, w=2.6).move_to([2.6, 1.1, 0])
        new = row_box("new service", "2026", GREEN, w=2.6).move_to([2.6, -1.1, 0])
        return r, old, new

    def story(self):
        self.part()
        old = row_box("old service", "off on Saturday", ORANGE, w=3.0).move_to([-3.0, 0.0, 0])
        new = row_box("new service", "on on Saturday", GREEN, w=3.0).move_to([3.0, 0.0, 0])
        self.show(old, new)
        self.play(Create(arrow(old, new)), run_time=0.4)
        self.warn("Everything at once: every difference shows up on Monday, at the same time, in every plant.")

        self.part()
        r, old, new = self.setup_()
        self.show(r, old, new)
        ops = VGroup(*[mono(o, 15, FG) for o in ("print", "reprint", "void")]).arrange(DOWN, buff=0.25).move_to([-5.6, 0.0, 0])
        self.show(ops)
        self.play(Create(arrow(r, old)), run_time=0.4)
        self.say("One front door. At first every operation goes to the old service, as before.")

        self.part()
        r, old, new = self.setup_()
        self.show(r, old, new)
        to_old = arrow(r, old)
        self.show(to_old)
        tbl = VGroup(*[mono(o, 15, FG) for o in ("print", "reprint", "void")]).arrange(DOWN, buff=0.25).move_to([-5.6, 0.0, 0])
        self.show(tbl)
        for i in range(3):
            self.play(tbl[i].animate.set_color(GREEN), run_time=0.3)
            self.wait(0.5)
        to_new = arrow(r, new)
        self.show(to_new)
        self.say("print moves, then reprint, then void, a week apart. Each move is a setting.")
        self.play(tbl[1].animate.set_color(ORANGE), run_time=0.3)
        self.say("reprint misbehaves? Move it back. Seconds, not a reinstall.")

        self.part()
        r, old, new = self.setup_()
        self.show(r, old, new, arrow(r, new))
        scan = row_box("returns-area scanner", "calls reprint-2013", RED, w=3.2).move_to([-3.6, -1.8, 0])
        self.show(scan)
        self.play(Create(arrow(scan, r)), run_time=0.3)
        self.play(Create(arrow(r, old, color=RED)), run_time=0.4)
        cnt = mono("old: reprint-2013 x 41 this week", 15, RED).next_to(old, UP, buff=0.15)
        self.show(cnt)
        self.warn("Every listed operation moved, and the old service still gets calls. Not yet.")
        self.say("Retire the old system on evidence: zero traffic, from anybody, for a while.")

        self.recap([
            "Put a router in front of old and new.",
            "Unknown operations go to the old system: it has always handled everything.",
            "Move one operation at a time; keep moving back possible.",
            "Retire the old system only when it gets no traffic at all.",
        ])


class M34E6(Deep):
    title = "34 · Exercise 6 · Run old and new side by side"
    goal = "The rewritten printer passes every test you wrote. Does it match the old one on real orders?"
    parts = ["Both, every time", "Keep score", "Exceptions", "Remember"]

    def story(self):
        self.part()
        req = box("order", BLUE, w=1.6, h=0.6, size=18).move_to([-5.2, 0.0, 0])
        pr = row_box("parallel run", "", PURPLE, w=2.4, h=0.8).move_to([-2.2, 0.0, 0])
        old = row_box("old printer", "label A", ORANGE, w=2.4).move_to([1.6, 1.1, 0])
        new = row_box("new printer", "label B", GREEN, w=2.4).move_to([1.6, -1.1, 0])
        cmp = box("A = B ?", YELLOW, w=1.6, h=0.6, size=18).move_to([4.8, 0.0, 0])
        self.show(req, pr, old, new, cmp)
        fwd = Arrow(req.get_right() + UP * 0.13, pr.get_left() + UP * 0.13, buff=0.08, color=DIM, stroke_width=3)
        self.play(Create(fwd), Create(arrow(pr, old)), Create(arrow(pr, new)), Create(arrow(old, cmp)), Create(arrow(new, cmp)), run_time=0.6)
        self.say("Every real order goes through both printers.")
        back = Arrow(pr.get_left() + DOWN * 0.13, req.get_right() + DOWN * 0.13, buff=0.08, color=ORANGE, stroke_width=4)
        bl = mono("label A", 14, ORANGE).next_to(back, DOWN, buff=0.12)
        self.play(Create(back), FadeIn(bl), run_time=0.4)
        self.win("The caller always gets the OLD label. The new one is only compared.")

        self.part()
        bar_bg = Rectangle(width=8, height=0.5, stroke_color=BORDER).move_to([0, 0.6, 0])
        ok = Rectangle(width=8 * 0.866, height=0.5, stroke_width=0, fill_color=GREEN, fill_opacity=0.5).align_to(bar_bg, LEFT).move_to([bar_bg.get_left()[0] + 4 * 0.866, 0.6, 0])
        self.show(bar_bg)
        self.play(GrowFromEdge(ok, LEFT), run_time=0.8)
        rate = mono("1000 orders · 86.6 % match · 134 differences", 17, FG).next_to(bar_bg, UP, buff=0.2)
        self.show(rate)
        samples = VGroup(mono("#24 uk 13.4kg:  old 'TO: BOSCH / uk'   new 'TO: BOSCH / GB'", 15, YELLOW),
                         mono("#33 uk 27.8kg:  old 'TO: BOSCH / uk'   new 'TO: BOSCH / GB'", 15, YELLOW),
                         mono("(first 100 kept, every one counted)", 15, DIM)).arrange(DOWN, buff=0.15, aligned_edge=LEFT).move_to([0, -0.9, 0])
        self.show(samples)
        self.say("A week of real orders finds what no specification mentioned.")
        self.say("Now a person decides: is \"uk\" a bug to fix, or a carrier rule to copy?")

        self.part()
        old = row_box("old throws", "the caller sees it, unchanged", ORANGE, w=3.6).move_to([-3.2, 0.3, 0])
        new = row_box("new throws", "recorded, never passed on", GREEN, w=3.6).move_to([3.2, 0.3, 0])
        self.show(old, new)
        self.say("The new code cannot hurt production yet: its exceptions are caught and counted.")
        self.say("The old code behaves exactly as before, exceptions included.")
        warn = mono("print, book, send: never twice. Only side-effect-free work runs in parallel.", 16, RED).move_to([0, -1.5, 0])
        self.show(warn)
        self.warn("Two printed labels per pallet is not a safe experiment.")

        self.recap([
            "Run old and new on real requests; always return the old answer.",
            "Count matches; keep samples of the differences.",
            "Swallow and record the new code's exceptions; pass on the old one's.",
            "Only for work without side effects.",
        ])
