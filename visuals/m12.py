from lib import *


class M12E1(Ex):
    title = "12 · Exercise 1 · PaymentService"
    goal = "Write log lines a machine can search: a fixed template plus named values."

    def story(self):
        bad = CodeBlock('logger.LogInformation($"Charging order {order.Id}");', size=15).move_to([0, 1.5, 0])
        self.show(bad)
        out1 = mono('"Charging order 42"        (just text)', 16, RED).move_to([0, 0.75, 0])
        self.show(out1)
        self.warn("With $\"...\" the number is glued into the text. You cannot search by order id.", wait=1.4)
        self.hide(bad, out1)
        good = CodeBlock('logger.LogInformation("Charging order {OrderId} for {Customer}",\n                      order.Id, order.Customer);', size=15).move_to([0, 1.4, 0])
        self.show(good)
        rec = VGroup(cell("template", DIM, 14, w=1.6), cell("Charging order {OrderId} for {Customer}", BLUE, 14, w=5.6)).arrange(RIGHT, buff=0.06).move_to([0, 0.2, 0])
        f1 = VGroup(cell("OrderId", DIM, 14, w=1.6), cell("42", GREEN, 14, w=1.4)).arrange(RIGHT, buff=0.06).next_to(rec, DOWN, buff=0.1, aligned_edge=LEFT)
        f2 = VGroup(cell("Customer", DIM, 14, w=1.6), cell("ada", GREEN, 14, w=1.4)).arrange(RIGHT, buff=0.06).next_to(f1, DOWN, buff=0.1, aligned_edge=LEFT)
        self.play(FadeIn(rec), FadeIn(f1), FadeIn(f2), run_time=0.6)
        self.say("A template keeps the values as separate fields: OrderId = 42 is now searchable.")
        lv = VGroup(box("Information", BLUE, w=2.6, size=15, sub="normal events"), box("Warning", YELLOW, w=2.6, size=15, sub="declined: expected, but odd"), box("Error", RED, w=2.6, size=15, sub="we failed")).arrange(RIGHT, buff=0.3).move_to([0, -1.75, 0])
        self.hide(f1, f2, rec, t=0.2); self.show(lv)
        self.win("Declined payment: LogWarning(ex, template, ...). The exception goes FIRST, as an object.")


class M12E2(Ex):
    title = "12 · Exercise 2 · CorrelationScope.RunAsync"
    goal = "Stamp every log line written during one operation with the same id."

    def story(self):
        code = CodeBlock("""
using (logger.BeginScope(new Dictionary<string, object>
       { ["CorrelationId"] = correlationId }))
{
    await action();
}""", size=15).move_to([-3.2, 0.3, 0])
        self.show(code)
        frame = RoundedRectangle(corner_radius=0.15, width=5.6, height=2.3, stroke_color=PURPLE, stroke_width=2.5, fill_color=PURPLE, fill_opacity=0.06).move_to([3.5, 0.3, 0])
        ft = label("scope: CorrelationId = abc123", 15, PURPLE).move_to(frame.get_top() + DOWN * 0.25)
        self.focus(code, 0, 1)
        self.play(Create(frame), FadeIn(ft), run_time=0.5)
        lines = VGroup(*[mono(t, 14, FG) for t in ["Validating order", "Charging card", "Sending receipt"]]).arrange(DOWN, buff=0.22, aligned_edge=LEFT).move_to([2.6, 0.1, 0])
        tags = VGroup(*[mono("abc123", 13, PURPLE).next_to(l, RIGHT, buff=0.3) for l in lines])
        for l, t in zip(lines, tags):
            self.play(FadeIn(l, shift=RIGHT * 0.2), FadeIn(t), run_time=0.3)
        self.say("Code inside does not pass the id around. The scope adds it to every line.")
        self.focus(code, 4, color=ORANGE)
        self.play(FadeOut(frame), FadeOut(ft), run_time=0.4)
        self.win("using ends the scope when the block ends, even if action() throws.")


