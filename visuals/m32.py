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


def mark(ok, pos, size=26):
    return Text("✓" if ok else "✗", font=SANS, font_size=size, color=GREEN if ok else RED).move_to(pos)


class M32E1(Deep):
    title = "32 · Exercise 1 · Check what people type"
    goal = "An operator in Germany types an oven setpoint. The server was installed in English."
    parts = ["150,0 becomes 1500", "Read it their way", "Range and rate", "Remember"]

    def story(self):
        self.part()
        op = row_box("operator types", "150,0", BLUE, w=3.0).move_to([-4.6, 0.6, 0])
        srv = row_box("server, English settings", "reads 1500", RED, w=3.4).move_to([0, 0.6, 0])
        plc = row_box("oven PLC", "clamps to 250 °C", ORANGE, w=3.0).move_to([4.6, 0.6, 0])
        self.show(op)
        self.say("In Germany a comma is the decimal point. 150,0 means one hundred and fifty.")
        self.play(Create(arrow(op, srv)), FadeIn(srv), run_time=0.5)
        self.warn("On an English server, the comma is a thousands separator: 150,0 is read as 1500.")
        self.play(Create(arrow(srv, plc)), FadeIn(plc), run_time=0.5)
        self.say("The PLC's own limit saves the oven. The batch is ruined anyway.")

        self.part()
        hd = VGroup(label("culture", 16, DIM), label("decimal", 16, DIM), label("thousands", 16, DIM), label("'150,0' is", 16, DIM))
        rows = [
            ("en-US, default", "point", "comma", "1500", RED),
            ("en-US, Float", "point", "not allowed", "refused", YELLOW),
            ("de-DE, Float", "comma", "not allowed", "150", GREEN),
        ]
        xs = [-4.2, -1.4, 0.9, 3.8]
        for h, x in zip(hd, xs):
            h.move_to([x, 1.3, 0])
        self.show(hd)
        for i, (c, d, t, r, col) in enumerate(rows):
            y = 0.6 - i * 0.75
            g = VGroup(mono(c, 17, FG).move_to([xs[0], y, 0]), mono(d, 17, FG).move_to([xs[1], y, 0]),
                       mono(t, 17, FG).move_to([xs[2], y, 0]), mono(r, 17, col).move_to([xs[3], y, 0]))
            self.play(FadeIn(g, shift=RIGHT * 0.2), run_time=0.4)
            self.wait(0.8)
        self.say("Read with the OPERATOR's culture, and allow no thousands separators in a setpoint.")
        self.win("Then an ambiguous entry is refused, with a reason, instead of quietly misread.")

        self.part()
        x0, x1 = -5.6, 5.6

        def px(v):
            return x0 + (v - 0) / 280 * (x1 - x0)

        axis = Line([px(0), -0.4, 0], [px(280), -0.4, 0], stroke_color=BORDER, stroke_width=2)
        ok = Rectangle(width=px(250) - px(20), height=0.5, stroke_width=0, fill_color=GREEN, fill_opacity=0.18).move_to([(px(20) + px(250)) / 2, -0.4, 0])
        lims = VGroup(mono("min 20", 15, GREEN).move_to([px(20), -0.95, 0]), mono("max 250", 15, GREEN).move_to([px(250), -0.95, 0]))
        self.show(axis, ok, lims)
        cur = Triangle(color=YELLOW, fill_opacity=1).scale(0.12).rotate(PI).move_to([px(150), 0.0, 0])
        band = Rectangle(width=px(180) - px(120), height=0.5, stroke_color=YELLOW, stroke_width=2, fill_color=YELLOW, fill_opacity=0.2).move_to([px(150), -0.4, 0])
        cl = mono("now 150, step at most 30", 15, YELLOW).next_to(cur, UP, buff=0.12)
        self.show(cur, band, cl)
        self.say("Two checks: inside the process limits, and not too far from the current value at once.")
        for v, okv, text in ((260, False, "260: above 250"), (50, False, "50: in range, but a step of 100"), (165, True, "165: accepted")):
            d = Dot([px(v), -0.4, 0], radius=0.11, color=GREEN if okv else RED)
            t = mono(text, 16, GREEN if okv else RED).move_to([0, -1.7, 0])
            self.play(FadeIn(d, scale=0.5), FadeIn(t), run_time=0.4)
            self.wait(1.4)
            self.play(FadeOut(t), run_time=0.2)
        self.say("'50' for '150' is a valid temperature. Only the rate-of-change check catches that typo.")

        self.recap([
            "Parse what people type in their culture, without thousands separators.",
            "NaN and infinity parse fine, and are never setpoints.",
            "Check the range AND the step from the current value.",
            "Refuse with a reason an operator can act on. The PLC checks again.",
        ])


