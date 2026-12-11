from lib import *


class M02E1(Ex):
    title = "02 · Exercise 1 · Money"
    goal = "A value object: two Money values with the same contents are equal, and adding makes a new one."

    def story(self):
        a = box("10.00 EUR", GREEN, w=2.4, font=MONO).move_to([-4.2, 0.6, 0])
        plus = mono("+", 30).move_to([-2.5, 0.6, 0])
        b = box("5.50 EUR", GREEN, w=2.4, font=MONO).move_to([-0.8, 0.6, 0])
        eq = mono("=", 30).move_to([0.9, 0.6, 0])
        c = box("15.50 EUR", YELLOW, w=2.6, font=MONO).move_to([2.9, 0.6, 0])
        self.show(a, plus, b)
        self.say("Same currency: add the amounts.")
        self.show(eq, c)
        self.say("The result is a NEW Money. The two originals are untouched.")
        d = box("5.00 USD", PURPLE, w=2.4, font=MONO).move_to(b)
        self.play(FadeOut(b), FadeOut(c), FadeOut(eq), FadeIn(d), run_time=0.4)
        err = label("InvalidOperationException", 22, RED).move_to([3.2, 0.6, 0])
        self.play(FadeIn(err), Wiggle(d, scale_value=1.05, rotation_angle=0.01 * TAU), run_time=0.6)
        self.warn("Euros plus dollars has no meaning, so refuse instead of guessing.")
        code = mono("return this with { Amount = Amount + other.Amount };", 19).move_to([0, -1.3, 0])
        self.show(code)
        self.win("`with` copies the record and changes only the fields you name.")


class M02E2(Ex):
    title = "02 · Exercise 2 · Geometry.Area"
    goal = "One switch expression that asks \"which kind of shape is this?\""

    def story(self):
        code = CodeBlock("""
return shape switch
{
    Circle c    => Math.PI * c.Radius * c.Radius,
    Rectangle r => r.Width * r.Height,
    Triangle t  => t.Base * t.Height / 2,
    _           => throw new ArgumentException(...),
};""", size=17).move_to([-2.4, -0.3, 0])
        self.show(code)
        circ = Circle(radius=0.7, color=BLUE, fill_opacity=0.2).move_to([4.7, 0.3, 0])
        rect = Rectangle(width=1.8, height=1.1, color=GREEN, fill_opacity=0.2).move_to(circ)
        tri = Triangle(color=ORANGE, fill_opacity=0.2).scale(0.8).move_to(circ)
        res = [mono("π · r · r", 20, BLUE), mono("w · h", 20, GREEN), mono("base · height / 2", 18, ORANGE)]
        cur = None
        for i, (shape, r) in enumerate(zip([circ, rect, tri], res)):
            r.move_to([4.7, -1.1, 0])
            if cur: self.hide(*cur, t=0.25)
            self.show(shape, t=0.3)
            self.focus(code, 2 + i)
            self.show(r, t=0.3)
            self.wait(0.8)
            cur = (shape, r)
        self.say("Each row checks the runtime type and gives it a name you can use on the right.")
        self.focus(code, 5, color=RED)
        self.win("The _ row catches any shape added later, loudly, instead of returning 0.")


class M02E3(Ex):
    title = "02 · Exercise 3 · Patterns.Describe"
    goal = "Type, comparison, property and list patterns in one switch. First match wins."

    def story(self):
        code = CodeBlock("""
null                     => "null",
int and > 0              => "positive int",
int                      => "non-positive int",
string { Length: 0 }     => "empty string",
string s                 => $"string({s.Length})",
int[] and []             => "empty list",
int[] and [var x]        => $"single:{x}",
int[] and [var a, .., var z] => $"list:{a}..{z}",
_                        => "unknown",""", size=15).move_to([-2.2, -0.45, 0])
        self.show(code)
        v_lbl = mono("value", 18, DIM).move_to([4.9, 1.0, 0])
        r_lbl = mono("result", 18, DIM).move_to([4.9, -0.6, 0])
        self.show(v_lbl, r_lbl, t=0.3)
        prev = []
        for val, line, res in [("42", 1, '"positive int"'), ("-3", 2, '"non-positive int"'), ('""', 3, '"empty string"'),
                               ('"hey"', 4, '"string(3)"'), ("[7]", 6, '"single:7"'), ("[1, 2, 9]", 7, '"list:1..9"'), ("3.5", 8, '"unknown"')]:
            v = mono(val, 24, YELLOW).move_to([4.9, 0.45, 0])
            r = mono(res, 18, GREEN).move_to([4.9, -1.15, 0])
            self.play(*[FadeOut(p) for p in prev], FadeIn(v), run_time=0.3)
            self.focus(code, line, t=0.3)
            self.show(r, t=0.25)
            self.wait(0.55)
            prev = [v, r]
        self.win("Order matters: `int and > 0` must sit above plain `int`.")


