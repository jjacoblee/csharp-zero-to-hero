from lib import *


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


class M22E1(Ex):
    title = "22 · Exercise 1 · A record by hand"
    goal = "Two objects holding the same values should count as equal. You have to say so."

    def story(self):
        a = box("12.50 EUR", BLUE, w=2.6, size=18).move_to([-3.2, 0.9, 0])
        b = box("12.50 EUR", BLUE, w=2.6, size=18).move_to([3.2, 0.9, 0])
        q = label("equal?", 20, YELLOW).move_to([0, 0.9, 0])
        self.show(a, b, q)
        self.say("Two separate objects with the same amount and the same currency.")
        no = label("no", 22, RED).move_to(q)
        self.play(Transform(q, no), run_time=0.3)
        self.warn("By default C# compares WHICH object it is, not what is inside. Two objects: not equal.")
        jobs = VGroup(*[box(t, PURPLE, w=3.9, h=0.6, size=15) for t in ["compare the values", "same values, same hash code", "== and != agree with that"]]).arrange(RIGHT, buff=0.3).move_to([0, -0.7, 0])
        self.show(jobs)
        self.say("Newer C# writes these three for you when you say 'record'. On C# 7.3 you write them.")
        yes = label("yes", 22, GREEN).move_to(q)
        self.play(Transform(q, yes), run_time=0.3)
        self.win("Now equal values are equal objects: in comparisons, in lists, as dictionary keys.")
        lock = mono("values are set once, in the constructor", 16, TEAL).move_to([0, -1.9, 0])
        self.show(lock)
        self.say("And they never change. To 'change' one, you create a new object with the new value.")


class M22E2(Ex):
    title = "22 · Exercise 2 · Patterns and the Try pattern"
    goal = "Decide by the type of a thing. And report failure without throwing."

    def story(self):
        item = box("some item", YELLOW, w=2.4, size=18).move_to([-5.0, 0.3, 0])
        cases = VGroup(*[box(t, BLUE, w=5.2, h=0.55, size=15) for t in ["nothing at all?  -> refuse", "a light Letter?  -> 1.00", "any other Letter?  -> 2.50", "a fragile Parcel?  -> 5 + 3 per kg", "any other Parcel?  -> 5 + 2 per kg"]]).arrange(DOWN, buff=0.12).move_to([2.0, 0.2, 0])
        self.show(item, cases)
        self.say("A switch asks questions from top to bottom: what type is it, and is a condition true?")
        tok = token("Letter, 50 g", YELLOW, 12)
        tok.move_to(item)
        self.play(FadeIn(tok), run_time=0.2)
        for i in range(3):
            self.play(tok.animate.next_to(cases[i], LEFT, buff=0.15), run_time=0.35)
            self.recolor(cases[i], GREEN if i == 2 else RED, t=0.2)
        self.win("The first case that fits wins. So the specific case must stand ABOVE the general one.")
        self.hide(item, cases, tok)
        inp = VGroup(mono('"30x40"', 18, GREEN), mono('"wide x tall"', 18, RED)).arrange(DOWN, buff=0.9).move_to([-4.4, 0.2, 0])
        m = box("TryParse...", PURPLE, w=2.8, h=1.0, size=18, sub="never throws").move_to([0, 0.2, 0])
        out = VGroup(mono("true    (30, 40)", 18, GREEN), mono("false   (0, 0)", 18, RED)).arrange(DOWN, buff=0.9).move_to([4.4, 0.2, 0])
        self.show(inp, m)
        self.say("The Try pattern: the method answers yes or no, and hands the result out on the side.")
        self.play(FadeIn(arrow(inp[0], m)), FadeIn(arrow(m, out[0])), FadeIn(out[0]), run_time=0.5)
        self.play(FadeIn(arrow(inp[1], m)), FadeIn(arrow(m, out[1])), FadeIn(out[1]), run_time=0.5)
        self.win("Bad input is an expected case, not an emergency. The caller writes a simple if.")


