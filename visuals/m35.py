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


class M35E1(Deep):
    title = "35 · Exercise 1 · Call once, early"
    goal = "The order queue length, once a minute, overnight. Normal is 5 to 40, with spikes."
    parts = ["One limit", "A duration and a dead band", "Remember"]

    def chart(self, values, y0=-2.2, h=3.2, x0=-6.0, x1=6.0, top=600):
        n = len(values)

        def pt(i, v):
            return [x0 + i * (x1 - x0) / (n - 1), y0 + min(v, top) / top * h, 0]

        base = Line([x0, y0, 0], [x1, y0, 0], stroke_color=BORDER, stroke_width=2)
        line = VMobject(stroke_color=BLUE, stroke_width=3).set_points_as_corners([pt(i, v) for i, v in enumerate(values)])
        return pt, base, line

    def story(self):
        values = [12, 30, 95, 20, 110, 15, 40, 8, 25, 60, 18, 120, 180, 260, 340, 420, 505, 590, 600]

        self.part()
        pt, base, line = self.chart(values)
        lim = DashedLine(pt(0, 80) + LEFT * 0.0, [6.0, pt(0, 80)[1], 0], color=RED)
        ll = mono("80", 15, RED).next_to(lim, LEFT, buff=0.1)
        self.show(base, lim, ll)
        self.play(Create(line), run_time=1.5)
        for i in [2, 4, 11]:
            self.play(Flash(pt(i, values[i]), color=RED, flash_radius=0.3), run_time=0.3)
        self.warn("Fire above 80, clear below 80: three pages, two of them for normal spikes.")
        self.say("After a week of that, people mute the alert. Then the real one is missed.")

        self.part()
        pt, base, line = self.chart(values)
        fire = DashedLine(pt(0, 80), [6.0, pt(0, 80)[1], 0], color=RED)
        clear = DashedLine(pt(0, 40), [6.0, pt(0, 40)[1], 0], color=GREEN)
        band = Rectangle(width=12, height=pt(0, 80)[1] - pt(0, 40)[1], stroke_width=0, fill_color=YELLOW, fill_opacity=0.12).move_to([0, (pt(0, 80)[1] + pt(0, 40)[1]) / 2, 0])
        labels = VGroup(mono("fire above 80", 14, RED).next_to(fire, UP, buff=0.08).align_to(fire, RIGHT),
                        mono("clear below 40", 14, GREEN).next_to(clear, DOWN, buff=0.08).align_to(clear, RIGHT))
        self.show(base, band, fire, clear, labels)
        self.play(Create(line), run_time=1.5)
        self.say("Above 80 for 3 samples IN A ROW. The spikes last one sample: no page.")
        dots = VGroup(*[Dot(pt(i, values[i]), radius=0.09, color=YELLOW) for i in (11, 12, 13)])
        self.play(FadeIn(dots), run_time=0.4)
        fired = mono("fired 02:03", 16, RED).next_to(pt(13, values[13]), LEFT, buff=0.3)
        self.show(fired)
        self.win("One page, 3 minutes after the queue got stuck, while orders still flow from the buffer.")
        self.say("It clears only below 40, for 3 samples: hovering near 80 cannot make it flap.")

        self.recap([
            "Alert on what the line feels: orders waiting, slow answers, errors.",
            "Require several samples in a row before firing.",
            "Use two limits, like a level switch's dead band: no flapping.",
            "Missing data is not good news: it never clears an alert.",
        ])


