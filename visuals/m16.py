from lib import *


class M16E1(Deep):
    title = "16 · Exercise 1 · HitCounter"
    goal = "Two threads add 1 at the same time. Neither update may be lost."
    parts = ["One line, three steps", "The lost update", "The idea: one indivisible step", "Remember"]

    def story(self):
        self.part()
        one = mono("count = count + 1", 26, FG).move_to([0, 1.1, 0])
        self.show(one)
        self.say("Adding 1 to a number looks like a single action.")
        steps = VGroup(*[box(t, c, w=3.2, size=17, sub=s) for t, c, s in [("1  read", BLUE, "fetch the current value"), ("2  add", PURPLE, "compute value + 1"), ("3  write", ORANGE, "store the result")]]).arrange(RIGHT, buff=0.5).move_to([0, -0.8, 0])
        for s in steps:
            self.show(s, t=0.35)
        self.say("For the processor it is three: read the value, add one, write it back.")
        self.say("With one thread, nobody notices. With two, another thread can run BETWEEN the steps.", color=ORANGE)

        self.part()
        ln = Lanes(["thread A", "thread B"], total=10, x0=-3.0, x1=6.2, top=1.0, gap=0.9, size=17)
        val = mono("shared count = 5", 20, YELLOW).move_to([0, -1.2, 0])
        self.show(ln, val)
        self.grow(ln.bar(0, 0.5, 2.3, "read 5", BLUE, 14), t=0.4)
        self.grow(ln.bar(1, 1.3, 3.1, "read 5", ORANGE, 14), t=0.4)
        self.say("A reads 5. Before A can write, B also reads... 5.")
        self.grow(ln.bar(0, 3.4, 5.2, "write 6", BLUE, 14), t=0.4)
        self.play(Transform(val, mono("shared count = 6", 20, YELLOW).move_to(val)), run_time=0.2)
        self.grow(ln.bar(1, 5.5, 7.3, "write 6", ORANGE, 14), t=0.4)
        self.play(Transform(val, mono("shared count = 6   (two hits, should be 7)", 20, RED).move_to(val)), run_time=0.2)
        self.warn("Both computed 5 + 1. B's write lands on top of A's. One hit has vanished.")
        self.say("This is a race condition: the result depends on who happens to run when.", color=ORANGE)
        self.say("It fails once in a million, never on your machine, and always in production.", color=RED)

        self.part()
        ln = Lanes(["thread A", "thread B"], total=10, x0=-3.0, x1=6.2, top=1.0, gap=0.9, size=17)
        val = mono("shared count = 5", 20, YELLOW).move_to([0, -1.2, 0])
        self.show(ln, val)
        self.grow(ln.bar(0, 0.5, 4.2, "read + add + write", GREEN, 14), t=0.5)
        self.play(Transform(val, mono("shared count = 6", 20, YELLOW).move_to(val)), run_time=0.2)
        self.say("The processor can do all three steps as ONE instruction that cannot be interrupted.")
        self.grow(ln.bar(1, 4.4, 8.1, "read + add + write", GREEN, 14), t=0.5)
        self.play(Transform(val, mono("shared count = 7", 20, GREEN).move_to(val)), run_time=0.2)
        self.say("Such an operation is called ATOMIC. Thread B can only go before or after, never in between.")
        self.win("No lock, no waiting, and every hit is counted. In .NET this lives in the Interlocked class.")

        self.recap([
            "count++ is read, add, write: three steps that threads can interleave.",
            "Two threads reading the same old value means one update is lost.",
            "An atomic operation happens completely or not at all, as one step.",
            "Atomic operations are the lightest tool, but cover ONE variable only.",
            "Two values that must change together need a lock (next exercise).",
        ])


