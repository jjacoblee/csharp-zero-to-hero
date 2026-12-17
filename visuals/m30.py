from lib import *


def row_box(text, sub, color=TEAL, w=4.6):
    """A process or a thing: a caption and a second line that is large enough to read."""
    t = Text(text, font=SANS, font_size=16, color=FG, disable_ligatures=True)
    u = Text(sub, font=MONO, font_size=15, color=YELLOW, disable_ligatures=True)
    content = VGroup(t, u).arrange(DOWN, buff=0.14)
    r = RoundedRectangle(corner_radius=0.14, width=max(w, content.width + 0.6), height=1.15,
                         stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=0.14)
    content.move_to(r)
    g = VGroup(r, content)
    g.rect, g.text, g.sub = r, t, u
    return g


def swap_text(scene, holder, new_text, color=YELLOW, size=15, t=0.3):
    new = Text(new_text, font=MONO, font_size=size, color=color, disable_ligatures=True).move_to(holder)
    scene.play(Transform(holder, new), run_time=t)


class M30E1(Deep):
    title = "30 · Exercise 1 · One device, one owner"
    goal = "Three parts of the program want the press at the same moment. The press can do one thing at a time."
    parts = ["Everybody calls it", "A lock helps, then hurts", "One owner, a queue", "Remember"]

    def callers(self):
        a = box("poller", BLUE, w=2.3, h=0.75, size=18).move_to([-5.0, 1.2, 0])
        b = box("HMI button", PURPLE, w=2.3, h=0.75, size=18).move_to([-5.0, 0.0, 0])
        c = box("recipe", ORANGE, w=2.3, h=0.75, size=18).move_to([-5.0, -1.2, 0])
        return a, b, c

    def story(self):
        self.part()
        a, b, c = self.callers()
        plc = row_box("press PLC", "one TCP connection", TEAL, w=3.4).move_to([4.6, 0, 0])
        self.show(a, b, c, plc)
        self.say("A connection to a device is like a phone line: one question, then its answer.")
        ta, tb = token("read 40001", BLUE, 13), token("write 40050", PURPLE, 13)
        ta.move_to(a.get_right() + RIGHT * 0.4)
        tb.move_to(b.get_right() + RIGHT * 0.4)
        self.play(FadeIn(ta), FadeIn(tb), run_time=0.3)
        self.play(ta.animate.move_to(plc.get_left() + LEFT * 0.9 + UP * 0.25),
                  tb.animate.move_to(plc.get_left() + LEFT * 0.9 + DOWN * 0.25), run_time=0.7)
        ans = token("ok", PURPLE, 13).move_to(plc.get_left() + LEFT * 0.4)
        self.play(FadeIn(ans), run_time=0.2)
        self.play(ans.animate.move_to(a.get_right() + RIGHT * 0.5), run_time=0.7)
        self.warn("Two questions crossed on the wire. The poller got the HMI's answer as a pressure.")
        self.say("It happens twice a week, under load. On your desk, with one caller, it never happens.")

        self.part()
        a, b, c = self.callers()
        lk = box("lock", RED, w=1.5, h=0.75, size=18).move_to([0, 0, 0])
        plc = row_box("press PLC", "slow to answer today", RED, w=3.4).move_to([4.6, 0, 0])
        self.show(a, b, c, lk, plc)
        self.play(*[Create(arrow(x, lk)) for x in (a, b, c)], run_time=0.5)
        self.say("So somebody adds a lock. One caller at a time: the mix-ups stop.")
        clock = mono("HMI waits ... 1 s ... 2 s ... 4 s", 18, ORANGE).move_to([-1.5, -2.2, 0])
        self.show(clock)
        self.warn("But now the HMI's thread waits in that lock while the press is slow. The screen freezes.")

        self.part()
        a, b, c = self.callers()
        q = row_box("queue", "requests wait here", YELLOW, w=2.6).move_to([-1.4, 0, 0])
        own = row_box("owner", "ONE loop, one at a time", GREEN, w=3.2).move_to([2.0, 0, 0])
        plc = row_box("press PLC", "", TEAL, w=2.2).move_to([5.3, 0, 0])
        self.show(a, b, c, q, own, plc)
        self.play(Create(arrow(own, plc)), *[Create(arrow(x, q)) for x in (a, b, c)], Create(arrow(q, own)), run_time=0.6)
        self.say("Only the owner touches the press. Everybody else drops a request in its queue.")
        for x, col, txt in ((a, BLUE, "read"), (b, PURPLE, "write"), (c, ORANGE, "recipe")):
            self.travel(token(txt, col, 13), x.get_right(), q.get_center(), own.get_center(), plc.get_left(), t=0.35)
        self.say("The owner takes one request, asks the press, and hands the answer back to that caller.")
        self.travel(token("4.2 bar", GREEN, 13), plc.get_left(), own.get_center(), a.get_right(), t=0.4)
        self.win("The caller awaits a promise of an answer. Only the owner ever waits for the device.")
        self.travel(token("error", RED, 13), plc.get_left(), own.get_center(), b.get_right(), t=0.4)
        self.say("A failed request fails only its own caller. The owner takes the next one.")

        self.recap([
            "One loop owns the device. Nobody else calls it.",
            "Callers post a request with a promise of an answer, then await it.",
            "One failure belongs to one caller; the owner carries on.",
            "At stop: answer everything still waiting, so no caller waits for ever.",
        ])