class M32E2(Deep):
    title = "32 · Exercise 2 · Two steps for anything that moves"
    goal = "Five conveyors on one screen. A start button. A mouse that slips by one row."
    parts = ["One click, one conveyor", "Select, then operate", "What the server checks", "Remember"]

    def rows(self):
        g = VGroup(*[box("conveyor " + str(i), BLUE, w=3.2, h=0.5, size=16) for i in range(1, 6)]).arrange(DOWN, buff=0.12)
        return g.move_to([-3.6, -0.3, 0])

    def story(self):
        self.part()
        rows = self.rows()
        start = box("Start", GREEN, w=1.6, h=0.6, size=18).move_to([1.0, -0.3, 0])
        self.show(rows, start)
        self.say("The operator means conveyor 3. The click lands on conveyor 4.")
        self.recolor(rows[3], ORANGE)
        self.play(Indicate(start, color=GREEN), run_time=0.4)
        m = row_box("conveyor 4", "STARTED", RED, w=2.6).move_to([4.6, -0.3, 0])
        self.play(Create(arrow(start, m)), FadeIn(m), run_time=0.5)
        self.warn("One click, the wrong machine moves. A fitter is clearing a jam on conveyor 4.")

        self.part()
        rows = self.rows()
        self.show(rows)
        self.say("Step one: SELECT. The device is highlighted, and the server hands out a token.")
        self.recolor(rows[2], YELLOW)
        tok = token("token a3f9 · 30 s", YELLOW, 15).move_to([1.2, 0.6, 0])
        self.play(FadeIn(tok, shift=RIGHT * 0.3), run_time=0.4)
        q = mono("Start conveyor 3?", 20, YELLOW).move_to([1.6, -0.4, 0])
        self.show(q)
        self.say("Step two: OPERATE, with that token, within 30 seconds. The question names the device.")
        m = row_box("conveyor 3", "started", GREEN, w=2.6).move_to([4.8, -1.4, 0])
        self.play(Create(arrow(q, m)), FadeIn(m), run_time=0.5)
        self.win("A misclick now selects the wrong row and asks the wrong question, out loud. Nothing moves.")

        self.part()
        checks = ["a selection with this token exists", "it is less than 30 s old", "it is for THIS device",
                  "it belongs to THIS operator", "it has not been used yet"]
        lines = VGroup(*[mono(c, 18, FG) for c in checks]).arrange(DOWN, buff=0.26, aligned_edge=LEFT).move_to([-1.6, 0.3, 0])
        for l in lines:
            self.play(FadeIn(l, shift=RIGHT * 0.2), FadeIn(mark(True, l.get_left() + LEFT * 0.4, 22)), run_time=0.35)
        self.say("The server checks all five, every time. A browser dialog can be skipped by any script.")
        side = VGroup(mono("token of 3, used on 4   -> WrongDevice", 16, RED),
                      mono("double-click on Start    -> 2nd: NotSelected", 16, RED),
                      mono("Ben selects 3 while Anna holds it -> refused", 16, RED)).arrange(DOWN, buff=0.22, aligned_edge=LEFT).move_to([0.2, -2.0, 0])
        self.show(side)
        self.say("And a selection is exclusive: while Anna holds conveyor 3, nobody else can select it.")

        self.recap([
            "Anything that moves: select first, then operate.",
            "The token is for one device, one operator, one use, a few seconds.",
            "Enforce it on the server, not only in the browser.",
            "Power-grid SCADA has worked this way for decades.",
        ])