class M16E2(Deep):
    title = "16 · Exercise 2 · BankAccount"
    goal = "Move money between two accounts without deadlocking."
    parts = ["Check, then act", "A lock: one at a time", "Two locks: deadlock", "The cure: one order", "Remember"]

    def story(self):
        self.part()
        ln = Lanes(["thread A", "thread B"], total=10, x0=-3.0, x1=6.2, top=1.0, gap=0.9, size=17)
        bal = mono("balance = 100", 20, YELLOW).move_to([0, -1.2, 0])
        self.show(ln, bal)
        self.grow(ln.bar(0, 0.4, 2.6, "100 ≥ 80? yes", BLUE, 13), t=0.4)
        self.grow(ln.bar(1, 1.2, 3.4, "100 ≥ 80? yes", ORANGE, 13), t=0.4)
        self.say("Two withdrawals of 80 arrive together. Both check the balance: enough.")
        self.grow(ln.bar(0, 3.8, 5.6, "take 80", BLUE, 13), t=0.4)
        self.grow(ln.bar(1, 5.9, 7.7, "take 80", ORANGE, 13), t=0.4)
        self.play(Transform(bal, mono("balance = -60", 20, RED).move_to(bal)), run_time=0.2)
        self.warn("Both then withdraw. The rule 'never below zero' is broken, though each thread obeyed it.")
        self.say("The check and the change must not be separable.", color=ORANGE)

        self.part()
        ln = Lanes(["thread A", "thread B"], total=10, x0=-3.0, x1=6.2, top=1.0, gap=0.9, size=17)
        bal = mono("balance = 100", 20, YELLOW).move_to([0, -1.2, 0])
        self.show(ln, bal)
        self.grow(ln.bar(0, 0.4, 4.0, "holds the lock: check + take", GREEN, 13), t=0.5)
        self.grow(ln.bar(1, 1.0, 4.0, "waits", BORDER, 13), t=0.4)
        self.play(Transform(bal, mono("balance = 20", 20, YELLOW).move_to(bal)), run_time=0.2)
        self.say("A lock is a room with one key. Whoever holds it works undisturbed; the others wait outside.")
        self.grow(ln.bar(1, 4.0, 7.2, "holds the lock: 20 ≥ 80? no", GREEN, 13), t=0.5)
        self.win("B enters afterwards, sees the NEW balance, and is correctly refused.")

        self.part()
        a = box("Account 1", BLUE, w=2.6, size=18, sub="its own lock").move_to([-3.6, 1.0, 0])
        b = box("Account 2", ORANGE, w=2.6, size=18, sub="its own lock").move_to([3.6, 1.0, 0])
        t1 = box("transfer 1 → 2", BORDER, w=3.0, size=16).move_to([-3.6, -1.2, 0])
        t2 = box("transfer 2 → 1", BORDER, w=3.0, size=16).move_to([3.6, -1.2, 0])
        self.show(a, b, t1, t2)
        self.say("A transfer touches two accounts, so it needs both locks.")
        h1 = arrow(t1.get_top(), a.get_bottom(), GREEN, text="holds", size=15)
        h2 = arrow(t2.get_top(), b.get_bottom(), GREEN, text="holds", size=15)
        self.show(h1, h2, t=0.4)
        self.say("Each transfer locks its SOURCE account first...")
        w1 = arrow(t1.get_right() + UP * 0.15, b.get_left() + DOWN * 0.25, RED)
        w2 = arrow(t2.get_left() + UP * 0.15, a.get_right() + DOWN * 0.25, RED)
        wl = label("each waits for the other's lock", 15, RED).move_to([0, 1.25, 0])
        self.show(w1, w2, wl, t=0.4)
        self.warn("...and then waits for the other one. Each holds what the other needs. Forever.")
        self.say("That is a deadlock. Nothing crashes. The program simply stops moving.", color=RED)

        self.part()
        a = box("Account 1", BLUE, w=2.6, size=18, sub="lower id: always FIRST").move_to([-3.6, 1.0, 0])
        b = box("Account 2", ORANGE, w=2.6, size=18, sub="higher id: always second").move_to([3.6, 1.0, 0])
        t1 = box("transfer 1 → 2", BORDER, w=3.0, size=16).move_to([-3.6, -1.2, 0])
        t2 = box("transfer 2 → 1", BORDER, w=3.0, size=16).move_to([3.6, -1.2, 0])
        self.show(a, b, t1, t2)
        self.say("The cure is a rule everyone follows: take locks in one fixed order, here by account id.")
        g1 = arrow(t1.get_top(), a.get_bottom(), GREEN, text="1st", size=15)
        g2 = arrow(t2.get_left() + UP * 0.15, a.get_right() + DOWN * 0.25, YELLOW)
        gl = label("wants lock 1 too: waits its turn", 15, YELLOW).move_to([3.6, -1.95, 0])
        self.show(g1, g2, gl, t=0.4)
        self.say("Both transfers now ask for account 1 first. One gets it. The other waits, holding NOTHING.")
        g3 = arrow(t1.get_right() + UP * 0.15, b.get_left() + DOWN * 0.25, GREEN)
        g3l = label("then lock 2", 15, GREEN).move_to([-3.6, -1.95, 0])
        self.show(g3, g3l, t=0.4)
        self.win("The winner takes both, finishes, and lets go. A cycle of waiting can no longer form.")

        self.recap([
            "'Check, then act' on shared data is a bug unless both happen under one lock.",
            "A lock lets one thread at a time into a section of code.",
            "Needing two locks at once creates the risk of deadlock.",
            "Always take multiple locks in the same global order.",
            "Hold locks briefly, and never while waiting for something slow.",
        ])


