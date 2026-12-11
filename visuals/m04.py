from lib import *


class M04E1(Ex):
    title = "04 · Exercise 1 · RunAllAsync"
    goal = "Start every job first, then wait for all of them together."

    def story(self):
        ln = Lanes(["job A", "job B", "job C"], total=10, top=1.3)
        self.show(ln)
        t1 = label("One at a time: await inside the loop", 18, RED).move_to([1.3, -1.5, 0])
        self.show(t1, t=0.3)
        seq = [ln.bar(0, 0, 3, "3 s", RED), ln.bar(1, 3, 6, "3 s", RED), ln.bar(2, 6, 9, "3 s", RED)]
        for b in seq: self.grow(b, t=0.5)
        self.warn("Each job waits for the one before it. Total: 9 seconds.")
        self.hide(*seq, t1)
        t2 = label("All at once: start them, then await Task.WhenAll", 18, GREEN).move_to([1.3, -1.5, 0])
        self.show(t2, t=0.3)
        par = [ln.bar(0, 0, 3, "3 s", GREEN), ln.bar(1, 0, 2, "2 s", GREEN), ln.bar(2, 0, 3, "3 s", GREEN)]
        self.grow(*par, t=0.9)
        m = ln.mark(3, "all done")
        self.show(m)
        self.say("The waiting overlaps. Total: as long as the slowest job, 3 seconds.")
        self.win("Results come back in the order of the jobs, not the order they finished.")


class M04E2(Ex):
    title = "04 · Exercise 2 · WithTimeoutAsync"
    goal = "Stop waiting after a deadline, and tell the slow work to stop too."

    def story(self):
        ln = Lanes(["operation", "you (waiting)"], total=10, top=0.9, gap=1.0)
        self.show(ln)
        dl = ln.mark(6, "deadline")
        self.show(dl)
        a = ln.bar(0, 0, 4, "finishes at 4 s", GREEN); b = ln.bar(1, 0, 4, "got the result", GREEN)
        self.grow(a, b, t=0.8)
        self.win("Fast enough: return the result.", wait=1.0)
        self.hide(a, b)
        a = ln.bar(0, 0, 6, "still running...", ORANGE); b = ln.bar(1, 0, 6, "waiting", BLUE)
        self.grow(a, b, t=0.9)
        boom = label("TimeoutException", 20, RED).move_to([ln.x(8.1), 0.9 - 1.0, 0])
        self.show(boom)
        self.say("WaitAsync(timeout) stops YOUR wait. The operation itself keeps running.", color=ORANGE)
        c = label("cts.Cancel()", 20, YELLOW).move_to([ln.x(8.1), 0.9, 0])
        cross = Cross(a, stroke_color=RED, stroke_width=4, scale_factor=0.6)
        self.show(c)
        self.play(Create(cross), run_time=0.4)
        self.win("Cancel the token you gave it, so the abandoned work stops as well.")


class M04E3(Ex):
    title = "04 · Exercise 3 · RetryAsync"
    goal = "Try again after a failure, but give up after N attempts, and never retry a cancel."

    def story(self):
        ln = Lanes(["attempts"], total=10, top=0.8)
        self.show(ln)
        a1 = ln.bar(0, 0.3, 2.3, "1  ✗", RED); a2 = ln.bar(0, 2.8, 4.8, "2  ✗", RED); a3 = ln.bar(0, 5.3, 7.3, "3  ✓", GREEN)
        self.grow(a1); self.say("Attempt 1 throws. Catch it and loop.", wait=1.0)
        self.grow(a2); self.say("Attempt 2 throws. Loop again.", wait=1.0)
        self.grow(a3); self.win("Attempt 3 succeeds: return its value.", wait=1.0)
        code = CodeBlock("""
catch (Exception ex) when (ex is not OperationCanceledException
                           && attempt < maxAttempts)
{
    // swallow and try again
}""", size=17).move_to([0, -1.35, 0])
        self.show(code)
        self.focus(code, 0, 1)
        self.say("`when` decides whether this catch applies. If not, the exception keeps going up.")
        self.say("On the last attempt the filter is false, so the last error reaches the caller.", color=ORANGE)
        self.win("Cancellation means \"stop\", so it is never retried.")