class M02E4(Ex):
    title = "02 · Exercise 4 · Nulls.CityOf"
    goal = "Walk a chain of things that might be missing, without a single `if`."

    def story(self):
        expr = mono('person?.Address?.City ?? "Unknown"', 24).move_to([0, 1.5, 0])
        self.show(expr)
        self.say("?. means: if the thing on the left is null, stop and give null.")

        def run(y, vals, result, ok):
            boxes = VGroup(*[box(v, GREEN if v != "null" else RED, w=2.3, size=18, font=MONO) for v in vals]).arrange(RIGHT, buff=0.6).move_to([-1.2, y, 0])
            arrs = VGroup(*[arrow(boxes[i], boxes[i + 1]) for i in range(len(vals) - 1)])
            res = mono(result, 20, GREEN if ok else ORANGE).next_to(boxes, RIGHT, buff=0.7)
            self.show(boxes, arrs, t=0.4)
            self.show(res, t=0.3)
            self.wait(0.5)

        run(0.45, ["person", "Address", '"Oslo"'], '"Oslo"', True)
        run(-0.6, ["person", "Address", "null"], '"Unknown"', False)
        run(-1.65, ["person", "null"], '"Unknown"', False)
        self.say("?? means: if the left side ended up null, use the right side instead.")
        self.win("Three possible gaps, one expression, no crash.")


class M02E5(Ex):
    title = "02 · Exercise 5 · Nulls.NameLengths"
    goal = "Filter out the missing values, and make the compiler believe you."

    def story(self):
        names = ['"Ada"', "null", '"  "', '"Linus"', '""']
        row = VGroup(*[cell(n, BLUE if n not in ("null", '"  "', '""') else RED, 20, w=1.5) for n in names]).arrange(RIGHT, buff=0.2).move_to([0, 1.1, 0])
        self.show(row)
        self.say("string? means \"text or null\". You may not call .Length on it yet.")
        gate = box("!string.IsNullOrWhiteSpace(name)", YELLOW, w=6.2, size=18, font=MONO).move_to([0, -0.1, 0])
        self.show(gate)
        self.say("After this check the compiler knows the name is real text.")
        out = []
        for i, n in enumerate(names):
            if n in ("null", '"  "', '""'):
                self.play(row[i].animate.set_opacity(0.25), run_time=0.2)
            else:
                c = cell(len(n) - 2, GREEN, 22, w=0.9).move_to([-0.7 + 1.4 * len(out), -1.4, 0])
                self.play(TransformFromCopy(row[i], c), run_time=0.45)
                out.append(c)
        self.win("Result: [3, 5]. Nulls and blanks are gone, order is kept.")


class M02E6(Ex):
    title = "02 · Exercise 6 · Hr.Promote"
    goal = "Non-destructive update: make a changed copy, leave the original alone."

    def story(self):
        def card(title, lines, color, x):
            r = RoundedRectangle(corner_radius=0.15, width=4.6, height=2.3, stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=0.08).move_to([x, 0, 0])
            t = label(title, 18, color).next_to(r, UP, buff=0.12)
            body = VGroup(*[mono(l, 20) for l in lines]).arrange(DOWN, buff=0.22, aligned_edge=LEFT).move_to(r)
            return VGroup(r, t, body)

        old = card("employee (original)", ['Name   = "Ada"', "Level  = 2", "Salary = 5000"], BLUE, -3.4)
        self.show(old)
        code = mono("employee with { Level = ..., Salary = ... }", 18, YELLOW).move_to([0, 1.75, 0])
        self.show(code)
        new = card("the returned copy", ['Name   = "Ada"', "Level  = 3", "Salary = 5500"], GREEN, 3.4)
        self.play(TransformFromCopy(old, new), run_time=0.9)
        self.flash(new[2][1]); self.flash(new[2][2])
        self.say("Level went up by 1 and Salary by 10%. Name was copied as it was.")
        self.flash(old[0], color=BLUE)
        self.win("The original still says Level 2. Nobody holding it gets surprised.")


class M02E7(Ex):
    title = "02 · Exercise 7 · Flags"
    goal = "Several yes/no permissions packed into one number, one bit each."

    def story(self):
        names = ["Admin", "Delete", "Write", "Read"]
        heads = VGroup(*[mono(f"{n}", 16, DIM) for n in names]).arrange(RIGHT, buff=0.55).move_to([1.6, 1.5, 0])

        def bits(text, pattern, y, color):
            l = mono(text, 18, FG)
            l.move_to([-3.6, y, 0], aligned_edge=LEFT) if False else l.move_to([-3.2, y, 0])
            cs = VGroup(*[cell(b, color if b == "1" else BORDER, 20, w=0.7).move_to([heads[i].get_x(), y, 0]) for i, b in enumerate(pattern)])
            return VGroup(l, cs)

        g = bits("granted  = Read | Write", "0011", 0.75, GREEN)
        r = bits("required = Read | Delete", "0101", 0.0, BLUE)
        self.show(heads, g, r)
        self.say("& keeps a bit only where BOTH rows have a 1.")
        a = bits("granted & required", "0001", -0.85, YELLOW)
        self.show(a)
        self.warn("0001 is not the same as required (0101): Delete is missing. HasAll = false.")
        self.hide(r, a)
        t = bits("toRevoke = Write", "0010", 0.0, RED)
        n = bits("~toRevoke (flip bits)", "1101", -0.85, ORANGE)
        self.show(t)
        self.show(n)
        res = bits("granted & ~toRevoke", "0001", -1.7, GREEN)
        self.show(res)
        self.win("Revoke: AND with the flipped mask switches exactly those bits off.")