class M32E3(Deep):
    title = "32 · Exercise 3 · Commands go stale"
    goal = "The network to line 3 is down for 40 minutes. The queue keeps every command. Then it delivers."
    parts = ["A queue keeps everything", "Late, twice, out of order", "The gate", "Remember"]

    def story(self):
        self.part()
        hmi = row_box("HMI", "start conveyor 3", BLUE, w=2.8).move_to([-4.8, 0.5, 0])
        q = row_box("queue", "", YELLOW, w=3.0).move_to([0, 0.5, 0])
        line = row_box("line 3", "network down", RED, w=2.8).move_to([4.8, 0.5, 0])
        self.show(hmi, q, line)
        self.play(Create(arrow(hmi, q)), run_time=0.3)
        self.travel(token("start 07:12", ORANGE, 14), hmi.get_right(), q.get_center(), t=0.5, fade=False)
        self.say("At-least-once delivery: a queue never loses a command. That is its whole job.")
        clock = mono("07:12 ... 07:30 ... 07:52", 20, DIM).move_to([0, -1.0, 0])
        self.show(clock)
        swap_text(self, line.sub, "back at 07:52", GREEN)
        self.warn("At 07:52 the 'start' from 07:12 arrives. A fitter has been inside since 07:40.")

        self.part()
        rows = VGroup(
            row_box("late", "start from 40 minutes ago", ORANGE, w=4.2),
            row_box("twice", "redelivered after a crash", PURPLE, w=4.2),
            row_box("out of order", "old 'start' after newer 'stop'", RED, w=4.2),
        ).arrange(RIGHT, buff=0.3).move_to([0, 0.3, 0])
        for r in rows:
            self.play(FadeIn(r, shift=UP * 0.2), run_time=0.4)
            self.wait(0.9)
        self.say("For a report, all three are harmless. For a command that moves something, each can hurt.")
        fields = mono("every command: Id, target, sequence, created at, time to live", 18, YELLOW).move_to([0, -1.4, 0])
        self.show(fields)
        self.say("So every command carries what the consumer needs to judge it.")

        self.part()
        gate = row_box("command gate", "", TEAL, w=2.6, h=2.6).move_to([0, 0.0, 0])
        mach = row_box("conveyor 3", "", GREEN, w=2.4).move_to([5.0, 0.0, 0])
        self.show(gate, mach)
        self.play(Create(arrow(gate, mach)), run_time=0.3)
        items = [
            ("c7 start #7", "Execute", GREEN, True),
            ("c7 start #7", "Duplicate: Id seen", PURPLE, False),
            ("c2 start (40 min)", "Expired", ORANGE, False),
            ("c5 stop #5", "Superseded: #7 ran", RED, False),
        ]
        for text, verdict, col, passes in items:
            t = token(text, col, 14).move_to([-5.0, 0.0, 0])
            self.play(FadeIn(t), run_time=0.2)
            self.play(t.animate.move_to(gate.get_center()), run_time=0.45)
            v = mono(verdict, 17, col).move_to([0, -1.7, 0])
            self.play(FadeIn(v), run_time=0.2)
            if passes:
                self.play(t.animate.move_to(mach.get_center()), run_time=0.45)
            else:
                self.play(t.animate.shift(DOWN * 0.8).set_opacity(0.2), run_time=0.4)
            self.play(FadeOut(t), FadeOut(v), run_time=0.2)
        self.say("Only a command that is new, fresh and the latest for its target gets through.")
        self.win("And every dropped command is logged and shown: 'your start from 07:12 expired'.")

        self.recap([
            "Queues deliver late, twice and out of order. Plan for all three.",
            "Id for duplicates, time to live for late, sequence per target for order.",
            "Never replay control commands after an outage. A person decides again.",
            "Dropping a command must be visible, never silent.",
        ])


