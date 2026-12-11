from lib import *


class M05E1(Ex):
    title = "05 · Exercise 1 · LruCache"
    goal = "A cache with limited room that throws out whatever was used longest ago."

    def story(self):
        cap = label("capacity = 3        most recent  →  least recent", 18, DIM).move_to([0, 1.5, 0])
        self.show(cap)
        slots = [np.array([-2.4, 0.5, 0]), np.array([0, 0.5, 0]), np.array([2.4, 0.5, 0])]
        order = []

        def op(text, key, evict=None, hit=False):
            t = mono(text, 22, YELLOW).move_to([0, -1.0, 0])
            self.show(t, t=0.25)
            anims = []
            if hit:
                mob = next(m for k, m in order if k == key)
                order.remove((key, mob))
            else:
                mob = box(key, BLUE, w=1.9, size=22, font=MONO)
                if evict:
                    old = order.pop()
                    anims.append(FadeOut(old[1], shift=RIGHT * 0.8))
            order.insert(0, (key, mob))
            for i, (_, m) in enumerate(order):
                if m is mob and not hit:
                    m.move_to(slots[i])
                    anims.append(FadeIn(m, shift=DOWN * 0.5))
                else:
                    anims.append(m.animate.move_to(slots[i]))
            self.play(*anims, run_time=0.6)
            if hit: self.flash(mob, GREEN)
            self.wait(0.3)
            self.hide(t, t=0.2)

        op('Set("a", 1)', "a"); op('Set("b", 2)', "b"); op('Set("c", 3)', "c")
        self.say("New and updated keys go to the front.", wait=1.0)
        op('TryGet("a")', "a", hit=True)
        self.say("Reading a key also moves it to the front: it was just used.", wait=1.2)
        op('Set("d", 4)', "d", evict=True)
        self.warn("Full, so the key at the back (b) is evicted.", wait=1.4)
        self.win("Dictionary finds a key fast. LinkedList keeps the order and moves nodes fast.")


class M05E2(Ex):
    title = "05 · Exercise 2 · Numeric.Sum and Average"
    goal = "One method that adds ints, doubles or decimals: generic math."

    def story(self):
        sig = mono("T Sum<T>(IEnumerable<T> values) where T : INumber<T>", 19).move_to([0, 1.5, 0])
        self.show(sig)
        self.say("T is a placeholder for a type. The `where` part says: T must be a number.")
        rows = [("int", "[1, 2, 3]", "6"), ("double", "[1.5, 2.5]", "4.0"), ("decimal", "[0.10m, 0.20m]", "0.30m")]
        g = VGroup()
        for i, (t, vals, res) in enumerate(rows):
            y = 0.55 - i * 0.75
            g.add(VGroup(mono(f"T = {t}", 20, PURPLE).move_to([-4.2, y, 0]), mono(vals, 20).move_to([-0.6, y, 0]), mono("→  " + res, 20, GREEN).move_to([3.3, y, 0])))
        for r in g: self.show(r, t=0.4)
        self.say("Start from T.Zero and use += . The same code works for every numeric type.")
        avg = mono("Average:  total / T.CreateChecked(count)", 19, YELLOW).move_to([0, -1.9, 0])
        self.show(avg)
        self.win("count is an int, so convert it to T before dividing. Empty input throws.")


class M05E3(Ex):
    title = "05 · Exercise 3 · Compose and Memoize"
    goal = "Functions that take functions and return new functions."

    def story(self):
        f = box("first", BLUE, w=1.9, size=20, sub="x => x + 1").move_to([-2.2, 1.0, 0])
        g = box("second", PURPLE, w=1.9, size=20, sub="x => x * 10").move_to([1.2, 1.0, 0])
        a1, a2, a3 = arrow([-4.6, 1.0, 0], f.get_left()), arrow(f, g), arrow(g.get_right(), [3.9, 1.0, 0])
        self.show(f, g, a1, a2, a3)
        self.travel(token("2"), [-4.6, 1.0, 0], f, t=0.4)
        self.travel(token("3"), f, g, t=0.5)
        self.travel(token("30", GREEN), g, [4.3, 1.0, 0], fade=False, t=0.5)
        self.say("Compose(first, second) returns a new function: second(first(x)).")
        slow = box("slow function", ORANGE, w=2.8, size=18).move_to([3.6, -1.0, 0])
        cache = box("cache (Dictionary)", TEAL, w=3.4, size=18).move_to([-0.6, -1.0, 0])
        self.show(cache, slow)
        tok = token("f(5)")
        self.travel(tok, [-4.8, -1.0, 0], cache, slow, t=0.5)
        self.say("First call with 5: not in the cache, so do the slow work and remember the answer.", wait=1.3)
        self.travel(token("f(5)", GREEN), [-4.8, -1.0, 0], cache, t=0.5)
        self.flash(cache, GREEN)
        self.win("Second call with 5: answered from the cache. The slow function is not called.")


