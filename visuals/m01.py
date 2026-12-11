from lib import *


class M01E1(Ex):
    title = "01 · Exercise 1 · FizzBuzz"
    goal = "Pick an answer by matching on two remainders at once."

    def story(self):
        code = CodeBlock("""
return (n % 3, n % 5) switch
{
    (0, 0) => "FizzBuzz",
    (0, _) => "Fizz",
    (_, 0) => "Buzz",
    _      => n.ToString(),
};""", size=20).move_to([-3.1, -0.4, 0])
        self.show(code)
        self.say("% gives the remainder. Remainder 0 means \"divides evenly\".")

        n_lbl = mono("n = ", 26, DIM)
        pair_lbl = mono("(n % 3, n % 5) = ", 22, DIM)
        VGroup(n_lbl).move_to([2.6, 1.0, 0])
        pair_lbl.move_to([2.9, 0.1, 0])
        out_lbl = mono("result = ", 22, DIM).move_to([2.35, -0.9, 0])
        self.show(n_lbl, pair_lbl, out_lbl, t=0.3)

        prev = []
        for n, line, result in [(9, 3, '"Fizz"'), (10, 4, '"Buzz"'), (15, 2, '"FizzBuzz"'), (7, 5, '"7"')]:
            a = mono(str(n), 26, YELLOW).next_to(n_lbl, RIGHT, buff=0.25)
            b = mono(f"({n % 3}, {n % 5})", 22, FG).next_to(pair_lbl, RIGHT, buff=0.25)
            c = mono(result, 22, GREEN).next_to(out_lbl, RIGHT, buff=0.25)
            self.play(*[FadeOut(p) for p in prev], FadeIn(a), FadeIn(b), run_time=0.35)
            self.focus(code, line)
            self.play(FadeIn(c, shift=LEFT * 0.2), run_time=0.3)
            self.wait(0.7)
            prev = [a, b, c]
        self.say("Rows are tried top to bottom. _ means \"anything\". The first match wins.")
        self.win("So the most specific row, (0, 0), must come first.")


class M01E2(Ex):
    title = "01 · Exercise 2 · WordFrequency"
    goal = "Count how many times each word appears, ignoring upper and lower case."

    def story(self):
        words = ["The", "cat", "the", "hat", "CAT", "the"]
        row = cells(words, BLUE, 22).move_to([0, 1.35, 0])
        self.show(row)
        self.say("Split the text into words. Lower-case each one so \"The\" and \"the\" are the same key.")

        head = mono("Dictionary<string, int>", 20, DIM).move_to([0, 0.35, 0])
        self.show(head, t=0.3)
        slots, counts, order = {}, {}, []
        for i, w in enumerate(words):
            key = w.lower()
            tok = token(key)
            if key not in slots:
                order.append(key)
                k = cell(key, TEAL, 22, w=1.3)
                v = cell(0, GREEN, 22, w=0.7)
                pair = VGroup(k, v).arrange(RIGHT, buff=0.06)
                pair.move_to([-3.2 + 3.2 * (len(order) - 1), -0.7, 0])
                slots[key], counts[key] = (pair, v), 0
                self.play(row[i].rect.animate.set_fill(YELLOW, 0.35), run_time=0.15)
                self.travel(tok, row[i], pair, t=0.4)
                self.show(pair, t=0.25)
            else:
                self.play(row[i].rect.animate.set_fill(YELLOW, 0.35), run_time=0.15)
                self.travel(tok, row[i], slots[key][0], t=0.4)
            counts[key] += 1
            pair, v = slots[key]
            new_v = cell(counts[key], GREEN, 22, w=0.7).move_to(v)
            self.play(Transform(v, new_v), run_time=0.25)
        self.say("Seen before? Add 1.  New word? Start at 0, then add 1.")
        code = mono("counts[key] = counts.GetValueOrDefault(key) + 1;", 20).move_to([0, -2.1, 0])
        self.show(code)
        self.win("GetValueOrDefault returns 0 for a missing key, so one line handles both cases.")