class M32E4(Deep):
    title = "32 · Exercise 4 · \"Sent\" is not \"done\""
    goal = "The write to the press setpoint returned without an error. What does the press hold now?"
    parts = ["Acknowledged", "Read it back", "Three answers", "Remember"]

    def story(self):
        self.part()
        srv = row_box("our service", "write 80", BLUE, w=2.8).move_to([-4.4, 0.5, 0])
        plc = row_box("press PLC", "Setpoint = 70", ORANGE, w=3.2).move_to([3.8, 0.5, 0])
        self.show(srv, plc)
        self.travel(token("write 80", BLUE, 14), srv.get_right(), plc.get_left(), t=0.6)
        self.travel(token("ack", GREEN, 14), plc.get_left(), srv.get_right(), t=0.6)
        self.say("The PLC acknowledges. No exception. The log says 'setpoint changed to 80'.")
        why = VGroup(mono("panel switched to LOCAL: remote writes ignored", 17, RED),
                     mono("PLC program clamps to 75", 17, RED),
                     mono("next scan overwrites it from the recipe", 17, RED)).arrange(DOWN, buff=0.2, aligned_edge=LEFT).move_to([0, -1.3, 0])
        self.show(why)
        self.warn("Acknowledged means 'I received your request'. It does not mean the value is there.")

        self.part()
        srv = row_box("verified writer", "", BLUE, w=3.0).move_to([-4.4, 0.5, 0])
        plc = row_box("press PLC", "Setpoint = 70", ORANGE, w=3.2).move_to([3.8, 0.5, 0])
        self.show(srv, plc)
        self.travel(token("write 80", BLUE, 14), srv.get_right(), plc.get_left(), t=0.5)
        self.say("Attempt 1: write 80, then READ the value back. This write got lost.")
        self.travel(token("read: 70", RED, 14), plc.get_left(), srv.get_right(), t=0.5)
        cmp_ = mono("|70 - 80| > tolerance: try again", 18, RED).move_to([0, -0.9, 0])
        self.show(cmp_)
        self.travel(token("write 80", BLUE, 14), srv.get_right(), plc.get_left(), t=0.5)
        swap_text(self, plc.sub, "Setpoint = 80", GREEN)
        self.travel(token("read: 80", GREEN, 14), plc.get_left(), srv.get_right(), t=0.5)
        swap_text(self, cmp_, "|80 - 80| <= tolerance: Verified, attempt 2", GREEN, size=18)
        self.win("Done means: the machine reports the value we asked for, within a tolerance.")

        self.part()
        a = row_box("Verified", "the PLC holds 80", GREEN, w=3.6).move_to([-4.4, 0.4, 0])
        b = row_box("Mismatch", "the PLC holds 75", ORANGE, w=3.6).move_to([0, 0.4, 0])
        c = row_box("Failed", "no answer", RED, w=3.6).move_to([4.4, 0.4, 0])
        for x, t in ((a, "Carry on."), (b, "It answered, and refused or changed it. A person must look."), (c, "A connection problem. Alarm, and treat the value as unknown.")):
            self.play(FadeIn(x, shift=UP * 0.2), run_time=0.4)
            self.say(t)
        lim = mono("a few attempts, then stop: never 'retry until it works'", 18, YELLOW).move_to([0, -1.3, 0])
        self.show(lim)
        self.say("An unlimited retry writes the setpoint at 03:00, when the network returns and nobody expects it.")

        self.recap([
            "An acknowledged write is a received request, not a changed value.",
            "Read it back and compare with a tolerance.",
            "Report Verified, Mismatch and Failed differently.",
            "Retry a small, fixed number of times; let cancellation through.",
        ])