class M16E3(Deep):
    title = "16 · Exercise 3 · AsyncCache"
    goal = "50 callers ask for the same missing key at once. Load it ONE time."
    parts = ["The stampede", "The idea: share the promise", "Watch it run", "When the load fails", "Remember"]

    def story(self):
        self.part()
        callers = VGroup(*[box(f"caller {i + 1}", BLUE, w=1.7, h=0.48, size=13) for i in range(5)]).arrange(DOWN, buff=0.1).move_to([-5.2, -0.2, 0])
        cache = box("cache", PURPLE, w=2.2, size=18, sub="user 7: not here").move_to([-1.0, -0.2, 0])
        db = box("slow database", ORANGE, w=2.8, size=18, sub="2 s per load").move_to([4.4, -0.2, 0])
        self.show(callers, cache, db)
        self.play(*[FadeIn(arrow(c.get_right(), cache.get_left())) for c in callers], run_time=0.4)
        self.say("A popular entry is missing from the cache, and many callers ask for it at the same moment.")
        self.play(LaggedStart(*[FadeIn(arrow(cache.get_right() + UP * (0.3 - 0.15 * i), db.get_left() + UP * (0.3 - 0.15 * i), RED)) for i in range(5)], lag_ratio=0.15), run_time=1.0)
        self.warn("Each one sees 'not here' and starts its own load. Five identical slow queries.")
        self.say("With 500 callers, the cache that was meant to protect the database floods it instead.", color=RED)

        self.part()
        val = box("a VALUE", BORDER, w=3.4, h=1.3, size=18, sub="exists only after loading").move_to([-3.6, 0.2, 0])
        prom = box("a PROMISE of a value", GREEN, w=4.2, h=1.3, size=18, sub="exists the moment loading starts").move_to([3.0, 0.2, 0])
        self.show(val)
        self.say("If the cache stores finished values, there is a gap while the first load is still running.")
        self.show(prom)
        self.say("So store the PROMISE instead: an object that stands for 'the result, when it is ready'.")
        self.say("The first caller puts the promise in the cache. Everyone after finds it and waits on it.", color=GREEN)
        note = label("In C#: a Task. Many callers can await the same Task.", 16, DIM).move_to([0, -1.6, 0])
        self.show(note, t=0.3)
        self.wait(1.5)

        self.part()
        ln = Lanes(["caller 1", "caller 2", "caller 3", "database"], total=10, x0=-3.2, x1=6.2, top=1.3, gap=0.8, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.3, 1.1, "stores promise", PURPLE, 12), t=0.35)
        self.grow(ln.bar(3, 1.1, 6.0, "ONE load", ORANGE, 14), t=0.5)
        self.grow(ln.bar(0, 1.1, 6.0, "awaits", BLUE, 13), t=0.3)
        self.say("Caller 1 finds nothing, stores a promise and starts the load.")
        self.grow(ln.bar(1, 1.8, 6.0, "finds promise, awaits", BLUE, 13), ln.bar(2, 2.6, 6.0, "finds promise, awaits", BLUE, 13), t=0.5)
        self.say("Callers 2 and 3 arrive while it runs. They find the promise and simply wait on it.")
        m = ln.mark(6.0, "result ready", GREEN, 14)
        self.show(m, t=0.3)
        self.grow(ln.bar(0, 6.0, 6.8, "✓", GREEN), ln.bar(1, 6.0, 6.8, "✓", GREEN), ln.bar(2, 6.0, 6.8, "✓", GREEN), t=0.3)
        self.say("One load finishes, and all three receive the same result at the same moment.")
        self.grow(ln.bar(1, 8.2, 8.7, "✓", GREEN), t=0.3)
        self.win("A later caller finds the completed promise and gets the answer instantly.")

        self.part()
        cache = box("cache", PURPLE, w=3.2, h=1.3, size=18, sub="user 7: a FAILED promise").move_to([0, 0.4, 0])
        self.show(cache)
        self.warn("One catch: if the load fails, the cache now holds a promise that failed.")
        self.say("Every future caller would get that same old error, for ever, even after the database is back.", color=ORANGE)
        fixed = box("cache", PURPLE, w=3.2, h=1.3, size=18, sub="user 7: (removed)").move_to(cache)
        self.play(Transform(cache, fixed), run_time=0.4)
        self.win("So on failure: remove the entry, and pass the error on. The next caller starts a fresh load.")

        self.recap([
            "A cache miss under load makes every caller start the same expensive work.",
            "Cache the promise (Task), not the value, so latecomers join the load in flight.",
            "Make sure the load can only be started once, however many callers race.",
            "Never keep a failed load in the cache.",
            "This pattern is called single flight, or stampede protection.",
        ])