class M35E2(Deep):
    title = "35 · Exercise 2 · Look at the slow ones"
    goal = "2,000 requests for the next order. The dashboard shows the average."
    parts = ["The average", "Percentiles", "Break it down", "Remember"]

    def story(self):
        self.part()
        fast = VGroup(*[Rectangle(width=0.05, height=0.25 + (i * 7 % 5) * 0.03, stroke_width=0, fill_color=GREEN, fill_opacity=0.8) for i in range(100)]).arrange(RIGHT, buff=0.02, aligned_edge=DOWN)
        fast.move_to([-1.6, -1.5, 0])
        slow = VGroup(*[Rectangle(width=0.05, height=3.0, stroke_width=0, fill_color=RED, fill_opacity=0.8) for _ in range(2)]).arrange(RIGHT, buff=0.02, aligned_edge=DOWN)
        slow.next_to(fast, RIGHT, buff=0.02, aligned_edge=DOWN)
        self.show(fast)
        self.play(FadeIn(slow), run_time=0.4)
        avg = DashedLine([-4.4, -1.5 + 0.45, 0], [2.0, -1.5 + 0.45, 0], color=YELLOW)
        al = mono("average 142 ms", 16, YELLOW).next_to(avg, RIGHT, buff=0.2)
        self.show(avg, al)
        self.warn("The average is a number nobody experiences: too slow for most, far too fast for the stuck ones.")

        self.part()
        rows = VGroup(
            VGroup(mono("p50", 20, FG), mono("29 ms", 20, GREEN), label("half the requests are faster", 17, DIM)),
            VGroup(mono("p99", 20, FG), mono("8354 ms", 20, RED), label("one in a hundred waits longer", 17, DIM)),
            VGroup(mono("max", 20, FG), mono("9990 ms", 20, RED), label("the worst one", 17, DIM)),
        )
        for i, r in enumerate(rows):
            r[0].move_to([-4.6, 0.8 - i * 0.9, 0])
            r[1].move_to([-2.6, 0.8 - i * 0.9, 0])
            r[2].next_to(r[1], RIGHT, buff=0.6)
            self.play(FadeIn(r, shift=RIGHT * 0.2), run_time=0.4)
            self.wait(0.6)
        self.say("Sort the timings. p99 is the value 99 % of requests stay under.")

        self.part()
        names = ["L1", "L2", "L3", "L4"]
        vals = [44, 44, 44, 9705]
        bars = VGroup()
        for i, (n, v) in enumerate(zip(names, vals)):
            h = 0.3 if v < 100 else 3.0
            b = Rectangle(width=1.2, height=h, stroke_width=0, fill_color=RED if v > 100 else GREEN, fill_opacity=0.7)
            b.move_to([-3.6 + i * 2.4, -1.9 + h / 2, 0])
            t = mono(n, 17, FG).next_to(b, DOWN, buff=0.15)
            v_ = mono(str(v) + " ms", 15, FG).next_to(b, UP, buff=0.1)
            bars.add(VGroup(b, t, v_))
        self.play(LaggedStart(*[FadeIn(b, shift=UP * 0.2) for b in bars], lag_ratio=0.2), run_time=1.0)
        self.say("p99 per line. Three lines are fine. Line 4 carries the whole tail.")
        self.win("Line 4 was added to the configuration on Wednesday. Now there is a lead.")

        self.recap([
            "Averages hide the slow tail. Report p50, p99 and the maximum.",
            "Compute percentiles from all requests, never by averaging percentiles.",
            "Break them down by line, endpoint or server.",
            "The breakdown is what points at the cause.",
        ])


