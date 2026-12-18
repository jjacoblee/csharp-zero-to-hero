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


def swap_text(scene, holder, new_text, color=YELLOW, size=15, t=0.3):
    new = Text(new_text, font=MONO, font_size=size, color=color, disable_ligatures=True).move_to(holder)
    scene.play(Transform(holder, new), run_time=t)


class M31E1(Deep):
    title = "31 · Exercise 1 · Which shift was it?"
    goal = "Day from 06:00, Late from 14:00, Night from 22:00, local time. The data is stored in UTC."
    parts = ["One instant, many clocks", "Seven, eight, nine hours", "Find the shift", "Remember"]

    def story(self):
        self.part()
        line = Line([-6.0, 0.9, 0], [6.0, 0.9, 0], stroke_color=BORDER, stroke_width=2)
        dot = Dot([0, 0.9, 0], radius=0.12, color=YELLOW)
        tag = label("one instant", 16, YELLOW).next_to(dot, UP, buff=0.15)
        self.show(line, dot, tag)
        self.say("Something happens at one instant. Every clock in the world shows it differently.")
        utc = row_box("UTC", "14:30 +00:00", GREEN, w=3.4).move_to([0, -1.0, 0])
        chi = row_box("Chicago", "09:30 -05:00", BLUE, w=3.4).move_to([-4.3, -1.0, 0])
        ber = row_box("Berlin", "16:30 +02:00", PURPLE, w=3.4).move_to([4.3, -1.0, 0])
        self.play(*[FadeIn(b, shift=DOWN * 0.2) for b in (chi, utc, ber)], *[Create(Line(dot.get_center(), b.get_top(), stroke_color=DIM, stroke_width=1.5)) for b in (chi, utc, ber)], run_time=0.6)
        self.win("Store the UTC one. It never skips or repeats an hour, and every server agrees on it.")
        swap_text(self, chi.sub, "08:30 -06:00", ORANGE)
        self.say("In January the same Chicago clock is six hours behind, not five. A zone is rules, not a number.")
        self.say("So local time is converted through the zone's rules, only to show it or to read a plan.")

        self.part()
        lanes = Lanes(["ordinary night", "8 March 2026", "1 November 2026"], 10, x0=-3.0, x1=6.0, top=1.0, gap=1.0)
        self.show(lanes)
        ticks = VGroup(*[label(h, 14, DIM).move_to([lanes.x(i), 1.65, 0]) for i, h in ((0, "22:00"), (8, "+8 h"))])
        self.show(ticks)
        self.play(GrowFromEdge(lanes.bar(0, 0, 8, "22:00 to 06:00", BLUE), LEFT), run_time=0.6)
        self.say("Night shift: 22:00 to 06:00 on the plant's clocks. Usually eight hours.")
        self.play(GrowFromEdge(lanes.bar(1, 0, 7, "7 hours: 02:00 jumps to 03:00", ORANGE), LEFT), run_time=0.6)
        self.say("In spring the clocks jump from 02:00 to 03:00. 02:30 does not exist that night.")
        self.play(GrowFromEdge(lanes.bar(2, 0, 9, "9 hours: 01:00 to 02:00 twice", RED), LEFT), run_time=0.6)
        self.say("In autumn they go back from 02:00 to 01:00. 01:30 happens twice.")
        self.warn("'start plus 8 hours' is right 363 nights a year. Parts per hour are wrong on the other two.")

        self.part()
        axis = Line([-6.2, 0.4, 0], [6.2, 0.4, 0], stroke_color=BORDER, stroke_width=2)
        self.show(axis)
        starts = ["Mon Late", "Mon Night", "Tue Day", "Tue Late", "Tue Night"]
        xs = [-5.2, -2.6, 0.0, 2.6, 5.2]
        marks = VGroup()
        for name, x in zip(starts, xs):
            tick = Line([x, 0.2, 0], [x, 0.6, 0], stroke_color=TEAL, stroke_width=3)
            t = label(name, 15, TEAL).move_to([x, 0.95, 0])
            marks.add(VGroup(tick, t))
        self.play(LaggedStart(*[FadeIn(m) for m in marks], lag_ratio=0.15), run_time=0.8)
        self.say("List every shift start of yesterday, today and tomorrow, in UTC, through the zone rules.")
        inst = Triangle(color=YELLOW, fill_opacity=1).scale(0.14).rotate(PI).move_to([-1.3, -0.2, 0])
        it = label("an event, Tue 03:00", 16, YELLOW).next_to(inst, DOWN, buff=0.15)
        self.show(inst, it)
        self.say("Sort them. The shift is the LAST start at or before the instant.")
        band = Rectangle(width=2.6, height=0.5, stroke_width=0, fill_color=GREEN, fill_opacity=0.3).move_to([-1.3, 0.4, 0])
        self.play(FadeIn(band), Indicate(marks[1], color=GREEN), run_time=0.6)
        self.win("Monday's night shift. It ends at the NEXT start, Tue Day, however long that is.")
        self.say("Starting exactly at 06:00 belongs to the new shift: compare with 'at or before', not 'before'.")

        self.recap([
            "Store instants in UTC. Convert to local time only to show them or to read a plan.",
            "A time zone is rules by name (America/Chicago), never a fixed number of hours.",
            "Skipped local times move forward; repeated ones need a stated choice.",
            "A shift ends at the next shift's start. Never 'start plus 8 hours'.",
        ])


