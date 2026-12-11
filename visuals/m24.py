from lib import *
import random as _rnd


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


class M24E1(Deep):
    title = "24 · Exercise 1 · How long to wait"
    goal = "After a failure you wait before trying again. How long, and why not the same for everyone?"
    parts = ["Longer each time", "A ceiling", "The wave", "Jitter", "Remember"]

    def story(self):
        self.part()
        lane = Lanes(["one client"], 16, x0=-3.6, x1=6.0, top=0.9, gap=0.9)
        self.show(lane)
        t = 0
        waits = [1, 2, 4, 8]
        for i, w in enumerate(waits):
            self.grow(lane.bar(0, t, t + 0.35, "", RED))
            self.grow(lane.bar(0, t + 0.35, t + 0.35 + w * 0.9, "wait %d s" % w, DIM, 14))
            if i == 0:
                self.say("A call failed. Trying again in the same instant usually fails the same way.")
            if i == 1:
                self.say("So you wait. And after each further failure you wait twice as long.")
            t += 0.35 + w * 0.9
        self.say("A short hiccup is over after the first wait. A long outage is not hammered.")
        self.win("This is exponential backoff: 1, 2, 4, 8 ... The wait doubles with every attempt.")

        self.part()
        nums = rows(["attempt   1    2    3    4    5     6     7      8   ...   20",
                     "wait      1    2    4    8   16    32    64    128   ...   6 days"], 16, FG).move_to([0, 0.8, 0])
        self.show(nums)
        self.warn("Doubling grows fast. Without a limit, attempt 20 waits for days.")
        cap = rows(["with a ceiling of 30 s:",
                    "wait      1    2    4    8   16    30    30     30   ...   30"], 16, GREEN).move_to([0, -0.8, 0])
        self.show(cap)
        self.win("So there is a ceiling. From there on, every wait is the ceiling.")
        self.warn("And the arithmetic must not overflow: stop doubling once the ceiling is reached.")

        self.part()
        srv = box("server", PURPLE, w=2.2, h=2.6, size=17).move_to([5.0, 0.2, 0])
        dots = VGroup(*[Dot([-5.4, 1.3 - i * 0.24, 0], radius=0.07, color=BLUE) for i in range(10)])
        cl = label("200 terminals", 15, BLUE).next_to(dots, DOWN, buff=0.2)
        self.show(srv, dots, cl)
        self.say("The server restarts. 200 terminals lose their connection at the same moment.")
        for k, lab in enumerate(["after exactly 1 s", "after exactly 2 s more", "after exactly 4 s more"]):
            tag = label(lab, 16, RED).move_to([0, 1.9, 0])
            self.show(tag)
            self.play(dots.animate.move_to([3.4, 0.2, 0]), run_time=0.45)
            self.flash(srv, RED)
            self.play(dots.animate.move_to([-5.4, 0.2, 0]), FadeOut(tag), run_time=0.3)
            if k == 0:
                self.warn("They all wait the same time. So they all come back in the same instant.")
        self.warn("Every retry is a wave of 200 requests. The server may never get back on its feet.")

        self.part()
        srv = box("server", PURPLE, w=2.2, h=2.6, size=17).move_to([5.0, 0.2, 0])
        _rnd.seed(4)
        dots = VGroup(*[Dot([-5.4, 1.3 - i * 0.24, 0], radius=0.07, color=BLUE) for i in range(10)])
        self.show(srv, dots)
        self.say("Jitter: each client waits a RANDOM part of its delay, between zero and the full wait.")
        order = list(range(10)); _rnd.shuffle(order)
        for i in order:
            self.play(dots[i].animate.move_to([3.7, 1.1 - i * 0.2, 0]), run_time=0.22)
        self.recolor(srv, GREEN)
        self.win("The same 200 requests now arrive spread over the whole interval. A trickle, not a wave.")
        f = mono("wait = random( 0 ... min(ceiling, base x 2^(attempt-1)) )", 16, TEAL).move_to([-0.6, -2.1, 0])
        self.show(f)
        self.say("That is 'full jitter'. It looks wasteful and gives the server the easiest time.")

        self.recap([
            "Wait before a retry, and double the wait after each failure.",
            "Cap the wait with a ceiling, and never let the arithmetic overflow.",
            "Without randomness, clients that failed together retry together.",
            "Full jitter: a random wait between zero and the exponential delay.",
            "Hand the random number in. Then the function can be tested exactly.",
        ])


