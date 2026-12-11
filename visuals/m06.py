from lib import *


class M06E1(Ex):
    title = "06 · Exercise 1 · Result<T>"
    goal = "A box that holds EITHER a value OR an error message. Never both, never neither."

    def story(self):
        def track(y, start, color_start):
            a = box(start, color_start, w=2.5, size=18, font=MONO).move_to([-4.6, y, 0])
            return a

        ok = track(0.9, "Ok(21)", GREEN); bad = track(-0.6, 'Fail("no age")', RED)
        self.show(ok, bad)
        m1 = box("Map(x => x * 2)", BLUE, w=3.0, size=17, font=MONO).move_to([-0.9, 0.15, 0])
        self.show(m1)
        ok2 = box("Ok(42)", GREEN, w=2.0, size=18, font=MONO).move_to([2.6, 0.9, 0])
        bad2 = box('Fail("no age")', RED, w=2.5, size=18, font=MONO).move_to([2.6, -0.6, 0])
        self.play(GrowArrow(arrow(ok.get_right(), ok2.get_left(), color=GREEN)), FadeIn(ok2), run_time=0.6)
        self.say("Map on a success: apply the function to the value inside.")
        self.play(GrowArrow(arrow(bad.get_right(), bad2.get_left(), color=RED)), FadeIn(bad2), run_time=0.6)
        self.say("Map on a failure: the function is skipped and the error is passed along.")
        self.say("Bind is the same, for a next step that can itself fail (it returns a Result).", color=ORANGE)
        mt = mono('result.Match(v => $"ok {v}", e => $"error: {e}")', 18, YELLOW).move_to([0, -1.9, 0])
        self.show(mt)
        self.win("Match makes the caller write both branches. Forgetting the error is impossible.")


class M06E2(Ex):
    title = "06 · Exercise 2 · Signup.ParseAge"
    goal = "Bad user input is expected, so report it as a value instead of throwing."

    def story(self):
        gates, arrs = chain(["blank?", "a whole number?", "0 to 150?"], BLUE, w=2.9, buff=0.8, size=18)
        VGroup(gates, arrs).move_to([0, 1.0, 0])
        self.show(gates, arrs)
        fails = ['Fail("Age is required")', 'Fail("Age must be a number")', 'Fail("Age must be between 0 and 150")']
        for text, stop, in [('""', 0), ('"abc"', 1), ('"999"', 2), ('"42"', None)]:
            inp = mono(f"input = {text}", 22, YELLOW).move_to([0, -0.2, 0])
            self.show(inp, t=0.25)
            for i, g in enumerate(gates):
                if i == stop:
                    self.recolor(g, RED, t=0.2); break
                self.recolor(g, GREEN, t=0.2)
            res = mono(fails[stop] if stop is not None else "Ok(42)", 20, RED if stop is not None else GREEN).move_to([0, -1.2, 0])
            self.show(res, t=0.25); self.wait(0.8)
            self.play(FadeOut(inp), FadeOut(res), *[g.rect.animate.set_stroke(BLUE).set_fill(BLUE, 0.14) for g in gates], run_time=0.3)
        self.win("Check in order and return at the first problem: three guard clauses, one success.")


class M06E3(Ex):
    title = "06 · Exercise 3 · TempFile"
    goal = "If you create a resource, you own it, and you must release it exactly once."

    def story(self):
        code = CodeBlock("""
using (var temp = new TempFile())
{
    File.WriteAllText(temp.Path, "hi");
}   // Dispose() runs here, always""", size=18).move_to([-2.9, 0.2, 0])
        self.show(code)
        disk = box("temp folder", BORDER, w=3.2, h=2.2, size=16).move_to([4.2, 0.2, 0])
        disk.text.move_to(disk.rect.get_top() + DOWN * 0.3)
        f = box("m06-1a2b.tmp", GREEN, w=2.6, size=16, font=MONO).move_to([4.2, -0.1, 0])
        self.show(disk)
        self.focus(code, 0); self.play(FadeIn(f, scale=0.7), run_time=0.4)
        self.say("The constructor creates the file. From now on this object is responsible for it.")
        self.focus(code, 2); self.say("Use it while it is alive.", wait=0.9)
        self.focus(code, 3); self.play(FadeOut(f, scale=0.7), run_time=0.4)
        self.say("Leaving the using block calls Dispose(), even if an exception was thrown inside.")
        self.say("Dispose twice? Do nothing the second time. Path after Dispose? ObjectDisposedException.", color=ORANGE)
        self.win("A _disposed flag gives you both rules.")


class M06E4(Ex):
    title = "06 · Exercise 4 · CompositeDisposable"
    goal = "Clean up many things as one, in reverse order, even if some clean-ups fail."

    def story(self):
        names = ["connection", "transaction", "file"]
        stack = VGroup(*[box(n, BLUE, w=3.0, size=20) for n in reversed(names)]).arrange(DOWN, buff=0.12).move_to([-3.6, -0.2, 0])
        lbl = label("added first at the bottom", 16, DIM).next_to(stack, DOWN, buff=0.15)
        for b in reversed(stack): self.play(FadeIn(b, shift=DOWN * 0.3), run_time=0.3)
        self.show(lbl, t=0.2)
        self.say("Things added later often depend on things added earlier.")
        log = VGroup()
        for i, (b, ok) in enumerate(zip(stack, [True, False, True])):
            t = mono(f"{b.text.text}.Dispose()  " + ("✓" if ok else "✗ throws"), 18, GREEN if ok else RED).move_to([2.6, 0.7 - i * 0.6, 0])
            self.play(b.animate.set_opacity(0.25), FadeIn(t), run_time=0.45)
            log.add(t)
        self.say("Last in, first out. A failure is remembered, and the rest are STILL disposed.")
        agg = label("then: throw ONE AggregateException with every failure", 18, ORANGE).move_to([2.6, -1.5, 0])
        self.show(agg)
        self.win("One bad Dispose must never leak the other resources.")


class M06E5(Ex):
    title = "06 · Exercise 5 · Safe.OrFallback and Save"
    goal = "Catch only what you can handle. Translate low-level errors at the boundary."

    def story(self):
        code = CodeBlock("""
try { return operation(); }
catch (TransientException ex) when (ex.IsRetryable)
{
    return fallback;
}""", size=17).move_to([-3.2, 0.5, 0])
        self.show(code)
        rows = [("TransientException, retryable", "caught → fallback", GREEN), ("TransientException, not retryable", "escapes", RED), ("any other exception", "escapes", RED)]
        g = VGroup(*[VGroup(label(a, 16), label(b, 16, c)).arrange(RIGHT, buff=0.35) for a, b, c in rows]).arrange(DOWN, buff=0.3, aligned_edge=LEFT).move_to([3.3, 0.5, 0])
        self.focus(code, 1)
        for r in g: self.show(r, t=0.4)
        self.say("The `when` filter runs before the catch is chosen. If false, it is as if there were no catch.")
        self.hide(code, code._bar, g)
        lo = box("IOException", RED, w=3.0, size=18, sub="disk full").move_to([-3.6, 0.3, 0])
        hi = box("StorageException", ORANGE, w=4.2, size=18, sub="Could not save 'report'").move_to([2.6, 0.3, 0])
        inner = label("InnerException keeps the original", 16, DIM).next_to(hi, DOWN, buff=0.2)
        self.show(lo)
        self.play(FadeIn(arrow(lo, hi, text="wrap")), FadeIn(hi), run_time=0.6)
        self.show(inner)
        self.win("Callers see an error in THEIR terms, and the real cause is still attached.")