class M16E4(Deep):
    title = "16 · Exercise 4 · AsyncLock"
    goal = "A lock you can hold across an await. Waiters wait without blocking a thread."
    parts = ["Why the normal lock fails", "The idea: a permit", "Watch it run", "Give it back exactly once", "Remember"]

    def story(self):
        self.part()
        ln = Lanes(["thread 1", "thread 2"], total=10, x0=-3.0, x1=6.2, top=1.0, gap=0.9, size=17)
        self.show(ln)
        self.grow(ln.bar(0, 0.4, 2.6, "takes lock, starts", BLUE, 13), t=0.4)
        gap = ln.bar(0, 2.6, 5.4, "awaiting the disk...", BORDER, 13)
        self.grow(gap, t=0.4)
        self.say("A method takes a lock, then awaits something slow, like saving a file.")
        self.say("While it waits, its thread is released to do other work. That is the whole point of async.")
        self.grow(ln.bar(1, 5.4, 7.6, "continues here", ORANGE, 13), t=0.4)
        self.warn("When the wait ends, the method may continue on a DIFFERENT thread.")
        self.say("But an ordinary lock belongs to the thread that took it. Thread 2 does not own it.", color=ORANGE)
        self.say("So C# forbids 'await' inside a lock block. We need a lock that belongs to no thread.", color=YELLOW)

        self.part()
        desk = box("desk", PURPLE, w=2.6, h=1.6, size=18).move_to([0, 0.3, 0])
        permit = token("permit", YELLOW, 14).move_to([0, -0.15, 0])
        a = box("caller A", BLUE, w=2.0, size=17).move_to([-4.6, 0.3, 0])
        b = box("caller B", ORANGE, w=2.0, size=17).move_to([4.6, 0.3, 0])
        self.show(desk, permit, a, b)
        self.say("Picture a desk with exactly ONE permit. To enter the protected section, you must hold it.")
        self.play(permit.animate.next_to(a, DOWN, buff=0.15), run_time=0.5)
        self.say("A takes the permit. It is just a token: whoever holds it may proceed, on any thread.")
        wait = label("asks, gets 'I will tell you when it is free'", 14, DIM).next_to(b, DOWN, buff=0.2)
        self.show(wait, t=0.3)
        self.say("B asks while it is taken. B is not blocked: it receives a promise and its thread moves on.")
        self.play(permit.animate.move_to([0, -0.15, 0]), run_time=0.4)
        self.play(permit.animate.next_to(b, UP, buff=0.15), run_time=0.4)
        self.win("A hands the permit back, the promise completes, and B continues.")

        self.part()
        ln = Lanes(["caller A", "caller B", "threads in use"], total=10, x0=-3.0, x1=6.2, top=1.2, gap=0.9, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.4, 5.0, "holds the permit (awaits inside)", GREEN, 13), t=0.5)
        self.grow(ln.bar(1, 1.2, 5.0, "waiting for the permit", BORDER, 13), t=0.4)
        self.grow(ln.bar(2, 0.4, 1.4, "1", BLUE, 13), ln.bar(2, 1.4, 4.6, "0", BORDER, 13), ln.bar(2, 4.6, 5.0, "1", BLUE, 13), t=0.5)
        self.say("While A awaits its slow work and B awaits the permit, NO thread is tied up.")
        self.grow(ln.bar(1, 5.0, 8.6, "holds the permit", GREEN, 13), ln.bar(2, 5.0, 8.6, "1", BLUE, 13), t=0.5)
        self.win("One at a time in the protected section, yet nobody ever blocks. Ideal for async code.")

        self.part()
        desk = box("desk", PURPLE, w=2.6, h=1.4, size=18, sub="permits: 0").move_to([-3.4, 0.4, 0])
        tick = box("ticket", GREEN, w=2.4, h=1.4, size=18, sub="'return my permit'").move_to([3.4, 0.4, 0])
        self.show(desk, tick)
        self.say("Taking the permit gives you a ticket. Handing the ticket in returns the permit.")
        self.say("Tying this to a 'using' block makes the return automatic, even when an error is thrown.")
        self.play(Transform(desk, box("desk", RED, w=2.6, h=1.4, size=18, sub="permits: 2 ?!").move_to(desk)), run_time=0.4)
        self.warn("Danger: a ticket handed in twice would create a second permit. Two callers get in at once.")
        self.play(Transform(desk, box("desk", PURPLE, w=2.6, h=1.4, size=18, sub="permits: 1").move_to(desk)),
                  Transform(tick, box("ticket", BORDER, w=2.4, h=1.4, size=18, sub="used: now worthless").move_to(tick)), run_time=0.4)
        self.win("So the ticket remembers that it was used. A second hand-in does nothing.")

        self.recap([
            "An ordinary lock belongs to a thread. After an await you may be on another one.",
            "A semaphore with one permit is a lock that belongs to nobody.",
            "Waiting for it is itself awaitable: no thread sits blocked.",
            "Return the permit through a disposable handle and a using block.",
            "Make the handle safe against being disposed twice.",
        ])


