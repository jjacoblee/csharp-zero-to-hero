"""The banner and the trailer at the top of the repository README.

    manim render -qh -r 1600,900 -s visuals/trailer.py Banner      # a still; cropped to docs/media/banner.png
    manim render -qm -r 1280,720 --fps 24 visuals/trailer.py Trailer

visuals/render_trailer.sh does both and writes docs/media/.
"""
from lib import *

TRACKS = [
    ("The language", BLUE, ["01 Syntax", "02 Types and records", "03 LINQ"]),
    ("The platform", TEAL, ["04 async/await", "05 Generics", "06 Exceptions", "07 Dependency injection", "08 Configuration", "09 Web APIs"]),
    ("Real services", GREEN, ["10 EF Core", "21 SQL Server", "11 Testing", "12 Observability", "13 HTTP resilience", "14 Background work"]),
    ("Expert", PURPLE, ["15 Performance", "16 Concurrency", "17 Source generators", "18 Architecture", "19 Security", "20 Deployment"]),
    ("Integration", ORANGE, ["22 .NET Framework", "23 APIs and webhooks", "24 Idempotency", "25 Messaging", "26 Durable workflows", "27 Batching and caching", "28 Devices", "29 Windows services"]),
    ("Plant floor", YELLOW, ["30 Control threads", "31 Time and units", "32 Fail-safe design", "33 Rollout and rollback", "34 Legacy code", "35 Production debugging"]),
    ("SQL Server in depth", RED, ["36 Advanced T-SQL", "37 Performance and locking", "38 Across databases"]),
]


def sans(text, size=28, color=FG, weight=NORMAL):
    return Text(text, font=SANS, font_size=size, color=color, weight=weight)


def code(text, size=22, color=FG):
    return Text(text, font=MONO, font_size=size, color=color, disable_ligatures=True)