class M30E2(Deep):
    title = "30 · Exercise 2 · Fifty readers, no locks"
    goal = "The poller writes a whole scan. Screens read all the time. Nobody may see half a scan."
    parts = ["Half a scan", "Build, then swap", "Two writers", "Remember"]

    def table(self, values, color, pos, title):
        rows = VGroup(*[mono(f"{k:<9}{v}", 17, FG) for k, v in values]).arrange(DOWN, buff=0.14, aligned_edge=LEFT)
        head = label(title, 16, color)
        g = VGroup(head, rows).arrange(DOWN, buff=0.2)
        r = RoundedRectangle(corner_radius=0.14, width=g.width + 0.6, height=g.height + 0.4, stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=0.1)
        g.move_to(r)
        out = VGroup(r, g).move_to(pos)
        out.rows = rows
        return out

    def story(self):
        self.part()
        t = self.table([("Pressure", "4.1"), ("Temp", "71.0"), ("Speed", "120")], BLUE, [-3.0, 0.2, 0], "one shared table")
        scr = box("screen", PURPLE, w=2.0, h=0.75, size=18).move_to([3.4, 0.2, 0])
        self.show(t, scr)
        self.say("The poller writes the new scan into the table, one value at a time.")
        new = mono("Pressure 4.3", 17, YELLOW).move_to(t.rows[0])
        self.play(Transform(t.rows[0], new), run_time=0.4)
        self.play(Create(arrow(t, scr, PURPLE, "reads now")), run_time=0.4)
        self.warn("The screen reads in the middle: new pressure, old temperature. A mix of two moments.")
        self.say("With a Dictionary it can be worse: reading while it changes may throw an exception.")

        self.part()
        old = self.table([("Pressure", "4.1"), ("Temp", "71.0")], DIM, [-4.4, 0.0, 0], "scan 1 (frozen)")
        cur = box("current", YELLOW, w=1.9, h=0.75, size=18).move_to([0, -1.9, 0])
        scr = box("screen", PURPLE, w=2.0, h=0.75, size=18).move_to([4.6, 1.9, 0])
        self.show(old, cur, scr)
        p1 = Arrow(cur.get_left(), old.get_bottom(), color=YELLOW, buff=0.1, stroke_width=3)
        self.play(Create(p1), run_time=0.4)
        self.say("Instead: each scan is a frozen snapshot. 'current' is one reference to the latest one.")
        self.play(Create(arrow(old.get_corner(UR) + 0.05 * UP, scr.get_left(), PURPLE, "holds scan 1")), run_time=0.4)
        new = self.table([("Pressure", "4.3"), ("Temp", "72.5")], GREEN, [0.0, -0.1, 0], "scan 2 (frozen)")
        self.show(new)
        self.say("The poller builds scan 2 on the side. Nobody can see it yet.")
        p2 = Arrow(cur.get_top(), new.get_bottom(), color=YELLOW, buff=0.1, stroke_width=3)
        self.play(ReplacementTransform(p1, p2), run_time=0.5)
        self.win("Then ONE step swaps the reference. Readers get the old snapshot or the new one, never a mix.")
        self.say("The screen still holding scan 1 is unharmed. Its next look gets scan 2. No lock anywhere.")

        self.part()
        cur = box("current: v7", YELLOW, w=2.6, h=0.75, size=18).move_to([0, 1.0, 0])
        h = row_box("HMI", "Setpoint = 80", PURPLE, w=2.8).move_to([-4.0, -0.6, 0])
        r = row_box("recipe", "Speed = 140", ORANGE, w=2.8).move_to([4.0, -0.6, 0])
        self.show(cur, h, r)
        self.say("Two threads change one tag each. Both copy v7 and change their copy.")
        self.travel(token("v8: Setpoint", PURPLE, 13), h.get_top(), cur.get_left(), t=0.4, fade=False)
        self.warn("If both just store their copy, the second one wipes out the first. A change is lost.")
        self.say("Compare-and-swap: store my copy ONLY IF current is still v7. One indivisible step.")
        no = mono("current is v8 now: retry from v8", 17, ORANGE).move_to([3.0, -2.2, 0])
        self.show(no)
        self.win("The recipe thread lost the race, copies v8, adds its change, and swaps again. Nothing lost.")

        self.recap([
            "Readers: one read of the current reference. No lock, ever.",
            "A scan is built on the side, frozen, then swapped in with one write.",
            "Several writers: compare-and-swap, and try again if someone was faster.",
            "A reader holding an old snapshot is never harmed by a new one.",
        ])