class M01E3(Ex):
    title = "01 · Exercise 3 · TryParsePoint"
    goal = "The Try pattern: return true or false, and hand back the value through `out`."

    def story(self):
        sig = mono("bool TryParsePoint(string? input, out (int X, int Y) point)", 19).move_to([0, 1.55, 0])
        self.show(sig)
        self.say("No exception for bad input. The caller just checks the bool.")

        steps = ["not null?", "split on ','", "exactly 2 parts?", "both are ints?"]
        gates = VGroup(*[box(s, BLUE, w=2.5, size=18) for s in steps]).arrange(RIGHT, buff=0.7).move_to([0, 0.3, 0])
        arrows = VGroup(*[arrow(gates[i], gates[i + 1]) for i in range(3)])
        self.show(gates, arrows)

        def run(text, fail_at, result):
            inp = mono(f'input = {text}', 22, YELLOW).move_to([0, -0.85, 0])
            self.show(inp, t=0.3)
            for i, g in enumerate(gates):
                if i == fail_at:
                    self.recolor(g, RED, t=0.25)
                    break
                self.recolor(g, GREEN, t=0.25)
            out = mono(result, 22, RED if fail_at is not None else GREEN).move_to([0, -1.75, 0])
            self.show(out, t=0.3)
            self.wait(1.0)
            self.play(FadeOut(inp), FadeOut(out), *[g.rect.animate.set_stroke(BLUE).set_fill(BLUE, 0.14) for g in gates], run_time=0.35)

        run('"3, -4"', None, "return true    point = (3, -4)")
        run('"3;4"', 2, "return false   point = default (0, 0)")
        run('"x,4"', 3, "return false   point = default (0, 0)")
        self.say("An out parameter must be assigned on every path, so set it to default first.")
        self.win("int.TryParse is the same pattern. You are building on top of it.")


class M01E4(Ex):
    title = "01 · Exercise 4 · LastN"
    goal = "Slice the end of an array with a range."

    def story(self):
        xs = [10, 20, 30, 40, 50]
        row = cells(xs, BLUE, 24, w=0.9).move_to([0, 0.9, 0])
        front = VGroup(*[mono(str(i), 16, DIM).next_to(c, UP, buff=0.12) for i, c in enumerate(row)])
        back = VGroup(*[mono(f"^{len(xs) - i}", 16, ORANGE).next_to(c, DOWN, buff=0.12) for i, c in enumerate(row)])
        self.show(row, front)
        self.say("Indexes count from the front, starting at 0.")
        self.show(back)
        self.say("^ counts from the end.  ^1 is the last item, ^2 the one before it.")

        expr = mono("xs[^2..]", 26, YELLOW).move_to([0, -0.75, 0])
        brace = SurroundingRectangle(VGroup(row[3], row[4]), color=YELLOW, buff=0.08, corner_radius=0.12)
        self.show(expr)
        self.play(Create(brace), run_time=0.5)
        self.say("xs[^2..] means: start 2 from the end, go to the end.")
        res = mono("[40, 50]", 26, GREEN).next_to(expr, DOWN, buff=0.3)
        self.show(res)
        self.wait(0.6)
        self.say("Edge cases: n <= 0 gives an empty array. n >= Length gives everything.", color=ORANGE)
        self.win("Handle the two edge cases first, then the range does the rest.")


class M01E5(Ex):
    title = "01 · Exercise 5 · Swap with ref"
    goal = "`ref` hands the method your variable itself, not a copy of its value."

    def story(self):
        def var(name, value, color, x, y):
            b = box(str(value), color, w=1.3, h=0.8, size=26, font=MONO)
            n = mono(name, 20, DIM).next_to(b, UP, buff=0.12)
            g = VGroup(b, n).move_to([x, y, 0])
            g.b = b
            return g

        cap1 = label("Without ref: the method gets copies", 20, RED).move_to([-3.4, 1.55, 0])
        a1, b1 = var("a", 1, BLUE, -4.5, 0.55), var("b", 2, PURPLE, -2.3, 0.55)
        ca, cb = var("copy of a", 1, BLUE, -4.5, -1.25), var("copy of b", 2, PURPLE, -2.3, -1.25)
        self.show(cap1, a1, b1)
        self.play(TransformFromCopy(a1.b, ca.b), TransformFromCopy(b1.b, cb.b), FadeIn(ca[1]), FadeIn(cb[1]), run_time=0.6)
        self.play(ca.b.animate.move_to(cb.b), cb.b.animate.move_to(ca.b), run_time=0.6)
        self.warn("The copies were swapped. The caller's a and b never changed.", wait=1.4)

        cap2 = label("With ref: the method works on your variables", 20, GREEN).move_to([3.3, 1.55, 0])
        a2, b2 = var("a", 1, BLUE, 2.2, 0.55), var("b", 2, PURPLE, 4.4, 0.55)
        code = mono("(a, b) = (b, a);", 22).move_to([3.3, -1.25, 0])
        self.show(cap2, a2, b2)
        self.show(code)
        self.play(a2.b.animate.move_to(b2.b), b2.b.animate.move_to(a2.b), run_time=0.7)
        self.win("Swap(ref a, ref b): the caller now sees a = 2, b = 1.")