class M04E4(Deep):
    title = "04 · Exercise 4 · MapConcurrentAsync"
    goal = "Run many things at once, but never more than a set number at the same time."
    parts = ["Two extremes", "The idea: permits", "Watch it run", "Remember"]

    def story(self):
        self.part()
        ln = Lanes([f"job {i}" for i in range(1, 7)], total=10, x0=-4.4, x1=2.0, top=1.45, gap=0.56, size=15)
        srv = box("the server", BLUE, w=3.0, size=18, sub="comfortable with 2 at once").move_to([4.6, 0.2, 0])
        self.show(ln, srv)
        seq = [ln.bar(i, i * 1.6, i * 1.6 + 1.5, "", ORANGE) for i in range(6)]
        for b in seq:
            self.grow(b, t=0.22)
        self.warn("One at a time is gentle on the server, but six jobs take six times as long.")
        self.hide(*seq)
        par = [ln.bar(i, 0, 1.5, "", RED) for i in range(6)]
        self.grow(*par, t=0.6)
        self.recolor(srv, RED)
        over = label("6 at once: overloaded", 16, RED).next_to(srv, DOWN, buff=0.2)
        self.show(over, t=0.3)
        self.warn("All at once is fast for you and a flood for the server: timeouts, errors, bans.")
        self.say("We want the middle: several at once, with an upper limit.")

        self.part()
        jobs = VGroup(*[box(f"job {i}", BLUE, w=1.3, h=0.56, size=15) for i in range(1, 5)]).arrange(DOWN, buff=0.16).move_to([-5.4, -0.3, 0])
        gate = box("gate", PURPLE, w=1.7, h=2.5, size=18).move_to([-1.9, -0.3, 0])
        permits = VGroup(token("permit", YELLOW, 13), token("permit", YELLOW, 13)).arrange(RIGHT, buff=0.15).move_to([-1.9, -2.3, 0])
        work = RoundedRectangle(corner_radius=0.14, width=5.2, height=2.5, stroke_color=BORDER, stroke_width=2).move_to([3.3, -0.3, 0])
        wl = label("running", 15, DIM).next_to(work, UP, buff=0.1)
        self.show(jobs, gate, permits, work, wl)
        slots = [[2.0, 0.0, 0], [4.6, 0.0, 0]]
        for i in range(2):
            self.play(jobs[i].animate.move_to(slots[i]), permits[i].animate.move_to([slots[i][0], -0.7, 0]), run_time=0.6)
        self.say("A job must take a permit before it may start. Two permits, so two jobs run.")
        self.play(jobs[2].animate.move_to([-3.7, -0.3, 0]), run_time=0.4)
        self.recolor(gate, RED)
        self.say("Job 3 arrives. No permit is free, so it waits at the gate. Waiting uses no thread.", color=ORANGE)
        done = label("done", 14, GREEN).next_to(jobs[0], UP, buff=0.08)
        self.show(done, t=0.25)
        self.play(FadeOut(jobs[0]), FadeOut(done), permits[0].animate.move_to([-1.9, -2.3, 0]), run_time=0.5)
        self.recolor(gate, PURPLE)
        self.play(jobs[2].animate.move_to(slots[0]), permits[0].animate.move_to([slots[0][0], -0.7, 0]), run_time=0.6)
        self.say("A finished job hands its permit back, and the next one in line goes in.")

        self.part()
        ln = Lanes([f"job {i}" for i in range(1, 6)], total=8, x0=-4.2, x1=5.6, top=1.3, gap=0.62, size=15)
        self.show(ln)
        plan = [(0, 0, 3), (1, 0, 2), (2, 2, 5), (3, 3, 6), (4, 5, 7)]
        waits = [ln.bar(l, 0, s, "waits", BORDER, 13) for l, s, e in plan if s > 0]
        self.play(*[FadeIn(w) for w in waits], run_time=0.4)
        for l, s, e in plan:
            self.grow(ln.bar(l, s, e, "runs", GREEN, 13), t=0.35)
        self.say("Limit 2. Grey means waiting for a permit, green means running.")
        scan = DashedLine([ln.x(0.3), 1.7, 0], [ln.x(0.3), -1.6, 0], color=YELLOW, stroke_width=2.5)
        cnt = mono("pick any moment: at most 2 green bars", 17, YELLOW).move_to([0.7, -2.2, 0])
        self.show(scan, cnt, t=0.3)
        self.play(scan.animate.shift(RIGHT * (ln.x(6.8) - ln.x(0.3))), run_time=3.0, rate_func=linear)
        self.win("Five jobs finish in 7 seconds instead of 13, and the server never sees more than 2.")

        self.recap([
            "Unlimited concurrency works in the demo and fails with real data.",
            "A semaphore counts free permits. Take one to start, give it back when done.",
            "Give it back in a finally block, or one failure shrinks the limit for good.",
            "Start every job, let each wait for its permit, then await them all together.",
            "The results keep the order of the inputs, whatever order the jobs finish in.",
        ])