class M30E3(Deep):
    title = "30 · Exercise 3 · On the grid, without drift"
    goal = "Scan every 10 ms, like a PLC task. What does 'every 10 ms' really mean?"
    parts = ["Wait 10 after each", "Plan on a grid", "A scan runs long", "Remember"]

    def story(self):
        self.part()
        lanes = Lanes(["wait 10", "grid"], 50, x0=-4.2, x1=6.2, top=0.9, gap=1.1)
        self.show(lanes)
        self.say("The naive loop: scan (3 ms of work), then wait 10 ms, then scan again.")
        t = 0
        for _ in range(4):
            self.grow(lanes.bar(0, t, t + 3, "", BLUE))
            t += 13
        self.warn("Every round is 13 ms, not 10. After an hour the loop is 18 minutes behind. That is drift.")
        self.part()
        lanes = Lanes(["grid"], 50, x0=-4.2, x1=6.2, top=0.6, gap=1.1)
        self.show(lanes)
        ticks = VGroup(*[DashedLine([lanes.x(k), 1.2, 0], [lanes.x(k), 0.0, 0], color=BORDER) for k in range(0, 51, 10)])
        nums = VGroup(*[mono(str(k), 14, DIM).move_to([lanes.x(k), 1.45, 0]) for k in range(0, 51, 10)])
        self.show(ticks, nums)
        self.say("Instead: scan n is DUE at start + n x 10 ms. That is the grid.")
        for k in range(0, 50, 10):
            self.grow(lanes.bar(0, k, k + 3, "", GREEN), t=0.3)
        self.say("After each scan, wait only until the next due time: 7 ms here, not 10.")
        self.win("The work's own time no longer adds up. Hour after hour, scans start on the grid.")
        self.say("Ask a clock that only goes forward (a Stopwatch), never the wall clock.")

        self.part()
        lanes = Lanes(["skip", "catch up"], 60, x0=-4.2, x1=6.2, top=0.9, gap=1.3)
        ticks = VGroup(*[DashedLine([lanes.x(k), 1.5, 0], [lanes.x(k), -0.8, 0], color=BORDER) for k in range(0, 61, 10)])
        nums = VGroup(*[mono(str(k), 14, DIM).move_to([lanes.x(k), 1.75, 0]) for k in range(0, 61, 10)])
        self.show(lanes, ticks, nums)
        self.say("Scan 1 starts at 10 and takes 25 ms. It ends at 35. Scans 2 and 3 were due at 20 and 30.")
        self.grow(lanes.bar(0, 0, 2, "", GREEN), lanes.bar(0, 10, 35, "overrun", RED), t=0.5)
        self.grow(lanes.bar(0, 40, 42, "", GREEN), lanes.bar(0, 50, 52, "", GREEN), t=0.4)
        self.say("Skip: count an overrun, drop the missed scans, carry on at 40, on the grid. A PLC does this.")
        self.grow(lanes.bar(1, 0, 2, "", GREEN), lanes.bar(1, 10, 35, "overrun", RED), t=0.5)
        self.grow(lanes.bar(1, 35, 37, "", ORANGE), lanes.bar(1, 37, 39, "", ORANGE), lanes.bar(1, 40, 42, "", GREEN), t=0.4)
        self.say("Catch up: run the missed scans at once, back to back, then be on the grid again.")
        self.win("Either way: count the overrun. A late scan you cannot see is the dangerous kind.")

        self.recap([
            "Scan n is due at start + n x period.",
            "After a scan, wait until the next due time, not a whole period.",
            "Use a monotonic clock (Stopwatch), never DateTime.Now.",
            "Count overruns. Skip keeps the grid; catch up runs the missed scans.",
            "Never ask for a negative wait.",
        ])