class M01E6(Ex):
    title = "01 · Exercise 6 · Truncate"
    goal = "An extension method: add your own method to a type you do not own."

    def story(self):
        sig = mono("public static string Truncate(this string value, int maxLength)", 18).move_to([0, 1.5, 0])
        self.show(sig)
        self.say("`this` on the first parameter lets you call it like a method:  text.Truncate(8)")

        text = "hello world"
        row = cells(list(text.replace(" ", "·")), BLUE, 22, w=0.6, buff=0.06).move_to([0, 0.35, 0])
        self.show(row)
        limit = Line(UP * 0.55, DOWN * 0.55, color=YELLOW, stroke_width=4).move_to([(row[7].get_right()[0] + row[8].get_left()[0]) / 2, 0.35, 0])
        lim_lbl = mono("maxLength = 8", 18, YELLOW).next_to(limit, UP, buff=0.1)
        self.show(limit, lim_lbl)
        self.say("11 characters, but only 8 are allowed.")
        self.play(*[FadeOut(row[i]) for i in range(8, 11)], run_time=0.4)
        ell = cell("…", ORANGE, 22, w=0.6).move_to(row[7])
        self.play(FadeOut(row[7]), FadeIn(ell), run_time=0.4)
        self.say("Keep maxLength - 1 characters, then add the ellipsis: still 8 in total.")
        res = mono('"hello w…"', 24, GREEN).move_to([0, -1.0, 0])
        self.show(res)
        self.say('Short text is returned unchanged:  "hi".Truncate(8) == "hi"', color=ORANGE)
        self.win("maxLength < 1 makes no sense, so throw ArgumentOutOfRangeException.")


class M01E7(Ex):
    title = "01 · Exercise 7 · StockItem"
    goal = "A class that protects its own rules, so it can never hold nonsense."

    def story(self):
        item = RoundedRectangle(corner_radius=0.2, width=5.0, height=2.6, stroke_color=BLUE, stroke_width=2.5, fill_color=BLUE, fill_opacity=0.08).move_to([-3.4, -0.5, 0])
        name = mono('Name      "Widget"', 20).move_to(item.get_center() + UP * 0.85)
        q_lbl = mono("Quantity  ", 20).move_to(item.get_center() + LEFT * 0.75 + UP * 0.25)
        q = mono("0", 20, GREEN).next_to(q_lbl, RIGHT, buff=0.3)
        s_lbl = mono("IsInStock ", 20).move_to(item.get_center() + LEFT * 0.75 + DOWN * 0.35)
        s = mono("false", 20, RED).next_to(s_lbl, RIGHT, buff=0.3)
        lock = label("private set: only the class changes it", 15, DIM).move_to(item.get_center() + DOWN * 0.95)
        self.show(item, name, q_lbl, q, s_lbl, s, lock)
        self.say("Outside code can read Quantity but cannot assign it. It must ask.")

        def call(text, ok, new_q=None, err=None):
            c = mono(text, 22, FG).move_to([3.3, 0.6, 0])
            arr = arrow([1.6, 0.6, 0], item.get_right() + UP * 0.6, color=GREEN if ok else RED)
            self.show(c, t=0.3)
            self.play(GrowArrow(arr), run_time=0.35)
            nonlocal q, s
            if ok:
                nq = mono(str(new_q), 20, GREEN).move_to(q, aligned_edge=LEFT)
                ns = mono("true" if new_q > 0 else "false", 20, GREEN if new_q > 0 else RED).move_to(s, aligned_edge=LEFT)
                self.play(Transform(q, nq), Transform(s, ns), run_time=0.35)
                self.wait(0.5)
                self.hide(c, arr)
            else:
                e = label(err, 18, RED).move_to([3.3, -0.2, 0])
                self.play(FadeIn(e), Wiggle(item, scale_value=1.02, rotation_angle=0.01 * TAU), run_time=0.5)
                self.wait(0.9)
                self.hide(c, arr, e)

        call("item.Add(5)", True, 5)
        call("item.Remove(2)", True, 3)
        call("item.Remove(10)", False, err="InvalidOperationException\nonly 3 in stock")
        call("item.Add(-1)", False, err="ArgumentOutOfRangeException\nn must be > 0")
        self.win("Every change goes through a method that checks the rules first.")