class M31E2(Deep):
    title = "31 · Exercise 2 · How long was the line down?"
    goal = "When did the stop start, and how long did it last? Two questions, two different clocks."
    parts = ["Two clocks", "A time sync during a stop", "Keep both", "Remember"]

    def story(self):
        self.part()
        wall = row_box("wall clock: what time is it?", "09:00:00  (can jump)", BLUE, w=5.2).move_to([-3.3, 0.4, 0])
        mono_ = row_box("monotonic clock: how long?", "3 712.4 s  (only counts up)", GREEN, w=5.2).move_to([3.3, 0.4, 0])
        self.show(wall, mono_)
        self.say("The wall clock is the time of day. People and time synchronization can set it.")
        self.say("The monotonic clock (Stopwatch) only counts up, steadily. Nobody can set it.")
        swap_text(self, wall.sub, "08:55:00  (synced!)", RED)
        self.warn("A sync moved the wall clock back five minutes. The stopwatch did not even notice.")

        self.part()
        lanes = Lanes(["real time", "wall clock"], 6, x0=-3.4, x1=5.8, top=0.9, gap=1.3)
        self.show(lanes)
        self.play(GrowFromEdge(lanes.bar(0, 0, 4, "stopped for 4 minutes", ORANGE), LEFT), run_time=0.7)
        s = mono("09:00", 16, BLUE).move_to([lanes.x(0), -0.9, 0])
        self.play(GrowFromEdge(lanes.bar(1, 0, 3, "09:00 to 09:03", BLUE), LEFT), FadeIn(s), run_time=0.6)
        self.say("The line stops. The wall clock says 09:00.")
        sync = lanes.mark(3, "time sync: -5 min", RED, lanes=2)
        self.show(sync)
        self.say("After three minutes the server's clock, five minutes fast, is pulled back.")
        e = mono("08:59", 16, RED).move_to([lanes.x(4), -0.9, 0])
        self.play(GrowFromEdge(lanes.bar(1, 3, 4, "08:58", RED), LEFT), FadeIn(e), run_time=0.5)
        res = mono("wall end - wall start = -1 minute", 20, RED).move_to([0, -1.9, 0])
        self.show(res)
        self.warn("A stop that lasted four minutes is reported as minus one minute.")

        self.part()
        rec = VGroup(
            mono("Reason        jam at station 4", 18, FG),
            mono("StartedUtc    09:00     <- wall clock", 18, BLUE),
            mono("Duration      4 min     <- monotonic clock", 18, GREEN),
            mono("ClockAdjusted yes", 18, ORANGE),
        ).arrange(DOWN, buff=0.22, aligned_edge=LEFT).move_to([0, 0.3, 0])
        frame = SurroundingRectangle(rec, color=BORDER, buff=0.3, corner_radius=0.12)
        self.show(frame)
        for r in rec:
            self.play(FadeIn(r, shift=RIGHT * 0.2), run_time=0.35)
        self.say("Take WHEN from the wall clock and HOW LONG from the monotonic one. Keep both readings.")
        self.say("The wall clock moved -1 min, real time 4 min. More than a second apart: it was adjusted.")
        self.win("The report is right, and it says why the timestamps look odd.")

        self.recap([
            "Wall clock for 'when', monotonic clock (Stopwatch) for 'how long'.",
            "A wall clock difference can be an hour off, or negative.",
            "Record both at the start; compare them at the end.",
            "Inject the clocks, so a test can set the wall clock back.",
        ])


