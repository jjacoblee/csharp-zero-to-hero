from lib import *


class M14E1(Ex):
    title = "14 · Exercise 1 · HeartbeatService"
    goal = "Do something every N seconds, forever, until the app shuts down."

    def story(self):
        ln = Lanes(["timer ticks", "BeatAsync"], total=10, x0=-3.2, top=1.3, gap=0.9)
        self.show(ln)
        ticks = VGroup(*[Dot([ln.x(t), ln.top, 0], radius=0.1, color=YELLOW) for t in (1.5, 3.5, 5.5, 7.5)])
        b1 = ln.bar(1, 1.5, 2.3, "ok", GREEN); b2 = ln.bar(1, 3.5, 4.3, "throws", RED); b3 = ln.bar(1, 5.5, 6.3, "ok", GREEN)
        self.play(FadeIn(ticks[0], scale=2), run_time=0.25); self.grow(b1, t=0.3)
        self.play(FadeIn(ticks[1], scale=2), run_time=0.25); self.grow(b2, t=0.3)
        self.warn("One failure must not kill the loop. Catch it, log it, wait for the next tick.")
        self.play(FadeIn(ticks[2], scale=2), run_time=0.25); self.grow(b3, t=0.3)
        code = CodeBlock("""
using var timer = new PeriodicTimer(interval, clock);
while (await timer.WaitForNextTickAsync(stoppingToken))
{
    try { await sink.BeatAsync(clock.GetUtcNow(), stoppingToken); }
    catch (Exception ex) when (ex is not OperationCanceledException) { ... }
}""", size=13).move_to([0, -1.45, 0])
        self.show(code)
        stop = ln.mark(8.4, "app stopping", RED)
        self.show(stop)
        self.win("Cancellation ends the wait. Catch OperationCanceledException outside the loop and return.")