class M24E2(Ex):
    title = "24 · Exercise 2 · What is worth retrying"
    goal = "Before trying again, ask: can this failure go away by itself?"

    def story(self):
        fail = box("a call failed", YELLOW, w=2.8, h=0.9, size=17).move_to([0, 1.6, 0])
        yes = box("may heal by itself", GREEN, w=4.6, h=0.7, size=16).move_to([-3.4, 0.3, 0])
        no = box("will be the same next time", RED, w=4.6, h=0.7, size=16).move_to([3.4, 0.3, 0])
        self.show(fail, yes, no)
        self.say("Every failure belongs in one of two piles. Only one of them is worth a retry.")
        ys = rows(["no connection", "no answer in time", "'too busy, come back later'", "server error (5xx)"], 15, GREEN).next_to(yes, DOWN, buff=0.3)
        self.show(ys)
        self.say("Transient: the network dropped, the answer was slow, the server had a bad moment.")
        ns = rows(["invalid data (400, 422)", "not allowed (401, 403)", "does not exist (404)", "a bug in my own code"], 15, RED).next_to(no, DOWN, buff=0.3)
        self.show(ns)
        self.warn("Permanent: the same request gets the same answer. Retrying only delays the bad news.")
        self.flash(ns[3], RED)
        self.warn("And never retry a bug. It hides the error and makes the failure five times slower.")
        ra = label("server says 'wait 30 s'   +   your plan says 2 s   =   wait 30 s", 16, TEAL).move_to([0, -2.4, 0])
        self.show(ra)
        self.win("If the server tells you how long to wait, believe it. Take the longer of the two.")


class M24E3(Deep):
    title = "24 · Exercise 3 · The retry loop"
    goal = "Try, and if it fails, decide: again, or give up? Three questions, every time."
    parts = ["The loop", "When to stop", "The error that comes out", "Remember"]

    def story(self):
        self.part()
        lane = Lanes(["attempts"], 12, x0=-3.6, x1=6.0, top=0.8, gap=0.9)
        self.show(lane)
        self.grow(lane.bar(0, 0, 1.2, "1", RED))
        self.say("Attempt 1 fails with something transient.")
        self.grow(lane.bar(0, 1.2, 3.2, "wait", DIM, 14))
        self.say("Wait: the planned delay for attempt 1, or longer if the server asked for it.")
        self.grow(lane.bar(0, 3.2, 4.4, "2", RED))
        self.grow(lane.bar(0, 4.4, 8.4, "wait longer", DIM, 14))
        self.say("Attempt 2 fails too. Wait again, longer this time.")
        self.grow(lane.bar(0, 8.4, 9.6, "3", GREEN))
        self.win("Attempt 3 works. The caller gets the result and never learns there were problems.")

        self.part()
        qs = VGroup(*[box(t, c, w=5.6, h=0.62, size=15) for t, c in [
            ("Was that the last allowed attempt?", ORANGE),
            ("Did the caller ask us to stop?", ORANGE),
            ("Is this kind of error not worth retrying?", ORANGE)]]).arrange(DOWN, buff=0.18).move_to([-2.6, 0.5, 0])
        out = box("give up", RED, w=3.4, h=1.2, size=17, sub="let the error out").move_to([4.0, 0.5, 0])
        self.show(qs)
        self.say("After every failure, three questions. One 'yes' is enough to stop.")
        self.show(out, arrow(qs, out, RED, "yes", 15))
        self.say("Out of attempts: more of the same will not help now.")
        self.flash(qs[1], YELLOW)
        self.warn("The caller cancelled (the service is shutting down): stop at once. No more waiting.")
        self.flash(qs[2], YELLOW)
        self.say("A permanent error or a bug: the first attempt already told you everything.")
        go = label("three times 'no'  ->  wait, then try again", 17, GREEN).move_to([-2.6, -1.9, 0])
        self.show(go)
        self.win("Only when all three say 'no' do you wait and go round again.")

        self.part()
        a = box("the ORIGINAL error", GREEN, w=4.4, h=1.0, size=17, sub="its type, its message, where it happened").move_to([-3.4, 0.6, 0])
        b = box("a new 'retry failed' error", RED, w=4.4, h=1.0, size=17, sub="the real cause is buried inside").move_to([3.4, 0.6, 0])
        self.show(a, b)
        self.say("When you give up, which error does the caller see?")
        self.flash(a, GREEN)
        self.win("The original one, untouched. The caller's own error handling keeps working.")
        self.warn("And do not wait after the final failure. Nobody benefits from that pause.")
        inj = rows(["handed in from outside:", "  how many attempts", "  which errors to retry", "  how long to wait", "  HOW to wait  (tests: not at all)"], 15, TEAL).move_to([0, -1.6, 0])
        self.show(inj)
        self.say("Everything that varies is handed in. So a test of five retries takes a millisecond.")

        self.recap([
            "Try. On failure: last attempt? cancelled? not retryable? Then let the error out.",
            "Otherwise wait (respecting the server's wish) and try again.",
            "The caller sees the original error, not a wrapper.",
            "A cancelled caller is never kept waiting.",
            "A retry loop is only safe around something that may be done twice.",
        ])