class M30E4(Deep):
    title = "30 · Exercise 4 · In order per line, parallel across lines"
    goal = "'Start batch', 'set speed', 'stop' must run in order on line 1. Line 2 must not wait for line 1."
    parts = ["One queue for all", "A chain per line", "A failure in the chain", "Remember"]

    def story(self):
        self.part()
        q = VGroup(*[cell(t, c, 16, w=1.25) for t, c in (("L1 start", BLUE), ("L2 start", GREEN), ("L1 speed", BLUE), ("L2 stop", GREEN), ("L1 stop", BLUE))]).arrange(RIGHT, buff=0.12).move_to([0, 0.6, 0])
        self.show(q)
        self.say("One queue for everything keeps the order, of everything.")
        self.recolor(q[0], RED)
        self.warn("Line 1's press is slow today. Line 2's commands wait behind it, though they have nothing to do with it.")

        self.part()
        l1 = label("line 1", 18, BLUE).move_to([-5.6, 0.9, 0])
        l2 = label("line 2", 18, GREEN).move_to([-5.6, -0.6, 0])
        a = VGroup(*[box(t, BLUE, w=1.9, h=0.7, size=16) for t in ("start", "speed", "stop")]).arrange(RIGHT, buff=0.55).move_to([-0.6, 0.9, 0])
        b = VGroup(*[box(t, GREEN, w=1.9, h=0.7, size=16) for t in ("start", "stop")]).arrange(RIGHT, buff=0.55).move_to([-1.85, -0.6, 0])
        self.show(l1, l2)
        for x in a:
            self.show(x, t=0.25)
        self.play(Create(arrow(a[0], a[1])), Create(arrow(a[1], a[2])), run_time=0.4)
        self.say("Each item waits for the item before it on the same line, then runs.")
        for x in b:
            self.show(x, t=0.25)
        self.play(Create(arrow(b[0], b[1])), run_time=0.3)
        self.win("Line 2 has its own chain. Both chains run at the same time.")
        last = mono("remembered: only the LAST task of each line", 17, YELLOW).move_to([0, -2.0, 0])
        self.show(last)
        self.say("A new item for line 1 just hangs on to line 1's last task. When a line is idle, forget it.")

        self.part()
        a = VGroup(*[box(t, BLUE, w=1.9, h=0.7, size=16) for t in ("recipe", "speed", "stop")]).arrange(RIGHT, buff=0.55).move_to([0, 0.5, 0])
        self.show(a)
        self.play(Create(arrow(a[0], a[1])), Create(arrow(a[1], a[2])), run_time=0.4)
        self.recolor(a[0], RED)
        self.say("The recipe fails. Its caller gets the exception. That is its job done.")
        self.warn("If 'speed' simply awaits the recipe, it throws too, and so does everything after it.")
        self.recolor(a[1], GREEN)
        self.recolor(a[2], GREEN)
        self.win("So each item waits for the one before to END, however it ended, and then runs.")

        self.recap([
            "Order per key (line, device, order), not across everything.",
            "Each item waits for the previous item of its key, then runs.",
            "A failure is reported to its own caller and does not stop the chain.",
            "Check-and-store under a lock; forget keys that have nothing left.",
        ])