class M22E3(Ex):
    title = "22 · Exercise 3 · Configuration the Framework way"
    goal = "Settings arrive as text from an XML file. Convert and check them once, at the door."

    def story(self):
        xml = box("web.config", ORANGE, w=3.0, h=1.6, size=18, sub="XML: every value is text").move_to([-4.8, 0.3, 0])
        vals = rows(['PageSize    = "25"', 'Maintenance = "false"', 'StoreName   = (missing)'], 14, DIM).next_to(xml, DOWN, buff=0.3)
        self.show(xml, vals)
        self.say("On .NET Framework, settings live in an XML file. Whatever you read from it is a string.")
        gate = box("one reader", YELLOW, w=2.6, h=1.6, size=18, sub="convert + validate").move_to([0, 0.3, 0])
        self.play(FadeIn(arrow(xml, gate)), FadeIn(gate), run_time=0.5)
        self.say("Put ONE gate between the file and your code. It converts each value and checks it.")
        obj = box("settings object", GREEN, w=3.4, h=1.6, size=18, sub="int, bool, string: typed").move_to([4.6, 0.3, 0])
        self.play(FadeIn(arrow(gate, obj)), FadeIn(obj), run_time=0.5)
        self.win("Behind the gate everything is typed and known to be valid. No more parsing anywhere.")
        self.flash(vals[2], RED)
        stop = label("stop at start-up: \"key 'StoreName' is missing\"", 17, RED).move_to([1.6, -1.9, 0])
        self.show(stop)
        self.warn("Something missing or wrong? Fail immediately, and name the key in the message.")
        self.say("A crash at start-up is found in a minute. A wrong default is found by a customer.", color=TEAL)


class M22E4(Deep):
    title = "22 · Exercise 4 · Library code that cannot deadlock"
    goal = "Why old .NET code freezes when it waits for an async method, and what the library can do."
    parts = ["One thread per request", "The embrace", "The library's way out", "Remember"]

    def actors(self):
        t = box("request thread", BLUE, w=3.2, h=0.9, size=17).move_to([-4.2, 0.9, 0])
        m = box("async method", PURPLE, w=3.2, h=0.9, size=17).move_to([4.2, 0.9, 0])
        return t, m

    def story(self):
        self.part()
        lane = Lanes(["request thread", "thread pool"], 10, x0=-3.2, x1=6.0, top=0.9, gap=0.9)
        self.show(lane)
        b1 = lane.bar(0, 0, 2.5, "start the work"); self.grow(b1)
        self.say("Classic ASP.NET handles a request on one thread, and remembers which one.")
        w = lane.bar(1, 2.5, 6.5, "waiting for the database", DIM); self.grow(w)
        self.say("At an await, the thread is released while the database works. So far, like module 04.")
        b2 = lane.bar(0, 6.5, 9.5, "continue HERE", GREEN); self.grow(b2)
        self.say("The difference: afterwards the method insists on continuing in the SAME request's context.")
        self.say("This rule exists in classic ASP.NET, WinForms and WPF. ASP.NET Core dropped it.", color=TEAL)

        self.part()
        t, m = self.actors()
        self.show(t, m)
        a1 = arrow(t.get_right() + UP * 0.2, m.get_left() + UP * 0.2, RED, "I block until you are finished  (.Result)", 15)
        self.show(a1)
        self.say("Old code calls the async method and blocks: the request thread stands still and waits.")
        a2 = arrow(m.get_left() + DOWN * 0.25, t.get_right() + DOWN * 0.25, RED)
        l2 = label("I can only finish on YOUR thread", 15, RED).next_to(a2, DOWN, buff=0.12)
        self.show(a2, l2)
        self.say("The database answers. The method wants to continue, on the request thread.")
        self.recolor(t, RED); self.recolor(m, RED)
        self.warn("The thread waits for the method. The method waits for the thread. Forever.")
        self.say("No error, no exception, no log line. The request just never returns. That is a deadlock.", color=ORANGE)

        self.part()
        t, m = self.actors()
        pool = box("any free thread", GREEN, w=3.2, h=0.9, size=17).move_to([4.2, -1.3, 0])
        self.show(t, m)
        a1 = arrow(t.get_right() + UP * 0.2, m.get_left() + UP * 0.2, ORANGE, "I block until you are finished", 15)
        self.show(a1)
        self.say("The library cannot stop callers from blocking. It can stop needing their thread.")
        self.show(pool, arrow(m, pool, GREEN))
        self.say("At each await it says: I do not care where I continue. Any free thread will do.")
        self.recolor(m, GREEN)
        done = arrow(m.get_left() + DOWN * 0.25, t.get_right() + DOWN * 0.25, GREEN)
        dl = label("finished, here is the result", 15, GREEN).next_to(done, DOWN, buff=0.12)
        self.show(done, dl)
        self.recolor(t, GREEN)
        self.win("The method finishes on a pool thread, the task completes, the blocked caller wakes up.")
        self.say("It must be said at EVERY await in the library. One forgotten await brings the deadlock back.", color=ORANGE)

        self.recap([
            "Classic ASP.NET, WinForms, WPF: code after an await returns to the original context.",
            "Blocking on a task from that context deadlocks.",
            "Library code: opt out of the context at every await.",
            "Application code: never block on a task. Await all the way up.",
            "ASP.NET Core has no such context, so the same code does not freeze there.",
        ])