class M14E2(Deep):
    title = "14 · Exercise 2 · BackgroundQueue"
    goal = "A waiting line between fast producers and a slower worker, with a maximum length."
    parts = ["Why a queue", "The danger of 'unlimited'", "Backpressure", "Remember"]

    def story(self):
        self.part()
        user = box("web request", BLUE, w=2.4, size=17, sub="must answer fast").move_to([-5.0, 0.3, 0])
        q = VGroup(*[RoundedRectangle(corner_radius=0.08, width=0.7, height=0.7, stroke_color=BORDER, stroke_width=2) for _ in range(5)]).arrange(RIGHT, buff=0.1).move_to([0, 0.3, 0])
        ql = label("queue", 15, DIM).next_to(q, UP, buff=0.12)
        worker = box("worker", GREEN, w=2.2, size=17, sub="slow job: 5 s each").move_to([5.0, 0.3, 0])
        self.show(user, q, ql, worker, arrow(user, q), arrow(q, worker))
        self.say("Sending an email or resizing an image takes seconds. The user should not wait for it.")
        t = token("job", ORANGE, 12)
        self.travel(t, user, q[0], t=0.4, fade=False)
        ok = label("'accepted'  (20 ms)", 15, GREEN).next_to(user, DOWN, buff=0.25)
        self.show(ok, t=0.3)
        self.say("So the request only drops a note into a queue and answers immediately.")
        self.play(t.animate.move_to(q[4]), run_time=0.5)
        self.play(t.animate.move_to(worker), run_time=0.4)
        self.play(FadeOut(t), run_time=0.2)
        self.win("A background worker picks the notes up one by one and does the slow part.")

        self.part()
        prod = box("producers", BLUE, w=2.2, size=17, sub="10 jobs / second").move_to([-5.2, 0.6, 0])
        worker = box("worker", GREEN, w=2.0, size=17, sub="2 jobs / second").move_to([5.2, 0.6, 0])
        self.show(prod, worker)
        pile = VGroup(*[cell("", ORANGE, 12, w=0.36, h=0.36) for _ in range(60)]).arrange_in_grid(5, 12, buff=0.06).move_to([0, 0.3, 0])
        self.play(LaggedStart(*[FadeIn(p) for p in pile], lag_ratio=0.04), run_time=2.4)
        self.say("If jobs arrive faster than they are done, the line grows. And grows.")
        mem = label("memory in use: growing without limit", 17, RED).move_to([0, -1.7, 0])
        self.show(mem, t=0.3)
        self.warn("An unlimited queue hides the overload until the process runs out of memory and dies.")
        self.say("And then every waiting job is lost at once.", color=RED)

        self.part()
        prod = box("producer", BLUE, w=2.2, size=17).move_to([-5.2, 0.3, 0])
        slots = VGroup(*[RoundedRectangle(corner_radius=0.08, width=0.8, height=0.8, stroke_color=BORDER, stroke_width=2) for _ in range(3)]).arrange(RIGHT, buff=0.12).move_to([0, 0.3, 0])
        sl = label("room for 3", 15, DIM).next_to(slots, UP, buff=0.12)
        worker = box("worker", GREEN, w=2.0, size=17).move_to([5.2, 0.3, 0])
        self.show(prod, slots, sl, worker)
        toks = []
        for i in range(3):
            t = token(f"job {i + 1}", ORANGE, 11)
            self.travel(t, prod, slots[2 - i], t=0.35, fade=False)
            toks.append(t)
        self.say("Give the queue a fixed size. Three jobs fit.")
        t4 = token("job 4", RED, 11)
        self.travel(t4, prod, prod.get_right() + RIGHT * 0.9, t=0.3, fade=False)
        self.say("Job 4 finds it full. Its producer has to WAIT until there is room.", color=ORANGE)
        self.play(toks[0].animate.move_to(worker), run_time=0.4)
        self.play(FadeOut(toks[0]), toks[1].animate.move_to(slots[2]), toks[2].animate.move_to(slots[1]), run_time=0.4)
        self.play(t4.animate.move_to(slots[0]), run_time=0.4)
        self.play(t4[0].animate.set_fill(ORANGE), run_time=0.2)
        self.say("The worker takes one out, a place frees up, and the waiting producer continues.")
        self.win("The slow end sets the pace for the fast end. That is backpressure.")

        self.recap([
            "A queue lets a request answer now while slow work happens later.",
            "It also smooths out bursts: the worker keeps a steady pace.",
            "Always give a queue a maximum size.",
            "Full queue: make producers wait (or reject), never grow silently.",
            "A queue in memory is lost on restart. Work that must survive needs a durable queue.",
        ])


class M14E3(Ex):
    title = "14 · Exercise 3 · QueueWorker"
    goal = "Process queued jobs one by one, each with fresh scoped services."

    def story(self):
        w = box("QueueWorker", BLUE, w=2.8, size=17, sub="singleton, lives forever").move_to([-4.4, 0.6, 0])
        self.show(w)
        self.say("The worker lives as long as the app. A DbContext must NOT live that long.")
        xs = [-0.8, 2.2, 5.0]
        cols = [GREEN, RED, GREEN]
        texts = ["job 1 ✓", "job 2 throws", "job 3 ✓"]
        for i, (x, col, tx) in enumerate(zip(xs, cols, texts)):
            sc = RoundedRectangle(corner_radius=0.15, width=2.5, height=1.9, stroke_color=PURPLE, stroke_width=2.5, fill_color=PURPLE, fill_opacity=0.06).move_to([x, 0.6, 0])
            st = label("new scope", 13, PURPLE).move_to(sc.get_top() + DOWN * 0.22)
            job = token(tx, col, 13).move_to([x, 0.75, 0]); svc = mono("DbContext", 12, DIM).move_to([x, 0.15, 0])
            self.play(Create(sc), FadeIn(st), FadeIn(job), FadeIn(svc), run_time=0.45)
            if i == 1:
                self.warn("A failing job is logged. The loop carries on with the next one.", wait=1.2)
            self.play(sc.animate.set_stroke(opacity=0.35), svc.animate.set_opacity(0.25), st.animate.set_opacity(0.35), run_time=0.25)
        self.say("Each job gets scope.ServiceProvider. Disposing the scope disposes its DbContext.")
        self.win("await using var scope = scopes.CreateAsyncScope();  await work(scope.ServiceProvider, ct);")