class M35E3(Deep):
    title = "35 · Exercise 3 · Read a hang"
    goal = "02:14. The service is running, using no CPU, and sending nothing. A dump is taken."
    parts = ["Draw the arrows", "A circle", "A chain", "Remember"]

    def nodes(self):
        t1 = row_box("T1 order poller", "holds OrderQueue", ORANGE, w=3.0).move_to([-1.8, 0.4, 0])
        t5 = row_box("T5 line sync", "holds LineCache", ORANGE, w=3.0).move_to([2.6, 0.4, 0])
        t9 = row_box("T9 HTTP request", "", BLUE, w=2.6, h=0.7).move_to([-4.8, -1.9, 0])
        t12 = row_box("T12 HTTP request", "", BLUE, w=2.6, h=0.7).move_to([5.0, -1.9, 0])
        return t1, t5, t9, t12

    def story(self):
        self.part()
        t1, t5, t9, t12 = self.nodes()
        self.show(t1, t5, t9, t12)
        self.say("Each waiting thread gets one arrow: to the thread holding the lock it wants.")
        a1 = Arrow(t9.get_top(), t1.get_left(), buff=0.1, color=DIM)
        l1 = mono("wants OrderQueue", 14, DIM).next_to(a1, LEFT, buff=0.05)
        a2 = Arrow(t12.get_top(), t5.get_right(), buff=0.1, color=DIM)
        l2 = mono("wants LineCache", 14, DIM).next_to(a2, RIGHT, buff=0.05)
        self.play(Create(a1), FadeIn(l1), Create(a2), FadeIn(l2), run_time=0.6)
        self.say("Two HTTP requests wait. That alone is normal: someone holds a lock for a moment.")

        self.part()
        t1, t5, t9, t12 = self.nodes()
        self.show(t1, t5, t9, t12)
        top = CurvedArrow(t1.get_top() + RIGHT * 0.6, t5.get_top() + LEFT * 0.6, angle=-1.0, color=RED)
        bot = CurvedArrow(t5.get_bottom() + LEFT * 0.6, t1.get_bottom() + RIGHT * 0.6, angle=-1.0, color=RED)
        tl = mono("wants LineCache", 14, RED).next_to(top, UP, buff=0.05)
        bl = mono("wants OrderQueue", 14, RED).next_to(bot, DOWN, buff=0.05)
        self.play(Create(top), FadeIn(tl), run_time=0.5)
        self.play(Create(bot), FadeIn(bl), run_time=0.5)
        self.warn("T1 waits for T5, and T5 waits for T1. A circle: neither can ever continue.")
        self.say("Two locks taken in opposite orders. A restart only waits for the timing to line up again.")

        self.part()
        a = row_box("T3 HTTP request", "wants Queue", BLUE, w=2.8).move_to([-4.6, 0.2, 0])
        b = row_box("T1 poller", "holds Queue, wants Db", ORANGE, w=3.0).move_to([-0.6, 0.2, 0])
        c = row_box("T2 report", "holds Db, in SqlCommand", RED, w=3.2).move_to([3.8, 0.2, 0])
        self.show(a, b, c)
        self.play(Create(arrow(a, b)), Create(arrow(b, c)), run_time=0.6)
        self.say("Follow the arrows to the end: a thread that is not waiting for a lock.")
        self.flash(c, RED)
        self.win("The head blocker: a database call without a timeout. Everyone queues behind it.")

        self.recap([
            "Take a dump before the restart: it is the only evidence.",
            "One arrow per waiting thread, to the holder of its lock.",
            "A circle is a deadlock: fix it with one lock order everywhere.",
            "A chain ends at the head blocker: often a call without a timeout.",
        ])