class M31E3(Deep):
    title = "31 · Exercise 3 · A PLC clock nobody has set"
    goal = "The PLC stamps its events with its own clock. It is 2 minutes 13 seconds slow. Nobody knows that."
    parts = ["Events in the wrong order", "Difference plus travel", "Take the smallest", "Remember"]

    def bar(self, x, height, travel, color=GREEN):
        base = -2.2
        unit = 0.022
        skew = Rectangle(width=0.55, height=height * unit, stroke_width=0, fill_color=TEAL, fill_opacity=0.55)
        skew.move_to([x, base + height * unit / 2, 0])
        tr = Rectangle(width=0.55, height=max(travel * unit, 0.02), stroke_width=0, fill_color=color, fill_opacity=0.85)
        tr.next_to(skew, UP, buff=0)
        return VGroup(skew, tr)

    def story(self):
        self.part()
        plc = row_box("PLC: motor overload", "stamped 09:58:02", ORANGE, w=4.0).move_to([-3.6, 0.6, 0])
        srv = row_box("server: e-stop pressed", "stamped 09:59:40", BLUE, w=4.0).move_to([3.6, 0.6, 0])
        self.show(plc, srv)
        self.say("Two events, from two clocks. Sorted by time, the overload came first.")
        truth = mono("really: the e-stop came first, then the overload, at 10:00:15", 18, RED).move_to([0, -1.0, 0])
        self.show(truth)
        self.warn("The PLC's clock is 133 s slow. The incident report blames the wrong thing.")

        self.part()
        dev = row_box("device time T", "09:57:47.000", ORANGE, w=3.4).move_to([-4.0, 0.6, 0])
        arr = row_box("our arrival time A", "10:00:00.180", BLUE, w=3.4).move_to([4.0, 0.6, 0])
        self.show(dev, arr)
        self.travel(token("message", YELLOW, 14), dev.get_right(), arr.get_left(), t=0.8)
        eq = VGroup(mono("A - T  =  clock difference  +  travel time", 20, FG),
                    mono("133.180 s =      133 s        +   0.180 s", 20, YELLOW)).arrange(DOWN, buff=0.25).move_to([0, -1.1, 0])
        self.show(eq)
        self.say("Every message tells us A - T: the clock difference plus how long the message travelled.")
        self.say("Travel time is never negative. It only ever ADDS to the difference.")

        self.part()
        travels = [180, 40, 900, 20, 260, 75, 30]
        xs = [-5.0 + i * 1.3 for i in range(len(travels))]
        bars = VGroup(*[self.bar(x, 70, t / 10, YELLOW) for x, t in zip(xs, travels)])
        self.play(LaggedStart(*[GrowFromEdge(b, DOWN) for b in bars], lag_ratio=0.12), run_time=1.0)
        legend = VGroup(label("clock difference", 15, TEAL), label("travel time", 15, YELLOW)).arrange(RIGHT, buff=0.6).move_to([3.4, 1.6, 0])
        self.show(legend)
        self.say("Seven messages: the same clock difference, different travel times. One got stuck for 0.9 s.")
        avg = sum(travels) / len(travels) / 10
        aline = DashedLine([-5.6, -2.2 + (70 + avg) * 0.022, 0], [3.2, -2.2 + (70 + avg) * 0.022, 0], color=RED)
        at = label("average", 15, RED).next_to(aline, RIGHT, buff=0.1)
        self.show(aline, at)
        self.warn("The average includes the average travel time, and one slow message drags it up.")
        best = bars[3]
        ring = SurroundingRectangle(best, color=GREEN, buff=0.08, corner_radius=0.06)
        bl = label("smallest: 133.02 s", 16, GREEN).next_to(ring, UP, buff=0.5)
        self.play(Create(ring), FadeIn(bl), run_time=0.5)
        self.win("The SMALLEST sample is off only by the fastest message's travel time. NTP reasons the same way.")
        self.play(FadeOut(bars[0]), FadeOut(bars[1]), run_time=0.4)
        self.say("Keep only recent messages: device clocks drift, so old samples describe an old clock.")

        self.recap([
            "A device timestamp is only as good as the device's clock.",
            "Arrival minus device time = clock difference + travel time.",
            "The smallest recent sample is the best estimate; averages are pulled by slow messages.",
            "Store both timestamps, so a better estimate can be applied later.",
        ])