class M24E4(Ex):
    title = "24 · Exercise 4 · A time limit for one attempt"
    goal = "A call that never answers must be stopped. But a timeout and a 'stop' are different things."

    def story(self):
        call = box("the call", PURPLE, w=2.6, h=1.0, size=18, sub="works until told to stop").move_to([3.6, 0.6, 0])
        c = box("caller says stop", BLUE, w=3.2, h=0.8, size=16).move_to([-4.2, 1.5, 0])
        t = box("timer: 2 s", ORANGE, w=3.2, h=0.8, size=16).move_to([-4.2, -0.3, 0])
        link = box("either one", YELLOW, w=2.2, h=0.8, size=16).move_to([-0.4, 0.6, 0])
        self.show(call)
        self.say("Some calls never answer. Without a limit, your code waits with them. Forever.")
        self.show(c, t, link, arrow(c, link), arrow(t, link), arrow(link, call, YELLOW, "stop signal", 14))
        self.say("Give the call ONE stop signal that fires when the caller says stop OR a timer runs out.")
        self.flash(t, ORANGE)
        r1 = label("the timer fired  ->  'timeout': worth a retry", 17, GREEN).move_to([0, -1.7, 0])
        self.show(r1)
        self.say("Afterwards, ask which of the two it was. The timer: report a timeout.")
        self.flash(c, BLUE)
        r2 = label("the caller fired  ->  'cancelled': stop everything", 17, RED).move_to([0, -2.4, 0])
        self.show(r2)
        self.warn("The caller: pass the cancellation on. Calling that a timeout would trigger a retry.")
        self.win("The signal really stops the work. Just walking away would leave it running.")


class M24E5(Deep):
    title = "24 · Exercise 5 · An endpoint that is safe to call twice"
    goal = "The client will send the same request again. Do the work once, answer the same every time."
    parts = ["The first request", "The repeat", "Two at the same moment", "Wrong body, and failures", "Remember"]

    def actors(self):
        cl = box("client", BLUE, w=2.2, h=0.9, size=17).move_to([-5.2, 1.2, 0])
        ep = box("endpoint", PURPLE, w=2.4, h=0.9, size=17).move_to([-0.6, 1.2, 0])
        st = box("key book", TEAL, w=3.4, h=1.5, size=16).move_to([4.2, 1.0, 0])
        return cl, ep, st

    def story(self):
        self.part()
        cl, ep, st = self.actors()
        self.show(cl, ep, st)
        self.show(arrow(cl, ep, YELLOW, "create order   key 7f3a", 14))
        self.say("A request arrives with a key the client invented for this one operation.")
        e1 = mono("7f3a   running...", 14, YELLOW).move_to(st.get_center() + DOWN * 0.3)
        self.show(arrow(ep, st, TEAL, "claim", 14), e1)
        self.say("Step one: claim the key in the book. Unknown, so it is yours. Marked 'running'.")
        work = box("create order 12", GREEN, w=3.0, h=0.7, size=15).move_to([-0.6, -0.6, 0])
        self.show(work)
        self.say("Only now does the real work run.")
        e2 = mono("7f3a   201  order 12", 14, GREEN).move_to(e1)
        self.play(Transform(e1, e2), run_time=0.4)
        self.win("Then the ANSWER is written next to the key. Not just 'used': the whole answer.")

        self.part()
        cl, ep, st = self.actors()
        e = mono("7f3a   201  order 12", 14, GREEN).move_to(st.get_center() + DOWN * 0.3)
        self.show(cl, ep, st, e)
        self.say("The client never saw that answer (timeout). It sends the same request again.")
        self.show(arrow(cl.get_right() + UP * 0.2, ep.get_left() + UP * 0.2, YELLOW, "create order   key 7f3a", 14))
        self.flash(st, TEAL)
        self.say("Claim the key: it is already there, with a finished answer.")
        back = arrow(ep.get_left() + DOWN * 0.25, cl.get_right() + DOWN * 0.25, GREEN)
        bl = label("201  order 12", 14, GREEN).next_to(back, DOWN, buff=0.1)
        self.show(back, bl)
        self.win("Return the stored answer. The work does not run. Still exactly one order.")

        self.part()
        a = box("request A   key 7f3a", BLUE, w=3.6, h=0.7, size=15).move_to([-4.0, 1.4, 0])
        b = box("request B   key 7f3a", BLUE, w=3.6, h=0.7, size=15).move_to([-4.0, 0.3, 0])
        bad = rows(["A: is 7f3a known?   no", "B: is 7f3a known?   no", "A: write 7f3a, create order", "B: write 7f3a, create order"], 15, RED).move_to([3.0, 0.85, 0])
        self.show(a, b)
        self.say("A retry can overlap with the first request that is still running.")
        self.show(bad)
        self.warn("'Look, then write' as two steps: both look, both see nothing, both create an order.")
        good = rows(["claim = look AND write in ONE step", "exactly one of them wins the key", "the other one is told: still running (409)"], 15, GREEN).move_to([0, -1.6, 0])
        self.show(good)
        self.win("The claim must be atomic. In a database: an insert against a unique key.")

        self.part()
        x = rows(["key 7f3a   quantity 3      (first)", "key 7f3a   quantity 300    (later)"], 16, FG).move_to([0, 1.3, 0])
        self.show(x)
        self.say("Same key, different request? The book also holds a fingerprint of the first body.")
        self.warn("A mismatch is a client bug. Refuse it (422). Never hand out the old answer for it.")
        y = rows(["the work crashed, or answered 'server error'", "  ->  erase the claim"], 16, ORANGE).move_to([0, -0.9, 0])
        self.show(y)
        self.say("If YOUR side failed, forget the key. The client's retry must be able to do the work.")
        self.win("A business answer ('out of stock') is kept. A failure of the server is not.")

        self.recap([
            "Claim the key atomically, before any work.",
            "Store the full answer with the key, and return it for every repeat.",
            "Still running: say so. Different body: refuse.",
            "Your own failure: release the key so a retry can succeed.",
            "The work runs once per key, however often the request arrives.",
        ])