class M30E5(Deep):
    title = "30 · Exercise 5 · A thousand changes, a few repaints"
    goal = "Tags change on many threads. Only the UI thread may touch the window, and it paints maybe 60 times a second."
    parts = ["The wrong thread", "Too many posts", "One repaint waiting", "Remember"]

    def story(self):
        self.part()
        w = row_box("window", "label: Temp 71.0", PURPLE, w=3.6).move_to([3.4, 0.4, 0])
        p = box("poller thread", BLUE, w=2.8, h=0.8, size=17).move_to([-3.8, 0.4, 0])
        self.show(w, p)
        self.travel(token("Temp 72.5", BLUE, 13), p.get_right(), w.get_left(), t=0.5)
        self.recolor(w, RED)
        self.warn("A window belongs to ONE thread. Changing it from another: an exception, or random glitches.")
        self.say("The way in is to POST the change to the UI thread, which runs it when it is free.")

        self.part()
        ui = row_box("UI thread queue", "", PURPLE, w=6.0).move_to([2.2, 0.4, 0])
        self.show(ui)
        posts = VGroup(*[token("paint", ORANGE, 11) for _ in range(9)]).arrange(RIGHT, buff=0.08).move_to(ui)
        self.play(LaggedStart(*[FadeIn(x, shift=LEFT) for x in posts], lag_ratio=0.15), run_time=1.2)
        self.warn("200 tags x 10 changes a second = 2,000 posts a second. The queue only grows. The window freezes.")

        self.part()
        pend = self.table = row_box("pending (latest wins)", "Temp 72.5  Speed 120", YELLOW, w=4.6).move_to([-3.4, 0.6, 0])
        flag = mono("repaint waiting: no", 18, FG).move_to([-3.4, -1.0, 0])
        ui = row_box("UI thread", "", PURPLE, w=3.2).move_to([3.8, 0.6, 0])
        self.show(pend, flag, ui)
        self.say("Each change only overwrites its tag in 'pending'. A newer value replaces an older one.")
        swap_text(self, flag, "repaint waiting: YES", GREEN, 18)
        self.travel(token("one repaint", GREEN, 13), pend.get_right(), ui.get_left(), t=0.5, fade=False)
        self.say("The first change posts ONE repaint. The next 999 see 'waiting: yes' and post nothing.")
        swap_text(self, pend.sub, "Temp 73.9  Speed 121", YELLOW, 15)
        self.say("When the UI thread gets to it, the repaint takes everything pending, and clears the flag.")
        swap_text(self, flag, "repaint waiting: no", FG, 18)
        self.win("A thousand changes became one repaint with the latest values. The window stays responsive.")
        self.say("Clear the flag BEFORE painting: a value arriving during the paint then posts the next one.")

        self.recap([
            "Never touch a window from a worker thread: post to the UI thread.",
            "Keep the latest value per tag; newer replaces older.",
            "At most ONE repaint waiting; it takes everything that piled up.",
            "Never call Post or the repaint while holding the lock.",
        ])


class M30E6(Deep):
    title = "30 · Exercise 6 · Two locks, no deadlock"
    goal = "Moving stock locks both bins. The forklift moves 1 to 2 while the WMS moves 2 to 1."
    parts = ["The circle", "One order for everybody", "Never wait for ever", "Remember"]

    def bins(self):
        b1 = row_box("bin 1", "lock", BLUE, w=2.6).move_to([-2.6, 0.2, 0])
        b2 = row_box("bin 2", "lock", GREEN, w=2.6).move_to([2.6, 0.2, 0])
        return b1, b2

    def story(self):
        self.part()
        b1, b2 = self.bins()
        f = box("forklift", ORANGE, w=2.2, h=0.7, size=17).move_to([-5.4, -1.6, 0])
        w = box("WMS", PURPLE, w=2.2, h=0.7, size=17).move_to([5.4, -1.6, 0])
        self.show(b1, b2, f, w)
        self.play(Create(arrow(f, b1, ORANGE, "holds")), Create(arrow(w, b2, PURPLE, "holds")), run_time=0.5)
        self.say("The forklift locks bin 1. At the same moment the WMS locks bin 2.")
        a1 = DashedLine(f.get_top(), b2.get_bottom(), color=ORANGE)
        a2 = DashedLine(w.get_top(), b1.get_bottom(), color=PURPLE)
        self.play(Create(a1), Create(a2), run_time=0.5)
        self.warn("Each now waits for the lock the other holds. Both wait for ever. That is a deadlock.")

        self.part()
        b1, b2 = self.bins()
        rule = mono("rule: lower bin id first", 20, YELLOW).move_to([0, 1.6, 0])
        self.show(b1, b2, rule)
        self.say("Agree one order for everybody: lock the bin with the lower id first.")
        f = box("forklift: 1 then 2", ORANGE, w=3.4, h=0.7, size=16).move_to([-3.2, -1.7, 0])
        w = box("WMS: 1 then 2", PURPLE, w=3.4, h=0.7, size=16).move_to([3.2, -1.7, 0])
        self.show(f, w)
        self.say("Both start with bin 1. One gets it; the other waits, holding nothing.")
        self.win("Nobody can hold bin 2 while waiting for bin 1, so the circle cannot form.")

        self.part()
        b1, b2 = self.bins()
        self.show(b1, b2)
        stuck = mono("a report job holds bin 2 for 10 minutes", 18, RED).move_to([0, -1.4, 0])
        self.show(stuck)
        self.say("Something holds a lock far too long. Waiting for it for ever hangs the forklift terminal.")
        self.say("So take each lock with a time limit. Not in time: release what you hold, report 'timed out'.")
        self.win("A timeout is an alarm that tells you which lock is stuck, instead of a frozen screen.")

        self.recap([
            "Two locks taken in opposite orders can wait for each other for ever.",
            "One global order (lowest id first) makes the circle impossible.",
            "Take locks with a timeout; on timeout, release and report.",
            "Release in finally, only what you actually took.",
        ])