def codelines(lines, size=16, buff=0.16):
    """Lines of code as (indent level, text, colour). Text() drops leading spaces, so indent by shifting."""
    g = VGroup(*[code(t, size, c) for _, t, c in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)
    for mob, (indent, _, _) in zip(g, lines):
        mob.shift(RIGHT * 0.38 * indent)
    return g


def chip(text, color, size=15):
    t = sans(text, size, FG)
    r = RoundedRectangle(corner_radius=0.1, width=t.width + 0.36, height=0.46, stroke_color=color, stroke_width=2,
                         fill_color=color, fill_opacity=0.16)
    t.move_to(r)
    return VGroup(r, t)


def logo(scale=1.0):
    """C# in a rounded hexagon-ish tile, drawn from shapes so that it needs no image."""
    tile = RoundedRectangle(corner_radius=0.32, width=1.9, height=1.9, stroke_color=PURPLE, stroke_width=4,
                            fill_color=PURPLE, fill_opacity=0.22)
    text = Text("C#", font=SANS, font_size=58, color=FG, weight=BOLD).move_to(tile)
    return VGroup(tile, text).scale(scale)


def steps_graphic():
    """Five rising bars: zero to hero."""
    bars = VGroup()
    for i, c in enumerate([BLUE, TEAL, GREEN, PURPLE, ORANGE]):
        b = RoundedRectangle(corner_radius=0.06, width=0.42, height=0.35 + 0.33 * i, stroke_width=0, fill_color=c, fill_opacity=0.9)
        bars.add(b)
    bars.arrange(RIGHT, buff=0.12, aligned_edge=DOWN)
    return bars


class Banner(Scene):
    """A wide still. Everything sits between y = -1.75 and y = 1.75; the rest is cropped away."""

    def construct(self):
        glow = Rectangle(width=14.3, height=3.5, stroke_width=0).set_fill(color=[BG, "#1b1f3a", "#231a3d"], opacity=1)
        frame = RoundedRectangle(corner_radius=0.3, width=13.9, height=3.3, stroke_color=BORDER, stroke_width=2)
        mark = logo(1.0).move_to([-5.55, 0, 0])
        title = Text("C# zero to hero", font=SANS, font_size=56, color=FG, weight=BOLD)
        tag = sans("Learn modern C# and .NET by doing, from your first line to senior topics", 21, DIM)
        chips = VGroup(chip("38 modules", BLUE), chip("210+ exercises", TEAL), chip("520 animations", GREEN),
                       chip("1,600+ tests", PURPLE), chip(".NET 10 and .NET Framework 4.8", ORANGE)).arrange(RIGHT, buff=0.16)
        for part in (tag, chips):
            if part.width > 8.1:
                part.scale_to_fit_width(8.1)
        text = VGroup(title, tag, chips).arrange(DOWN, buff=0.26, aligned_edge=LEFT)
        text.move_to([-4.2, 0, 0], aligned_edge=LEFT)
        bars = steps_graphic().scale(0.9).move_to([5.6, 0, 0])
        self.add(glow, frame, mark, text, bars)


class Trailer(Scene):
    def caption(self, text, color=DIM, size=24):
        new = sans(text, size, color)
        if new.width > 13.0:
            new.scale_to_fit_width(13.0)
        new.move_to([0, -3.3, 0])
        if getattr(self, "_cap", None) is None:
            self.play(FadeIn(new, shift=UP * 0.15), run_time=0.3)
        else:
            self.play(FadeOut(self._cap, run_time=0.2), FadeIn(new, shift=UP * 0.15, run_time=0.3))
        self._cap = new

    def clear_stage(self, t=0.4):
        mobs = [m for m in self.mobjects]
        if mobs:
            self.play(*[FadeOut(m) for m in mobs], run_time=t)
        self._cap = None

    def construct(self):
        self._cap = None
        self.opening()
        self.red_to_green()
        self.two_animations()
        self.roadmap()
        self.integration()
        self.numbers()
        self.ending()

    # 1 ------------------------------------------------------------------------------------------
    def opening(self):
        zero = code("0", 120, DIM)
        self.play(FadeIn(zero, scale=0.6), run_time=0.5)
        self.wait(0.3)
        mark = logo(1.5)
        self.play(ReplacementTransform(zero, mark), run_time=0.7)
        title = Text("C# zero to hero", font=SANS, font_size=64, color=FG, weight=BOLD)
        tag = sans("A course you do, not a course you watch", 28, DIM)
        self.play(mark.animate.scale(0.6).move_to([0, 1.7, 0]), run_time=0.5)
        title.next_to(mark, DOWN, buff=0.45)
        tag.next_to(title, DOWN, buff=0.3)
        self.play(Write(title), run_time=0.9)
        self.play(FadeIn(tag, shift=UP * 0.2), run_time=0.5)
        self.wait(1.3)
        self.clear_stage()

    # 2 ------------------------------------------------------------------------------------------
    def red_to_green(self):
        head = sans("Every exercise is a failing test", 34, FG, BOLD).move_to([0, 2.9, 0])
        self.play(FadeIn(head, shift=DOWN * 0.2), run_time=0.4)

        term = RoundedRectangle(corner_radius=0.18, width=6.1, height=3.9, stroke_color=BORDER, stroke_width=2, fill_color=PANEL, fill_opacity=1).move_to([-3.4, 0, 0])
        editor = RoundedRectangle(corner_radius=0.18, width=6.1, height=3.9, stroke_color=BORDER, stroke_width=2, fill_color=PANEL, fill_opacity=1).move_to([3.4, 0, 0])
        tl = code("> make test M=07", 17, DIM).move_to(term.get_corner(UL) + [1.75, -0.45, 0])
        el = code("Exercises/Lifetimes.cs", 17, DIM).move_to(editor.get_corner(UL) + [2.05, -0.45, 0])
        self.play(FadeIn(term), FadeIn(editor), FadeIn(tl), FadeIn(el), run_time=0.4)

        names = ["Ex1_Singleton_is_shared", "Ex2_Scoped_per_request", "Ex3_Transient_is_new", "Ex4_No_captive_dependency"]
        fails = VGroup(*[code("✗ " + n, 17, RED) for n in names]).arrange(DOWN, buff=0.24, aligned_edge=LEFT).move_to(term.get_center() + [0, -0.25, 0])
        stub = codelines([(0, "public IService Resolve()", FG), (0, "{", FG),
                          (1, 'throw new NotImplementedException("TODO");', ORANGE), (0, "}", FG)])
        stub.move_to(editor.get_center() + [0, -0.2, 0])
        self.play(FadeIn(stub), run_time=0.3)
        self.play(LaggedStart(*[FadeIn(f, shift=RIGHT * 0.2) for f in fails], lag_ratio=0.25), run_time=0.9)
        self.caption("A fresh clone is red. That is your progress bar.")
        self.wait(1.1)

        real = codelines([(0, "public IService Resolve()", FG), (0, "{", FG), (1, "return _scope.ServiceProvider", GREEN),
                          (2, ".GetRequiredService<IService>();", GREEN), (0, "}", FG)]).move_to(stub).align_to(stub, LEFT)
        self.play(FadeOut(stub, run_time=0.25))
        self.play(LaggedStart(*[FadeIn(r) for r in real], lag_ratio=0.3), run_time=1.0)
        passes = VGroup(*[code("✓ " + n, 17, GREEN) for n in names]).arrange(DOWN, buff=0.24, aligned_edge=LEFT).move_to(fails).align_to(fails, LEFT)
        for f, p in zip(fails, passes):
            self.play(ReplacementTransform(f, p), run_time=0.22)
        self.caption("You write the code. The tests tell you at once whether it is right.", GREEN)
        self.wait(1.4)
        self.clear_stage()

    # 3 ------------------------------------------------------------------------------------------
    def two_animations(self):
        head = sans("Two animations for every exercise", 34, FG, BOLD).move_to([0, 2.9, 0])
        self.play(FadeIn(head, shift=DOWN * 0.2), run_time=0.4)

        left = RoundedRectangle(corner_radius=0.18, width=6.1, height=3.7, stroke_color=BLUE, stroke_width=2, fill_color=PANEL, fill_opacity=1).move_to([-3.4, 0.1, 0])
        l1 = sans("1 · the idea", 20, BLUE, BOLD).next_to(left, UP, buff=0.12).align_to(left, LEFT)
        a = box("request", BLUE, w=1.6, h=0.7, size=15).move_to(left.get_center() + [-1.9, 0.6, 0])
        b = box("scope", TEAL, w=1.6, h=0.7, size=15).move_to(left.get_center() + [0, 0.6, 0])
        c = box("service", GREEN, w=1.6, h=0.7, size=15).move_to(left.get_center() + [1.9, 0.6, 0])
        note = sans("pictures, no solution code", 17, DIM).move_to(left.get_center() + [0, -1.2, 0])
        self.play(FadeIn(left), FadeIn(l1), run_time=0.3)
        self.play(LaggedStart(FadeIn(a), FadeIn(b), FadeIn(c), lag_ratio=0.3), run_time=0.7)
        dot = Dot(a.get_right(), color=YELLOW, radius=0.09)
        self.play(dot.animate.move_to(b.get_left()), run_time=0.35)
        self.play(dot.animate.move_to(c.get_left()), run_time=0.35)
        self.play(FadeOut(dot), FadeIn(note), run_time=0.3)
        self.caption("First the concept. Watch it, then write the code yourself.")
        self.wait(1.0)

        right = RoundedRectangle(corner_radius=0.18, width=6.1, height=3.7, stroke_color=GREEN, stroke_width=2, fill_color=PANEL, fill_opacity=1).move_to([3.4, 0.1, 0])
        l2 = sans("2 · the solution, line by line", 20, GREEN, BOLD).next_to(right, UP, buff=0.12).align_to(right, LEFT)
        lines = VGroup(code("var delay = baseDelay * Math.Pow(2, attempt);", 13), code("delay = Math.Min(delay, maxDelay);", 13),
                       code("var jitter = random.NextDouble() * delay;", 13), code("return TimeSpan.FromMilliseconds(jitter);", 13)).arrange(DOWN, buff=0.24, aligned_edge=LEFT)
        lines.move_to(right.get_center() + [0, 0.45, 0])
        vals = ["delay = 800", "delay = 800 (max 5000)", "jitter = 312.6", "returns 0.31 s"]
        bar = Rectangle(width=5.7, height=0.36, stroke_width=0, fill_color=YELLOW, fill_opacity=0.18).move_to([right.get_x(), lines[0].get_y(), 0])
        val = code(vals[0], 16, YELLOW).move_to(right.get_center() + [0, -1.3, 0])
        self.play(FadeIn(right), FadeIn(l2), FadeIn(lines), run_time=0.4)
        self.play(FadeIn(bar), FadeIn(val), run_time=0.25)
        for i in range(1, 4):
            nv = code(vals[i], 16, YELLOW).move_to(val)
            self.play(bar.animate.set_y(lines[i].get_y()), FadeOut(val, run_time=0.15), FadeIn(nv, run_time=0.25), run_time=0.35)
            val = nv
            self.wait(0.25)
        self.caption("Then the finished code, one line at a time, with the values as it runs.")
        self.wait(1.5)
        self.clear_stage()

    # 4 ------------------------------------------------------------------------------------------
    def roadmap(self):
        head = sans("From your first line to senior topics", 34, FG, BOLD).move_to([0, 3.0, 0])
        self.play(FadeIn(head, shift=DOWN * 0.2), run_time=0.4)
        rows_ = VGroup()
        for name, color, mods in TRACKS:
            label_ = sans(name, 18, color, BOLD)
            chips = VGroup(*[chip(m, color, 13) for m in mods]).arrange(RIGHT, buff=0.1)
            rows_.add(VGroup(label_, chips))
        # One line per track: the name in a left column, its modules to the right.
        y = 2.2
        for r in rows_:
            r[0].move_to([-6.6, y, 0], aligned_edge=LEFT)
            if r[1].width > 10.2:
                r[1].scale_to_fit_width(10.2)
            r[1].move_to([-3.7, y, 0], aligned_edge=LEFT)
            y -= 0.72
        for r in rows_:
            self.play(FadeIn(r[0], shift=RIGHT * 0.2), LaggedStart(*[FadeIn(c, scale=0.8) for c in r[1]], lag_ratio=0.12), run_time=0.75)
        self.caption("38 modules. Each one: plain-words explanation, examples, exercises, explained solutions.")
        self.wait(2.0)
        self.keep_rows = rows_
        self.play(*[FadeOut(m) for m in self.mobjects if m not in (rows_[4][0], *rows_[4][1])], run_time=0.4)
        self._cap = None

    # 5 ------------------------------------------------------------------------------------------
    def integration(self):
        r = self.keep_rows[4]
        self.play(FadeOut(r), run_time=0.3)
        head = sans("And the parts that courses usually skip", 34, FG, BOLD).move_to([0, 2.9, 0])
        self.play(FadeIn(head, shift=DOWN * 0.2), run_time=0.4)
        items = [("machine", BLUE), ("edge PC", TEAL), ("queue", YELLOW), ("workflow", ORANGE), ("ERP", PURPLE)]
        nodes = VGroup(*[box(t, c, w=2.0, h=0.85, size=17) for t, c in items]).arrange(RIGHT, buff=0.62).move_to([0, 0.9, 0])
        self.play(LaggedStart(*[FadeIn(n, shift=UP * 0.2) for n in nodes], lag_ratio=0.15), run_time=0.8)
        links = VGroup(*[Line(nodes[i].get_right(), nodes[i + 1].get_left(), color=DIM, stroke_width=2.5) for i in range(4)])
        self.play(FadeIn(links), run_time=0.25)
        words = ["Modbus, MQTT", "store and forward", "outbox, idempotency", "survives restarts"]
        labels = VGroup(*[sans(w, 16, DIM).move_to([links[i].get_center()[0], -0.05 if i % 2 == 0 else -0.5, 0]) for i, w in enumerate(words)])
        for i in range(4):
            d = Dot(nodes[i].get_right(), color=YELLOW, radius=0.1)
            self.play(d.animate.move_to(nodes[i + 1].get_left()), FadeIn(labels[i]), run_time=0.4)
            self.remove(d)
        fw = chip("runs on .NET 10 and on .NET Framework 4.8, in C# 7.3", ORANGE, 18).move_to([0, -1.5, 0])
        self.play(FadeIn(fw, shift=UP * 0.2), run_time=0.4)
        self.caption("Retries, idempotency, messaging, durable workflows, devices, Windows services.")
        self.wait(2.2)
        self.clear_stage()

    # 6 ------------------------------------------------------------------------------------------
    def numbers(self):
        stats = [("38", "modules", BLUE), ("210+", "exercises", TEAL), ("520", "animations", GREEN), ("1,600+", "tests", PURPLE)]
        tiles = VGroup()
        for n, w, c in stats:
            num = Text(n, font=SANS, font_size=64, color=c, weight=BOLD)
            word = sans(w, 24, DIM)
            tiles.add(VGroup(num, word).arrange(DOWN, buff=0.2))
        tiles.arrange(RIGHT, buff=1.2).move_to([0, 0.6, 0])
        self.play(LaggedStart(*[FadeIn(t, scale=0.7) for t in tiles], lag_ratio=0.25), run_time=1.2)
        self.caption("Made to be used on your own. No instructor, and no AI needed.")
        self.wait(2.0)
        self.clear_stage()

    # 7 ------------------------------------------------------------------------------------------
    def ending(self):
        mark = logo(0.9).move_to([0, 1.9, 0])
        title = Text("C# zero to hero", font=SANS, font_size=54, color=FG, weight=BOLD).next_to(mark, DOWN, buff=0.4)
        cmd = RoundedRectangle(corner_radius=0.14, width=8.6, height=1.5, stroke_color=BORDER, stroke_width=2, fill_color=PANEL, fill_opacity=1).move_to([0, -1.3, 0])
        l1 = code("git clone <this repository>", 20, FG)
        l2 = code("open docs/START-HERE.md", 20, GREEN)
        VGroup(l1, l2).arrange(DOWN, buff=0.22, aligned_edge=LEFT).move_to(cmd)
        self.play(FadeIn(mark, scale=0.7), run_time=0.4)
        self.play(Write(title), run_time=0.7)
        self.play(FadeIn(cmd), FadeIn(l1), run_time=0.4)
        self.play(FadeIn(l2, shift=UP * 0.15), run_time=0.4)
        self.wait(2.5)