class M24E6(Deep):
    title = "24 · Exercise 6 · Messages that arrive twice, late, or never"
    goal = "A press reports its part counter over a shaky network. The shift count must still be right."
    parts = ["Changes break", "Facts survive", "What is newer?", "The counter restarts", "Remember"]

    def story(self):
        self.part()
        m = box("press 4", ORANGE, w=2.2, h=0.9, size=17).move_to([-5.2, 1.2, 0])
        t = box("tally", TEAL, w=2.2, h=0.9, size=17).move_to([5.0, 1.2, 0])
        self.show(m, t, arrow(m, t))
        msgs = rows(["sent:       +5    +7    +8            really made: 20",
                     "arrived:    +5    +7    +7    +8      counted:     27",
                     "arrived:    +5          +8            counted:     13"], 15, FG).move_to([0, -0.6, 0])
        self.show(msgs[0])
        self.say("First idea: the machine sends how many parts it made since the last message.")
        self.show(msgs[1])
        self.warn("One message is delivered twice, and the count is too high.")
        self.show(msgs[2])
        self.warn("One message is lost, and the count is too low. Forever: nothing brings it back.")

        self.part()
        msgs = rows(["sent:       1005   1012   1020             really made: 20",
                     "arrived:    1005   1012   1012   1020      counted:     20",
                     "arrived:    1005          1020             counted:     20"], 15, FG).move_to([0, 0.6, 0])
        self.show(msgs[0])
        self.say("Better: the machine sends what its counter SHOWS. A fact, not a change.")
        self.show(msgs[1])
        self.win("The same fact twice changes nothing.")
        self.show(msgs[2])
        self.win("A lost fact is repaired by the next one. The gap closes by itself.")
        how = mono("made = this total - the last total I applied", 16, TEAL).move_to([0, -1.6, 0])
        self.show(how)
        self.say("The tally keeps the last total per machine and adds the difference.")

        self.part()
        q = rows(["arrived:    #1 1005     #3 1020     #2 1012   <- late"], 16, FG).move_to([0, 1.2, 0])
        self.show(q)
        self.say("Messages can overtake each other. The old 1012 arrives after the newer 1020.")
        self.warn("Applied naively, the count would go backwards. Arrival time says nothing about order.")
        r = rows(["the machine numbers its messages:  #1, #2, #3 ...", "rule:  number not higher than the last one applied  ->  ignore"], 15, GREEN).move_to([0, -0.6, 0])
        self.show(r)
        self.win("One rule, two problems solved: a duplicate and a late message both have an old number.")

        self.part()
        q = rows(["#7 1010      #8 4      #9 9"], 17, FG).move_to([0, 1.2, 0])
        self.show(q)
        self.say("The controller restarts. Its counter begins again at zero.")
        self.warn("4 minus 1010 is minus 1006 parts. A shift report with negative production.")
        r = rows(["the total went DOWN  ->  the counter was reset", "everything on the new counter is new:  made = 4"], 15, GREEN).move_to([0, -0.6, 0])
        self.show(r)
        self.win("A lower total with a newer number means a reset. Count from zero again.")

        self.recap([
            "Design messages as facts ('the counter shows 1020'), not changes ('+8').",
            "Facts can be received twice and can be lost without lasting damage.",
            "A sequence number from the sender tells new from old.",
            "Not newer than what is already applied: ignore.",
            "Expect counter resets. They are normal on a plant floor.",
        ])