class M30E7(Deep):
    title = "30 · Exercise 7 · Restart what crashes, stop everything on time"
    goal = "One service, four loops. One crashes. Then Windows says stop."
    parts = ["A loop crashes", "Restart, slower each time", "Stop all, with a deadline", "Remember"]

    def loops(self):
        names = [("press-1", BLUE), ("press-2", BLUE), ("sender", TEAL), ("health", GREEN)]
        return VGroup(*[box(n, c, w=2.4, h=0.65, size=17) for n, c in names]).arrange(DOWN, buff=0.22).move_to([-3.6, 0.0, 0])

    def story(self):
        self.part()
        ls = self.loops()
        sup = row_box("supervisor", "", YELLOW, w=3.0).move_to([3.0, 0.0, 0])
        self.show(ls, sup)
        self.play(*[Create(arrow(sup, x)) for x in ls], run_time=0.5)
        self.say("The supervisor started every loop and keeps an eye on each.")
        self.recolor(ls[0], RED)
        self.say("press-1's socket closes. The loop throws.")
        self.win("Only press-1 is affected. The other three keep running.")

        self.part()
        lanes = Lanes(["press-1"], 64, x0=-4.0, x1=6.2, top=0.6, gap=1.0)
        self.show(lanes)
        t = 0
        for wait in (1, 2, 4, 8, 16, 30):
            self.grow(lanes.bar(0, t, t + 0.6, "", RED), t=0.15)
            t += 0.6
            w = lanes.bar(0, t, t + wait, f"{wait}s" if wait >= 4 else "", DIM)
            self.grow(w, t=0.2)
            t += wait
        self.say("Restart after 1 s, then 2, 4, 8 ... never more than 30 s. A dead device is not hammered.")
        self.warn("Restarting at once, in a tight loop, writes a million log lines an hour.")

        self.part()
        ls = self.loops()
        stop = box("stop", ORANGE, w=1.6, h=0.7, size=18).move_to([3.0, 1.2, 0])
        self.show(ls, stop)
        self.say("ONE cancellation reaches every loop.")
        for x in ls[:3]:
            self.recolor(x, DIM, t=0.2)
        self.say("Wait for all of them together, but at most a deadline.")
        self.recolor(ls[3], RED)
        bad = mono("health did not stop", 18, RED).next_to(ls[3], RIGHT, buff=0.5)
        self.show(bad)
        self.win("After the deadline, name the loops still running. That line in the log finds the bug.")
        self.say("A stop is not a crash: a loop cancelled because we are stopping is never restarted.")

        self.recap([
            "Each loop is supervised on its own: one crash does not stop the others.",
            "Restart with a growing pause, up to a ceiling.",
            "One token stops everything; ask it before calling anything a crash.",
            "Stop with a deadline, and name the loops that would not stop.",
        ])