class M35E4(Deep):
    title = "35 · Exercise 4 · Find what only grows"
    goal = "The service's memory climbs all day. Four heap snapshots, an hour apart."
    parts = ["Big is not the problem", "Only growing is", "Who keeps it alive?", "Remember"]

    def bars(self, data, x0=-4.8):
        g = VGroup()
        colors = [BLUE, TEAL, PURPLE, ORANGE]
        for i, (name, series) in enumerate(data):
            for j, v in enumerate(series):
                h = v / 10000 * 3.0
                r = Rectangle(width=0.36, height=max(h, 0.02), stroke_width=0, fill_color=colors[i], fill_opacity=0.75)
                r.move_to([x0 + i * 2.9 + j * 0.42, -2.0 + h / 2, 0])
                g.add(r)
            g.add(mono(name, 14, FG).move_to([x0 + i * 2.9 + 0.63, -2.35, 0]))
        return g

    def story(self):
        data = [("Byte[]", [9800, 9900, 9700, 9850]), ("String", [410, 395, 420, 405]),
                ("LineCacheEntry", [120, 180, 175, 240]), ("TagChangedHandler", [2100, 4300, 6400, 8600])]

        self.part()
        one = self.bars([(n, [s[0]]) for n, s in data])
        self.show(one)
        self.say("One snapshot at 08:00: Byte[] is by far the biggest. Buffers are big by design.")
        self.warn("Hunting the biggest type wastes the day.")

        self.part()
        four = self.bars(data)
        self.play(FadeIn(four), run_time=0.8)
        self.say("Four snapshots, an hour apart. Look for what grows EVERY time.")
        notes = VGroup(mono("steady", 15, DIM).move_to([-4.2, 1.3, 0]), mono("steady", 15, DIM).move_to([-1.3, -1.4, 0]),
                       mono("up, down, up", 15, DIM).move_to([1.6, -1.2, 0]), mono("only grows", 16, RED).move_to([4.5, 1.0, 0]))
        self.play(LaggedStart(*[FadeIn(n) for n in notes], lag_ratio=0.3), run_time=1.0)
        self.win("TagChangedHandler: +2.2 MB per hour, every hour. That is the leak.")

        self.part()
        plc = row_box("PLC connection", "TagChanged event", ORANGE, w=3.0).move_to([-4.0, 0.2, 0])
        hs = VGroup(*[box("handler", RED, w=1.4, h=0.45, size=14) for _ in range(6)]).arrange(DOWN, buff=0.08).move_to([0.4, 0.2, 0])
        self.show(plc)
        self.say("Who keeps them alive? (gcroot in the dump.) The PLC connection's event.")
        code = mono("plc.TagChanged += OnTagChanged;   // on every reconnect", 15, YELLOW).move_to([0, -2.0, 0])
        self.show(code)
        for h in hs:
            self.play(FadeIn(h, shift=LEFT * 0.2), Create(arrow(plc, h, color=DIM)), run_time=0.25)
        self.warn("Subscribed on every reconnect, never unsubscribed. The publisher holds them all, forever.")

        self.recap([
            "One snapshot shows what is big. A series shows what grows.",
            "A leak grows every time, under steady load.",
            "Then ask who holds the objects: often an event or a static cache.",
            "Every += needs its -=.",
        ])


class M35E5(Deep):
    title = "35 · Exercise 5 · What changed, and which change"
    goal = "It worked on Tuesday evening. It hung on Thursday at 02:14."
    parts = ["Everything that changed", "Halve it", "Remember"]

    def story(self):
        self.part()
        axis = Line([-6, 0, 0], [6, 0, 0], stroke_color=BORDER, stroke_width=2)
        good = VGroup(Dot([-5.2, 0, 0], color=GREEN), mono("Tue 20:00 worked", 14, GREEN).move_to([-5.2, -0.4, 0]))
        bad = VGroup(Dot([5.2, 0, 0], color=RED), mono("Thu 02:14 hung", 14, RED).move_to([5.2, -0.4, 0]))
        self.show(axis, good, bad)
        changes = [(-3.0, "line 4 added\nto LineCache"), (-0.6, "Windows updates\nMES-01"), (3.4, "PLC firmware\nline 2")]
        for x, t in changes:
            d = Dot([x, 0, 0], color=YELLOW)
            l = Text(t, font=MONO, font_size=14, color=YELLOW, line_spacing=0.8).move_to([x, 0.75, 0])
            self.play(FadeIn(d), FadeIn(l), run_time=0.35)
        self.say("List every change in the window: releases, config, updates, firmware, data.")
        self.say("Most incidents start with a change. Often not your code.")

        self.part()
        n = 64
        cells_ = VGroup(*[Square(side_length=0.17, stroke_width=0.5, stroke_color=BORDER, fill_color=DIM, fill_opacity=0.3) for _ in range(n)]).arrange(RIGHT, buff=0.015).move_to([0, 0.6, 0])
        cells_[0].set_fill(GREEN, 0.9)
        cells_[-1].set_fill(RED, 0.9)
        self.show(cells_)
        lab = mono("64 commits in release 4.2: first known good, last known bad", 15, DIM).next_to(cells_, UP, buff=0.3)
        self.show(lab)
        good, bad, target, test = 0, n - 1, 41, 0
        counter = mono("tests: 0", 18, YELLOW).move_to([0, -0.6, 0])
        self.show(counter)
        while bad - good > 1:
            mid = good + (bad - good) // 2
            test += 1
            isbad = mid >= target
            self.play(cells_[mid].animate.set_fill(RED if isbad else GREEN, 0.9),
                      Transform(counter, mono("tests: " + str(test), 18, YELLOW).move_to(counter)), run_time=0.35)
            if isbad:
                for k in range(mid + 1, bad):
                    cells_[k].set_fill(RED, 0.35)
                bad = mid
            else:
                for k in range(good + 1, mid):
                    cells_[k].set_fill(GREEN, 0.35)
                good = mid
            self.wait(0.3)
        self.play(Indicate(cells_[bad], color=RED, scale_factor=1.6), run_time=0.6)
        self.win("Commit 41, in 6 test runs. One at a time would have taken 41.")

        self.recap([
            "Ask \"what changed?\" first, and look beyond your own releases.",
            "Know the last good and the first bad moment.",
            "Bisect: test the middle, keep the half still in doubt.",
            "Each test can be a deploy to a test rig: the count matters.",
        ])