class M22E5(Deep):
    title = "22 · Exercise 5 · Dependency injection without a built-in container"
    goal = "The old web framework has no container, only a socket to plug one in. You build the plug."
    parts = ["Who creates the controller?", "The adapter", "One scope per request", "Remember"]

    def story(self):
        self.part()
        fw = box("web framework", BLUE, w=3.2, h=0.9, size=17).move_to([-4.4, 0.8, 0])
        ctl = box("OrdersController", PURPLE, w=3.6, h=0.9, size=17, sub="needs a repository and a clock").move_to([3.8, 0.8, 0])
        self.show(fw, ctl)
        self.play(FadeIn(arrow(fw, ctl, DIM, "new ... ( ? , ? )", 15)), run_time=0.4)
        self.say("A request arrives. The framework must create the controller, which needs two other objects.")
        self.warn("The old framework only knows controllers WITHOUT constructor parameters.")
        hook = box("resolver", YELLOW, w=2.6, h=0.8, size=17, sub="a socket in the framework").move_to([-4.4, -1.2, 0])
        self.show(hook, arrow(fw, hook))
        self.say("But it has a socket: before creating anything itself, it asks a 'resolver' for the object.")
        self.win("Plug a container into that socket, and constructor injection works as in module 07.")

        self.part()
        fw = box("web framework", BLUE, w=3.0, h=0.9, size=17).move_to([-5.0, 0.6, 0])
        ad = box("adapter", YELLOW, w=2.6, h=0.9, size=17, sub="you write this").move_to([-0.6, 0.6, 0])
        con = box("container", GREEN, w=3.0, h=0.9, size=17, sub="knows how to build everything").move_to([4.2, 0.6, 0])
        self.show(fw, ad, con, arrow(fw, ad), arrow(ad, con))
        self.say("The framework speaks one interface, the container another. The adapter translates.")
        self.travel(token("OrdersController?", YELLOW, 12), fw, ad, con, t=0.5)
        self.travel(token("here it is", GREEN, 12), con, ad, fw, t=0.5)
        self.say("Known type: the container builds it, with everything it needs, and it travels back.")
        self.travel(token("SomeInternalThing?", YELLOW, 12), fw, ad, con, t=0.5)
        self.travel(token("null", ORANGE, 12), con, ad, fw, t=0.5)
        self.win("Unknown type: answer 'nothing', politely. The framework then uses its own default.")
        self.warn("Throwing an exception here breaks the application at start-up. The contract is: null.")

        self.part()
        root = box("application", GREEN, w=11.6, h=0.8, size=16, sub="clock: one for everyone").move_to([0, 1.2, 0])
        r1 = box("request 1", BLUE, w=5.0, h=1.5, size=16, sub="its own repository").move_to([-3.3, -0.3, 0])
        r2 = box("request 2", BLUE, w=5.0, h=1.5, size=16, sub="its own repository").move_to([3.3, -0.3, 0])
        self.show(root)
        self.say("Some objects exist once for the whole application, like a clock.")
        self.show(r1, r2)
        self.say("Others must exist once PER REQUEST, like a database session. Each request opens a scope.")
        self.play(r1.animate.set_opacity(0.2), run_time=0.5)
        gone = label("request 1 ended: its objects are disposed", 15, ORANGE).next_to(r1, DOWN, buff=0.2)
        self.show(gone)
        self.win("When the request ends, its scope is closed and everything in it is cleaned up.")
        self.warn("Hand out request objects from the application level and they live forever, shared by all users.")

        self.recap([
            "Classic ASP.NET has no container, but a resolver hook to plug one in.",
            "The adapter forwards 'give me this type' to the container.",
            "Unknown type: return null, never throw.",
            "One scope per request; disposing it disposes its objects.",
            "All registrations live in one place: the composition root.",
        ])