class M04E5(Deep):
    title = "04 · Exercise 5 · ReadAllPagesAsync"
    goal = "A lazy stream: fetch the next page only when the reader actually needs it."
    parts = ["The problem", "The idea: pull, don't push", "Watch it run", "Remember"]

    def story(self):
        self.part()
        srv = box("server", ORANGE, w=2.2, size=18, sub="1000 pages").move_to([-5.0, 0.1, 0])
        mem = RoundedRectangle(corner_radius=0.14, width=5.4, height=2.9, stroke_color=BORDER, stroke_width=2).move_to([0.2, -0.2, 0])
        ml = label("your memory", 15, DIM).next_to(mem, UP, buff=0.1)
        you = box("your code", GREEN, w=2.4, size=18, sub="wants the first 5 items").move_to([5.0, 0.1, 0])
        self.show(srv, mem, ml, you)
        pages = VGroup(*[cell(f"p{i}", ORANGE, 14, w=0.7, h=0.42) for i in range(1, 25)]).arrange_in_grid(4, 6, buff=0.1).move_to(mem)
        self.play(LaggedStart(*[FadeIn(p, shift=RIGHT * 0.3) for p in pages], lag_ratio=0.06), run_time=2.2)
        self.warn("Load everything first: a thousand requests and a full memory, before you see one item.")
        self.say("And the reader only wanted five items. Almost all of that work was wasted.", color=ORANGE)

        self.part()
        srv = box("server", ORANGE, w=2.0, size=18).move_to([-5.2, 0.0, 0])
        gen = box("the stream", PURPLE, w=3.0, h=1.5, size=18, sub="paused between items").move_to([-0.6, 0.0, 0])
        rd = box("reader", GREEN, w=2.4, size=18, sub="await foreach").move_to([4.6, 0.0, 0])
        self.show(srv, gen, rd)
        ask = arrow(rd.get_left() + UP * 0.25, gen.get_right() + UP * 0.25, YELLOW, text="next, please")
        self.show(ask, t=0.3)
        self.say("The READER is in charge. It asks for one item at a time.")
        give = arrow(gen.get_right() + DOWN * 0.25, rd.get_left() + DOWN * 0.25, GREEN)
        self.travel(token("item 1", GREEN, 13), gen, rd, t=0.6)
        self.show(give, t=0.2)
        self.say("The stream does just enough work to produce that item, then pauses until asked again.")
        self.say("Stop asking, and nothing more is fetched. That is what 'lazy' means.", color=GREEN)

        self.part()
        srv = box("server", ORANGE, w=1.8, size=17).move_to([-5.5, 0.9, 0])
        gen = box("the stream", PURPLE, w=2.6, size=17).move_to([-1.6, 0.9, 0])
        rd = box("reader", GREEN, w=1.8, size=17).move_to([4.9, 0.9, 0])
        buf = cells(["", "", ""], BLUE, 16, w=0.8).move_to([-1.6, -0.6, 0])
        bl = label("current page (3 items)", 14, DIM).next_to(buf, DOWN, buff=0.12)
        calls = mono("requests to the server: 0", 17, YELLOW).move_to([3.6, -1.9, 0])
        self.show(srv, gen, rd, buf, bl, calls)

        def setcalls(n):
            new = mono(f"requests to the server: {n}", 17, YELLOW).move_to(calls)
            self.play(Transform(calls, new), run_time=0.2)

        def page(n, names):
            self.travel(token(f"page {n}?", YELLOW, 12), gen, srv, t=0.35)
            self.travel(token(f"page {n}", ORANGE, 12), srv, gen, t=0.35)
            new = cells(names, BLUE, 16, w=0.8).move_to(buf)
            self.play(Transform(buf, new), run_time=0.25)
            setcalls(n)

        self.travel(token("next?", YELLOW, 12), rd, gen, t=0.35)
        page(1, ["a", "b", "c"])
        self.say("First request for an item: the stream has nothing yet, so it fetches page 1.")
        for i, nm in enumerate(["a", "b", "c"]):
            t = token(nm, GREEN, 13).move_to(buf[i])
            self.play(t.animate.move_to(rd), run_time=0.3)
            self.remove(t)
        self.say("Items a, b and c come straight from the page in memory. No requests needed.")
        self.travel(token("next?", YELLOW, 12), rd, gen, t=0.35)
        page(2, ["d", "e", "f"])
        self.say("Only when the page is used up does the stream fetch the next one.")
        stop = label("reader has enough and stops", 16, GREEN).move_to([4.2, -0.4, 0])
        self.show(stop, t=0.3)
        self.win("Pages 3 to 1000 are never requested.")

        self.recap([
            "A stream produces items one at a time, on demand.",
            "The consumer pulls. The producer runs only between two pulls.",
            "'yield return' hands over one item and pauses the method right there.",
            "An empty page means the data is finished: end the stream.",
            "Memory holds one page, never the whole data set.",
        ])


class M04E6(Ex):
    title = "04 · Exercise 6 · FirstSuccessfulAsync"
    goal = "Take the first task that SUCCEEDS. Failures on the way are skipped."

    def story(self):
        ln = Lanes(["mirror A", "mirror B", "mirror C"], total=10, top=1.2)
        self.show(ln)
        a = ln.bar(0, 0, 2, "✗ error", RED); b = ln.bar(1, 0, 5, "✓ result", GREEN); c = ln.bar(2, 0, 8, "still going", BORDER)
        self.grow(a, b, c, t=1.0)
        m1 = ln.mark(2, "WhenAny #1", RED)
        self.show(m1)
        self.say("Task.WhenAny returns the first task to FINISH. Here that one failed.")
        self.say("Remember its error, remove it from the list, and wait again.", color=ORANGE)
        m2 = ln.mark(5, "WhenAny #2", GREEN)
        self.show(m2)
        self.win("This one completed successfully: return its result right away.")
        self.say("If every task fails: throw one AggregateException holding all the errors.", color=ORANGE)