class M31E4(Deep):
    title = "31 · Exercise 4 · Raw counts to bar, with a quality"
    goal = "The PLC says 13824. The operator needs bar. And sometimes the wire is broken."
    parts = ["Counts, not bar", "A straight line", "Outside the line", "Remember"]

    def px(self, raw):
        return -4.6 + raw / 36000 * 9.4

    def py(self, bar):
        return -2.3 + (bar + 2) / 14 * 4.0

    def chart(self):
        xa = Line([self.px(0), self.py(0), 0], [self.px(36000), self.py(0), 0], stroke_color=BORDER)
        ya = Line([self.px(0), self.py(-2), 0], [self.px(0), self.py(12), 0], stroke_color=BORDER)
        xl = label("raw counts", 15, DIM).move_to([self.px(20000), self.py(0) - 0.25, 0])
        yl = label("bar", 15, DIM).next_to(ya, UP, buff=0.05)
        p0, p1 = Dot([self.px(0), self.py(0), 0], color=TEAL), Dot([self.px(27648), self.py(10), 0], color=TEAL)
        l0 = mono("(0, 0)", 14, TEAL).next_to(p0, LEFT, buff=0.1)
        l1 = mono("(27648, 10)", 14, TEAL).next_to(p1, LEFT, buff=0.15)
        line = Line([self.px(0), self.py(0), 0], [self.px(27648), self.py(10), 0], color=GREEN, stroke_width=4)
        return VGroup(xa, ya, xl, yl, p0, p1, l0, l1), line

    def story(self):
        self.part()
        a = row_box("transmitter", "0 to 10 bar", TEAL, w=3.2).move_to([-4.4, 0.4, 0])
        b = row_box("analog input card", "4 to 20 mA", PURPLE, w=3.2).move_to([0, 0.4, 0])
        c = row_box("PLC tag", "0 to 27648 counts", ORANGE, w=3.2).move_to([4.4, 0.4, 0])
        self.show(a, b, c)
        self.play(Create(arrow(a, b)), Create(arrow(b, c)), run_time=0.5)
        self.say("Pressure becomes a current, the current becomes an integer. Nobody sends 'bar'.")
        self.say("13824 counts means 'half of the range': 5 bar. The conversion is up to us.")

        self.part()
        axes, line = self.chart()
        self.show(axes)
        self.play(Create(line), run_time=0.6)
        self.say("Two known points make a straight line: raw low maps to EU low, raw high to EU high.")
        d = Dot([self.px(13824), self.py(5), 0], color=YELLOW)
        dl = mono("13824 -> 5.0 bar  Good", 15, YELLOW).next_to(d, RIGHT, buff=0.15).shift(DOWN * 0.2)
        self.show(d, dl)
        self.win("Inside the raw range: the value on the line, quality Good.")

        self.part()
        axes, line = self.chart()
        self.add(axes, line)
        margin = Rectangle(width=self.px(32514) - self.px(27648), height=4.2, stroke_width=0, fill_color=YELLOW, fill_opacity=0.12)
        margin.move_to([(self.px(27648) + self.px(32514)) / 2, self.py(5), 0])
        bad = Rectangle(width=self.px(36000) - self.px(32514), height=4.2, stroke_width=0, fill_color=RED, fill_opacity=0.15)
        bad.move_to([(self.px(32514) + self.px(36000)) / 2, self.py(5), 0])
        good = Rectangle(width=self.px(27648) - self.px(0), height=4.2, stroke_width=0, fill_color=GREEN, fill_opacity=0.07)
        good.move_to([(self.px(0) + self.px(27648)) / 2, self.py(5), 0])
        names = VGroup(label("Good", 15, GREEN).move_to([good.get_x(), good.get_bottom()[1] + 0.18, 0]),
                       label("Uncertain", 13, YELLOW).move_to([margin.get_x(), margin.get_bottom()[1] + 0.18, 0]),
                       label("Bad", 15, RED).move_to([bad.get_x(), bad.get_bottom()[1] + 0.18, 0]))
        self.show(good, margin, bad, names)
        ext = DashedLine([self.px(27648), self.py(10), 0], [self.px(32514), self.py(32514 / 2764.8), 0], color=YELLOW)
        self.play(Create(ext), run_time=0.4)
        u = Dot([self.px(29000), self.py(29000 / 2764.8), 0], color=YELLOW)
        ul = mono("29000 -> 10.49 Uncertain", 15, YELLOW).next_to(u, UP, buff=0.2).shift(LEFT * 1.6)
        self.show(u, ul)
        self.say("A little over the range: still a measurement, but Uncertain. And NOT clamped to 10.")
        b = Dot([self.px(32767), self.py(5), 0], color=RED)
        bl = mono("32767 -> NaN  Bad", 15, RED).next_to(b, LEFT, buff=0.2).shift(DOWN * 0.35)
        self.show(b, bl)
        self.warn("Far outside: a broken wire or a failed card. Not a number at all: Bad, NaN.")
        self.say("Return 0 instead, and a plausible zero pulls down the shift's average. Nobody notices.")

        self.recap([
            "Raw counts become engineering units on a straight line through two points.",
            "Inside the range: Good. A little outside: Uncertain, not clamped.",
            "Far outside: Bad, value NaN, so no chart or average uses it.",
            "Carry the quality to the screen, as OPC UA and historians do.",
        ])