class M05E4(Ex):
    title = "05 · Exercise 4 · EventBus"
    goal = "Publishers shout an event. Whoever subscribed to that type hears it."

    def story(self):
        bus = box("EventBus", YELLOW, w=2.6, h=1.2, size=22).move_to([0, 0.2, 0])
        pub = box("Publish(OrderPlaced)", BLUE, w=3.6, size=18, font=MONO).move_to([-4.6, 0.2, 0])
        h1 = box("send email", GREEN, w=2.6, size=18).move_to([4.6, 1.2, 0])
        h2 = box("update stock", GREEN, w=2.6, size=18).move_to([4.6, 0.2, 0])
        h3 = box("on UserSignedUp", BORDER, w=2.6, size=18).move_to([4.6, -0.8, 0])
        self.show(bus, pub, h1, h2, h3, arrow(pub, bus), arrow(bus.get_right(), h1.get_left()), arrow(bus, h2), arrow(bus.get_right(), h3.get_left()))
        self.say("Handlers are stored per event type: typeof(TEvent) is the dictionary key.")
        self.travel(token("OrderPlaced"), pub, bus, t=0.5)
        t1, t2 = token("OrderPlaced"), token("OrderPlaced")
        t1.move_to(bus); t2.move_to(bus)
        self.play(t1.animate.move_to(h1), t2.animate.move_to(h2), run_time=0.6)
        self.play(FadeOut(t1), FadeOut(t2), Indicate(h1, color=GREEN), Indicate(h2, color=GREEN), run_time=0.5)
        self.say("Only the two OrderPlaced handlers run, in the order they subscribed.")
        d = label("subscription.Dispose()", 18, RED).next_to(h1, UP, buff=0.15)
        self.show(d)
        self.play(h1.animate.set_opacity(0.25), run_time=0.4)
        self.win("Subscribe returns an IDisposable. Disposing it unsubscribes that handler.")


class M05E5(Ex):
    title = "05 · Exercise 5 · ParseAll<T>"
    goal = "Parse text into ANY type that knows how to parse itself."

    def story(self):
        sig = mono("List<T> ParseAll<T>(IEnumerable<string> inputs) where T : IParsable<T>", 16).move_to([0, 1.55, 0])
        self.show(sig)
        self.say("IParsable<T> promises a STATIC method: T.TryParse(text, provider, out value).")
        ins = ['"1"', '"x"', '"3"', '"4.5"']
        row = VGroup(*[cell(i, BLUE, 20, w=1.2) for i in ins]).arrange(RIGHT, buff=0.3).move_to([0, 0.55, 0])
        self.show(row)
        gate = box("int.TryParse", YELLOW, w=3.0, size=20, font=MONO).move_to([0, -0.5, 0])
        lt = mono("T = int", 18, PURPLE).next_to(gate, LEFT, buff=0.5)
        self.show(gate, lt)
        out = []
        for i, ok in enumerate([True, False, True, False]):
            if ok:
                c = cell(ins[i].strip('"'), GREEN, 22, w=0.9).move_to([-0.6 + 1.2 * len(out), -1.7, 0])
                self.play(TransformFromCopy(row[i], c), run_time=0.4); out.append(c)
            else:
                self.play(row[i].rect.animate.set_stroke(RED).set_fill(RED, 0.2), run_time=0.25)
        self.say("Text that does not parse is skipped, not thrown.")
        self.win("Call it as ParseAll<double>(...) and the same code uses double.TryParse.")