class M16E5(Deep):
    title = "16 · Exercise 5 · Pipeline.ProcessAsync"
    goal = "Process a stream with N workers at once, passing results on as they finish."
    parts = ["The shape", "Order of results", "A slow consumer", "Leaving early, and errors", "Remember"]

    def stage(self):
        src = box("source", BLUE, w=1.8, size=16, sub="stream of items").move_to([-5.5, 0.4, 0])
        ws = VGroup(*[box(f"worker {i + 1}", PURPLE, w=1.9, h=0.6, size=14) for i in range(3)]).arrange(DOWN, buff=0.2).move_to([-2.0, 0.4, 0])
        ch = VGroup(*[RoundedRectangle(corner_radius=0.08, width=0.62, height=0.62, stroke_color=BORDER, stroke_width=2) for _ in range(3)]).arrange(RIGHT, buff=0.08).move_to([1.7, 0.4, 0])
        cl = label("small buffer", 13, DIM).next_to(ch, UP, buff=0.12)
        con = box("consumer", GREEN, w=2.0, size=16, sub="reads results").move_to([5.3, 0.4, 0])
        arrows = VGroup(*[arrow(src.get_right(), w.get_left()) for w in ws], *[arrow(w.get_right(), ch.get_left()) for w in ws], arrow(ch.get_right(), con.get_left()))
        self.show(src, ws, ch, cl, con, arrows)
        return src, ws, ch, con

    def story(self):
        self.part()
        src, ws, ch, con = self.stage()
        self.say("Items arrive as a stream. Each needs slow work (a download, a conversion).")
        self.say("A fixed team of workers takes items from the stream, so several are in progress at once.")
        for name, wi in [("a", 0), ("b", 1), ("c", 2)]:
            t = token(name, ORANGE, 14).move_to(src)
            self.play(t.animate.move_to(ws[wi]), run_time=0.25)
            self.play(t.animate.move_to(ch[1]), run_time=0.25)
            self.play(t.animate.move_to(con), run_time=0.25)
            self.remove(t)
        self.say("Finished results go into a small buffer, and the consumer reads them from there.")
        self.win("Results flow out while later items are still being worked on: a streaming pipeline.")

        self.part()
        ln = Lanes(["worker 1", "worker 2", "worker 3"], total=10, x0=-3.2, x1=6.2, top=1.2, gap=0.8, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.3, 5.0, "item a (slow)", ORANGE, 13), ln.bar(1, 0.3, 1.8, "item b", ORANGE, 13), ln.bar(2, 0.3, 3.0, "item c", ORANGE, 13), t=0.7)
        order = mono("results come out:  b,  c,  a", 19, YELLOW).move_to([0.6, -1.5, 0])
        self.show(order, t=0.3)
        self.say("Item a went in first but takes longest. b and c overtake it.")
        self.say("Results appear in order of COMPLETION, not of input. That keeps everything moving.", color=YELLOW)
        self.say("Need the original order? Then finished results must wait for slower ones. A trade-off.", color=ORANGE)

        self.part()
        src, ws, ch, con = self.stage()
        fills = []
        for i in range(3):
            t = token("r", GREEN, 12).move_to(ws[i])
            self.play(t.animate.move_to(ch[2 - i]), run_time=0.3)
            fills.append(t)
        self.recolor(con, ORANGE)
        self.say("Suppose the consumer is slow. The buffer fills up.")
        blocked = [token("r", RED, 12).move_to(w.get_right() + RIGHT * 0.45) for w in ws]
        self.play(*[FadeIn(b) for b in blocked], run_time=0.3)
        self.say("Workers holding a finished result cannot put it down. They wait, and take no new items.", color=ORANGE)
        self.win("So the source is read no faster than the consumer consumes. Memory use stays flat.")

        self.part()
        src, ws, ch, con = self.stage()
        self.play(FadeOut(con), run_time=0.4)
        self.say("The consumer may stop early: it found what it wanted, or its caller gave up.")
        self.play(*[w.rect.animate.set_stroke(BORDER).set_fill(BORDER, opacity=0.1) for w in ws], run_time=0.4)
        self.win("Then the workers are told to stop too. No orphaned work keeps running in the background.")
        boom = token("error", RED, 12)
        self.travel(boom, ws[1], ch[1], t=0.4, fade=False)
        self.say("And if a worker fails, the error travels through the same buffer as the results.", color=RED)
        self.say("The consumer meets it at its next read, as an ordinary exception. One path for everything.")

        self.recap([
            "Source, a bounded team of workers, a small buffer, a consumer.",
            "The team size limits how much runs at once.",
            "Results arrive in completion order unless you pay to reorder them.",
            "A bounded buffer makes a slow consumer slow the whole pipeline down, safely.",
            "Stopping early and failing must both shut everything down cleanly.",
        ])