class M31E5(Deep):
    title = "31 · Exercise 5 · Rollover or reset?"
    goal = "A 16-bit part counter: 0 to 65535. The counter went DOWN. How many parts were made?"
    parts = ["An odometer", "Down means two things", "Plausible or not", "Remember"]

    def story(self):
        self.part()
        disp = mono("65530", 64, YELLOW).move_to([0, 0.6, 0])
        frame = SurroundingRectangle(disp, color=BORDER, buff=0.35, corner_radius=0.12)
        cap = label("part counter, 16 bits", 16, DIM).next_to(frame, UP, buff=0.15)
        self.show(frame, disp, cap)
        self.say("A PLC counter is a fixed-size number, like a car's odometer.")
        for v in ("65533", "65535", "0", "120"):
            swap_text(self, disp, v, RED if v == "0" else YELLOW, size=64, t=0.35)
            self.wait(0.25)
        self.say("After 65535 comes 0. That is a rollover. The line kept making parts.")
        self.warn("Math.Abs(120 - 65530) = 65,410 phantom parts in one minute.")

        self.part()
        left = row_box("65530, then 120", "rollover: 5 + 1 + 120 = 126", GREEN, w=5.4).move_to([-3.3, 0.6, 0])
        right = row_box("300, then 12", "PLC restarted: 12 since then", ORANGE, w=5.4).move_to([3.3, 0.6, 0])
        self.show(left)
        self.say("To the top, round to zero, up to the reading: (65535 - 65530) + 120 + 1 = 126 parts.")
        self.show(right)
        self.say("But a PLC restart also starts the counter at 0. Then the reading itself is the count.")
        self.warn("Both look like 'the counter went down'. They mean very different numbers.")

        self.part()
        lim = mono("the line makes at most 1,000 parts between two readings", 18, DIM).move_to([0, 1.5, 0])
        self.show(lim)
        a = row_box("65530 -> 120", "rollover would mean 126", GREEN, w=4.6).move_to([-3.3, 0.1, 0])
        b = row_box("300 -> 12", "rollover would mean 65,248", RED, w=4.6).move_to([3.3, 0.1, 0])
        self.show(a, b)
        ra = mono("126 <= 1,000: RolledOver, +126", 17, GREEN).move_to([-3.3, -1.3, 0])
        rb = mono("65,248 > 1,000: Reset, +12", 17, ORANGE).move_to([3.3, -1.3, 0])
        self.show(ra)
        self.say("Work out what a rollover would mean. If the line could have made that many, it rolled over.")
        self.show(rb)
        self.win("If it could not, the PLC was reset, and the parts since are the reading itself.")
        self.say("And the very first reading counts nothing: the counter may have stood at 40,000 for months.")

        self.recap([
            "A counter has a size; after its maximum comes 0.",
            "Going down is a rollover or a reset; plausibility decides which.",
            "The first reading counts nothing.",
            "Ask devices for absolute counters; compute differences yourself.",
        ])