class M32E5(Deep):
    title = "32 · Exercise 5 · Notice silence"
    goal = "Our service sends setpoints to a PLC. How does it know the PLC is still running its program?"
    parts = ["A life counter", "Frozen but answering", "Lost, then back slowly", "Remember"]

    def story(self):
        self.part()
        plc = row_box("PLC", "life counter: 41", ORANGE, w=3.0).move_to([-4.4, 0.5, 0])
        srv = row_box("our watchdog", "last change: 0.0 s ago", BLUE, w=3.6).move_to([4.0, 0.5, 0])
        self.show(plc, srv)
        self.say("The PLC program adds 1 to a counter every second. Our side reads it.")
        for v in (42, 43, 44):
            swap_text(self, plc.sub, "life counter: " + str(v), YELLOW)
            self.travel(token(str(v), YELLOW, 14), plc.get_right(), srv.get_left(), t=0.4)
            swap_text(self, srv.sub, "last change: 0.0 s ago", YELLOW)
        self.win("A changing counter proves that the PLC's logic is running, not just its network card.")

        self.part()
        plc = row_box("PLC", "program STOPPED", RED, w=3.0).move_to([-4.4, 0.5, 0])
        srv = row_box("our watchdog", "last change: 0 s ago", BLUE, w=3.6).move_to([4.0, 0.5, 0])
        self.show(plc, srv)
        self.say("The program stops. The communication card still answers every request: 44, 44, 44.")
        for s in (1, 2, 3):
            self.travel(token("44", DIM, 14), plc.get_right(), srv.get_left(), t=0.35)
            swap_text(self, srv.sub, "last change: " + str(s) + " s ago", YELLOW if s < 3 else ORANGE)
        self.travel(token("44", DIM, 14), plc.get_right(), srv.get_left(), t=0.35)
        swap_text(self, srv.sub, "4 s > 3 s timeout: LOST", RED)
        acts = VGroup(mono("stop sending setpoints", 17, FG), mono("show its values as stale", 17, FG),
                      mono("raise one alarm", 17, FG), mono("do not replay what was missed", 17, FG)).arrange(DOWN, buff=0.16, aligned_edge=LEFT).move_to([0, -1.6, 0])
        self.show(acts)
        self.warn("Messages kept arriving. Only the unchanged counter shows that the PLC is frozen.")

        self.part()
        st = box("Starting", DIM, w=2.2, h=0.7, size=17).move_to([-5.0, 0.6, 0])
        he = box("Healthy", GREEN, w=2.2, h=0.7, size=17).move_to([-1.0, 0.6, 0])
        lo = box("Lost", RED, w=2.2, h=0.7, size=17).move_to([3.4, 0.6, 0])
        self.show(st, he, lo)
        self.play(Create(arrow(st, he, DIM, "first beat", size=14)), Create(arrow(he.get_right() + UP * 0.15, lo.get_left() + UP * 0.15, RED, "silent > timeout", size=14)), run_time=0.5)
        back = CurvedArrow(lo.get_bottom() + LEFT * 0.3, he.get_bottom() + RIGHT * 0.3, color=GREEN, angle=-TAU / 6)
        bl = label("3 changing beats in a row", 15, GREEN).next_to(back, DOWN, buff=0.1)
        self.play(Create(back), FadeIn(bl), run_time=0.5)
        self.say("Going to Lost: at once, and onLost runs once. Coming back: only after several good beats.")
        beats = VGroup(*[token(t, c, 14) for t, c in (("45", GREEN), ("46", GREEN), ("gap", RED), ("47", GREEN), ("48", GREEN), ("49", GREEN))]).arrange(RIGHT, buff=0.25).move_to([0, -2.1, 0])
        for b in beats:
            self.play(FadeIn(b, scale=0.6), run_time=0.25)
        self.say("A gap during recovery starts the count again. A flickering link stays Lost, calmly.")

        self.recap([
            "Watch a counter that must change, not messages that must arrive.",
            "Measure the silence on a monotonic clock.",
            "Lost: go to the agreed safe state once. Recover only after several good beats.",
            "The PLC watches YOUR heartbeat the same way.",
        ])