class M12E3(Ex):
    title = "12 · Exercise 3 · InventoryLog.StockLow"
    goal = "Let the compiler write the fastest possible logging code for you."

    def story(self):
        code = CodeBlock("""
[LoggerMessage(EventId = 1001, Level = LogLevel.Warning,
    Message = "Stock low for {Sku}: {Remaining} left")]
public static partial void StockLow(
    this ILogger logger, string sku, int remaining);""", size=15).move_to([0, 1.0, 0])
        self.show(code)
        self.say("You declare a partial method with no body. An attribute describes the log line.")
        gen = box("source generator", PURPLE, w=3.4, size=16, sub="runs during the build").move_to([-3.2, -1.0, 0])
        out = box("generated method body", GREEN, w=4.2, size=16, sub="checks IsEnabled, no boxing, no parsing").move_to([2.6, -1.0, 0])
        self.show(gen, arrow(gen, out), out)
        self.say("At build time the generator writes the body. Module 17 shows how generators work.")
        self.focus(code, 2, 3)
        self.win("Call it like any method: logger.StockLow(\"A-1\", 3). Names in {} match the parameters.")


class M12E4(Ex):
    title = "12 · Exercise 4 · OrderMetrics"
    goal = "Count things and measure sizes, so dashboards and alerts have numbers."

    def story(self):
        c1 = box("orders.processed", BLUE, w=3.4, size=16, font=MONO, sub="Counter: only goes up").move_to([-3.6, 1.2, 0])
        h1 = box("orders.value", ORANGE, w=3.4, size=16, font=MONO, sub="Histogram: spread of values").move_to([3.4, 1.2, 0])
        self.show(c1, h1)
        ok = Rectangle(width=0.9, height=0.05, color=GREEN, fill_opacity=0.8).move_to([-4.3, -1.3, 0], aligned_edge=DOWN)
        fail = Rectangle(width=0.9, height=0.05, color=RED, fill_opacity=0.8).move_to([-2.9, -1.3, 0], aligned_edge=DOWN)
        lo = label("status=ok", 14, GREEN).next_to(ok, DOWN, buff=0.12); lf = label("status=failed", 14, RED).next_to(fail, DOWN, buff=0.12)
        self.show(ok, fail, lo, lf)
        bars = VGroup(*[Rectangle(width=0.5, height=0.05, color=ORANGE, fill_opacity=0.7).move_to([2.2 + i * 0.6, -1.3, 0], aligned_edge=DOWN) for i in range(5)])
        hl = label("order total, in buckets", 14, ORANGE).next_to(bars, DOWN, buff=0.12)
        self.show(bars, hl)
        self.say("Processed(total): counter +1 tagged status=ok, and the total recorded in the histogram.")
        for h, bi in [(0.5, 1), (0.9, 2), (1.3, 2)]:
            self.play(ok.animate.stretch_to_fit_height(h).move_to([-4.3, -1.3, 0], aligned_edge=DOWN), bars[bi].animate.stretch_to_fit_height(bars[bi].height + 0.45).move_to([2.2 + bi * 0.6, -1.3, 0], aligned_edge=DOWN), run_time=0.3)
        self.play(fail.animate.stretch_to_fit_height(0.45).move_to([-2.9, -1.3, 0], aligned_edge=DOWN), run_time=0.3)
        self.say("Failed(): the SAME counter, tagged status=failed. One metric, sliced by a tag.")
        self.win("Create the meter from IMeterFactory so tests and DI can observe it.")


class M12E5(Ex):
    title = "12 · Exercise 5 · OrderTracing.TraceAsync"
    goal = "Record how long a step took and whether it worked, as a span in a trace."

    def story(self):
        ln = Lanes(["request", "TraceAsync", "database"], total=10, x0=-3.0, top=1.4, gap=0.85)
        self.show(ln)
        a = ln.bar(0, 0, 10, "POST /orders", BORDER)
        b = ln.bar(1, 1.5, 8, "span: charge-order   order.id = 42", BLUE)
        c = ln.bar(2, 3, 6.5, "INSERT", PURPLE)
        self.grow(a, t=0.5); self.grow(b, t=0.5); self.grow(c, t=0.4)
        self.say("A trace is a tree of spans. Each span has a name, a start, an end, and tags.")
        code = CodeBlock("""
using var activity = Source.StartActivity(operation);
activity?.SetTag("order.id", orderId);""", size=14).move_to([0, -1.65, 0])
        self.show(code)
        self.say("StartActivity returns null when nobody is listening. Hence the ?. everywhere.", color=ORANGE)
        self.play(b[0].animate.set_stroke(RED).set_fill(RED, 0.3), run_time=0.4)
        self.say("If the work throws: SetStatus(Error, ex.Message), then throw; so the caller still sees it.", color=RED)
        self.win("using stops the span on success AND on failure. Success sets status Ok.")