class M31E6(Deep):
    title = "31 · Exercise 6 · Kilograms that know they are kilograms"
    goal = "weight = 2204.62. Kilograms? Pounds? The column name doesn't say, and the code can't check."
    parts = ["A number is not enough", "Through the base unit", "What may not be added", "Remember"]

    def story(self):
        self.part()
        n = mono("weight = 2204.62", 30, FG).move_to([0, 1.0, 0])
        self.show(n)
        self.say("A coil arrives from a US supplier. The number is right. The unit is lost.")
        guess = mono("2204.62 kg ?   2204.62 lb ?", 22, RED).move_to([0, 0.0, 0])
        self.show(guess)
        self.warn("1999: a Mars orbiter was lost because one program meant pound-force, the other newtons.")
        q = row_box("Quantity", "2204.62 lb", GREEN, w=3.4).move_to([0, -1.4, 0])
        self.show(q)
        self.win("A Quantity carries the number AND its unit. The unit can no longer get lost.")

        self.part()
        lb, kg, g = (row_box("pounds", "2204.62 lb", ORANGE, w=2.6).move_to([-4.6, 0.9, 0]),
                     row_box("base unit", "1000 kg", GREEN, w=2.6).move_to([0, 0.9, 0]),
                     row_box("grams", "1 000 000 g", BLUE, w=2.6).move_to([4.6, 0.9, 0]))
        self.show(lb, kg, g)
        self.play(Create(arrow(lb, kg, DIM, "x 0.4536", size=15)), Create(arrow(kg, g, DIM, "/ 0.001", size=15)), run_time=0.6)
        self.say("Every unit knows how to reach its base unit. Convert to the base, then out to the target.")
        c, k, f = (row_box("Celsius", "180 °C", ORANGE, w=2.6).move_to([-4.6, -1.4, 0]),
                   row_box("base unit", "453.15 K", GREEN, w=2.6).move_to([0, -1.4, 0]),
                   row_box("Fahrenheit", "356 °F", BLUE, w=2.6).move_to([4.6, -1.4, 0]))
        self.show(c, k, f)
        self.play(Create(arrow(c, k, DIM, "+ 273.15", size=15)), Create(arrow(k, f, DIM, "- 255.37, / 0.556", size=13)), run_time=0.6)
        self.say("Temperatures also have an offset: 0 °C is 273.15 K. A factor alone gets them wrong.")

        self.part()
        r1 = mono("5 kg + 12 mm          -> refused: mass and length", 19, RED)
        r2 = mono("20 °C + 20 °C         -> refused: not 40 °C", 19, RED)
        r3 = mono("5 kg + 2 lb           -> 5.907 kg", 19, GREEN)
        rows = VGroup(r1, r2, r3).arrange(DOWN, buff=0.35, aligned_edge=LEFT).move_to([0, 0.8, 0])
        for r in rows:
            self.play(FadeIn(r, shift=RIGHT * 0.2), run_time=0.35)
            self.wait(0.6)
        self.say("Different dimensions never mix. Two temperatures cannot be added at all.")
        fp = mono("0.1 added ten times = 0.9999999999999999", 19, YELLOW).move_to([0, -1.2, 0])
        self.show(fp)
        self.say("And after any conversion the last digit is off, so never compare with ==.")
        self.win("Compare with a relative tolerance: within 0.1 % of the larger value.")

        self.recap([
            "A value travels with its unit; a bare number loses it.",
            "Convert through one base unit per dimension; temperatures have an offset.",
            "Refuse mixed dimensions and sums of temperatures.",
            "Measurements: double with a tolerance. Money and counts: decimal or long.",
        ])