class M32E6(Deep):
    title = "32 · Exercise 6 · Who changed what, and why"
    goal = "A batch is scrapped. Somebody set the oven to 240 °C at 08:10. Who? Why? Can we trust the record?"
    parts = ["An answer months later", "A chain of fingerprints", "Edit one, break the rest", "Remember"]

    def entry(self, n, user, change, reason, prev, h, color=BLUE):
        g = row_box("#" + str(n) + "  " + user + "  " + change, "prev " + prev + "  hash " + h, color, w=6.6)
        why = label("\"" + reason + "\"", 14, DIM).next_to(g.text, RIGHT, buff=0.2)
        return VGroup(g, why), g

    def story(self):
        self.part()
        bad = row_box("Oven.Setpoint", "240", RED, w=3.2).move_to([-3.6, 0.6, 0])
        self.show(bad)
        self.say("The database holds the current value. It says nothing about how it got there.")
        rec = row_box("audit trail", "08:10  ben  160 -> 240  'speed up the batch'", GREEN, w=6.0).move_to([2.6, -0.9, 0])
        self.play(FadeIn(rec, shift=UP * 0.2), run_time=0.4)
        self.win("An audit trail answers: who, when, from what, to what, and why. A reason is required.")
        self.say("Food and pharma plants must keep one (FDA 21 CFR Part 11). Every plant is better off with one.")

        self.part()
        e1, b1 = self.entry(1, "anna", "150 -> 160", "recipe B", "-", "abaf…")
        e2, b2 = self.entry(2, "ben", "160 -> 240", "speed up", "abaf…", "4b31…")
        e3, b3 = self.entry(3, "anna", "240 -> 160", "recipe B", "4b31…", "310a…")
        VGroup(e1, e2, e3).arrange(DOWN, buff=0.35).move_to([-0.6, 0.0, 0])
        for e in (e1, e2, e3):
            self.play(FadeIn(e, shift=DOWN * 0.2), run_time=0.4)
        self.say("Each entry's hash is a fingerprint of its fields AND of the previous entry's hash.")
        for a, b in ((b1, b2), (b2, b3)):
            self.play(Create(CurvedArrow(a.get_right() + DOWN * 0.1, b.get_right() + UP * 0.1, color=YELLOW, angle=-TAU / 4)), run_time=0.4)
        self.say("So the entries are chained: each one vouches for everything before it.")

        self.part()
        e1, b1 = self.entry(1, "anna", "150 -> 160", "recipe B", "-", "abaf…")
        e2, b2 = self.entry(2, "ben", "160 -> 170", "speed up", "abaf…", "4b31…", RED)
        e3, b3 = self.entry(3, "anna", "240 -> 160", "recipe B", "4b31…", "310a…")
        VGroup(e1, e2, e3).arrange(DOWN, buff=0.35).move_to([-0.6, 0.0, 0])
        self.show(e1, e2, e3)
        self.say("Somebody edits entry 2 by hand: 240 becomes 170. The stored hash stays 4b31…")
        recomputed = mono("recomputed: 9c0e…  stored: 4b31…", 17, RED).next_to(VGroup(e1, e2, e3), DOWN, buff=0.35)
        self.show(recomputed)
        self.warn("Verify recomputes every hash. Entry 2 no longer matches its fingerprint: index 1 is reported.")
        self.say("Remove an entry instead, and the next one's 'prev' points at nothing. Also caught.")
        self.say("Rewrite the WHOLE chain? Copy the latest hash somewhere else daily, and that fails too.")

        self.recap([
            "Every change: who, when, old value, new value, and a required reason.",
            "Append only: the application may insert, never update or delete.",
            "Hash-chain the entries; verify the chain regularly.",
            "Keep a copy of the latest hash outside the database.",
        ])