class M35E6(Deep):
    title = "35 · Exercise 6 · One true story from many logs"
    goal = "The review needs the timeline. The logs come from MES-01 and LINE-PC-4."
    parts = ["Clocks that disagree", "Correct, merge, sort", "Blameless", "Remember"]

    def story(self):
        self.part()
        rows = VGroup(
            mono("02:00:09  [LINE-PC-4]  order 8812 requested by line 4", 16, YELLOW),
            mono("02:00:14  [MES-01]     order 8812 created", 16, FG),
        ).arrange(DOWN, buff=0.25, aligned_edge=LEFT).move_to([0, 0.5, 0])
        self.show(rows)
        self.warn("The line asked for the order 5 seconds before it existed?")
        note = mono("LINE-PC-4 lost its time sync: 11 s behind (module 31)", 16, ORANGE).move_to([0, -1.0, 0])
        self.show(note)
        self.say("Sorting by the servers' own clocks invents a bug that does not exist.")

        self.part()
        a = mono("02:00:09 + 11 s = 02:00:20", 17, GREEN).move_to([0, 1.2, 0])
        self.show(a)
        rows = VGroup(
            mono("T+00:00:00.000 [MES-01]    order 8812 created", 16, FG),
            mono("T+00:00:01.000 [MES-01]    T5 takes LineCache, then OrderQueue", 16, FG),
            mono("T+00:00:01.000 [MES-01]    T1 takes OrderQueue, then LineCache", 16, RED),
            mono("T+00:00:06.000 [LINE-PC-4] order 8812 requested by line 4", 16, FG),
            mono("T+00:13:47.000 [MES-01]    queue length alert fired", 16, YELLOW),
            mono("T+00:24:46.000 [MES-01]    dump collected, service restarted", 16, FG),
        ).arrange(DOWN, buff=0.18, aligned_edge=LEFT).move_to([0, -0.9, 0])
        self.say("Correct each server's clock, keep one incident's lines, sort, and time from the start.")
        for r in rows:
            self.play(FadeIn(r, shift=RIGHT * 0.2), run_time=0.3)
        self.win("Now the order of events is real, and the two opposite lock orders stand out.")

        self.part()
        left = VGroup(label("not this", 18, RED), mono("Anna's config change broke it", 16, FG)).arrange(DOWN, buff=0.2).move_to([-3.4, 0.4, 0])
        right = VGroup(label("this", 18, GREEN), mono("adding a line could start T5 first;", 16, FG),
                       mono("two lock orders were possible", 16, FG)).arrange(DOWN, buff=0.2).move_to([3.0, 0.4, 0])
        self.show(left, right)
        acts = mono("actions: one lock order · DB timeout · fix leak · dump step in runbook", 15, YELLOW).move_to([0, -1.5, 0])
        self.show(acts)
        self.say("Blameless: describe what the system allowed, then fix the system. Each action gets an owner.")

        self.recap([
            "Logs only tell the truth with corrected clocks.",
            "Correlation ids pick one incident's lines out of thousands.",
            "Write the timeline from evidence, not memory.",
            "The review is about the system, and ends in owned actions.",
        ])
