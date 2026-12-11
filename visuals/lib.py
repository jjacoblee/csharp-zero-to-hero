"""Tiny toolkit on top of Manim Community for the course's exercise explainers.

Every clip is a subclass of `Ex`. Set `title` and `goal`, then script the story in `story()`
with the helpers below. Render everything with `visuals/render.sh` (see visuals/README.md).
"""
import re

from manim import *

BG, PANEL, BORDER = "#0d1117", "#161b22", "#30363d"
FG, DIM = "#e6edf3", "#8b949e"
BLUE, GREEN, RED, YELLOW, PURPLE, ORANGE, TEAL = "#58a6ff", "#3fb950", "#f85149", "#e3b341", "#bc8cff", "#ffa657", "#39c5cf"
MONO, SANS = "DejaVu Sans Mono", "DejaVu Sans"   # no programming ligatures: one glyph per character

config.background_color = BG

KEYWORDS = set("""abstract as async await base bool break case catch class const continue decimal default do double
else enum event false finally for foreach get if in init int interface internal is lock long namespace new not null
object or and out override params private protected public readonly record ref required return sealed set static string
struct switch this throw true try typeof using var virtual void when where while with yield""".split())
TOKEN = re.compile(r'(//.*$)|("(?:[^"\\]|\\.)*"|\'(?:[^\'\\]|\\.)\')|(\b\d[\d_.]*[mMdDfFL]?\b)|([A-Za-z_]\w*)|(\s+)|(.)')


def _colors(line):
    """One colour per character of `line`, spaces included (Text keeps a placeholder per space)."""
    out = []
    for m in TOKEN.finditer(line):
        comment, string, number, word, space, _ = m.groups()
        if comment: c = DIM
        elif string: c = ORANGE
        elif number: c = GREEN
        elif word and word in KEYWORDS: c = PURPLE
        elif word and word[0].isupper(): c = TEAL
        else: c = FG
        out += [c] * len(m.group(0))
    return out


class CodeBlock(VGroup):
    """Monospaced code on a panel. `self.lines[i]` is line i; blank lines are kept as spacers."""

    def __init__(self, src, size=20, plain=False, lead=0.029, gutter=0, **kw):
        super().__init__(**kw)
        rows = src.strip("\n").split("\n")
        probe = Text("M" * 10, font=MONO, font_size=size, disable_ligatures=True)
        cw, lh = probe.width / 10, size * lead
        self.lines, self.lh = [], lh
        body = VGroup()
        for i, row in enumerate(rows):
            stripped = row.lstrip(" ")
            indent = len(row) - len(stripped)
            if not stripped:
                line = VGroup()
                self.lines.append(line)
                continue
            # "Åg" gives every line the same height, so baselines line up; it is removed again.
            t = Text("Åg" + stripped, font=MONO, font_size=size, color=FG, disable_ligatures=True)
            anchor = t.get_corner(UL)
            t.shift(-anchor)
            glyphs = VGroup(*t.submobjects[2:])
            if not plain:
                cols = _colors(stripped)
                if gutter:   # leading line number
                    g0 = max(0, gutter - indent)
                    cols = [DIM] * g0 + _colors(stripped[g0:])
                for g, c in zip(glyphs, cols):
                    g.set_color(c)
            two = t.submobjects[2].get_left()[0] if len(t.submobjects) > 2 else 0
            glyphs.shift(RIGHT * (indent * cw - two) + DOWN * i * lh)
            self.lines.append(glyphs)
            body.add(glyphs)
        width = max(len(r) for r in rows) * cw
        height = len(rows) * lh
        self.panel = RoundedRectangle(corner_radius=0.12, width=width + 0.5, height=height + 0.35,
                                      fill_color=PANEL, fill_opacity=1, stroke_color=BORDER, stroke_width=1.5)
        self.panel.move_to([width / 2, -height / 2 + lh * 0.12, 0])
        self.cw, self.n = cw, len(rows)
        self.add(self.panel, body)

    def bar(self, i, j=None, color=YELLOW):
        """A translucent highlight covering lines i..j (inclusive)."""
        j = i if j is None else j
        rect = Rectangle(width=self.panel.width - 0.12, height=(j - i + 1) * self.lh,
                         fill_color=color, fill_opacity=0.16, stroke_width=0)
        top = self.panel.get_top()[1] - 0.175
        rect.move_to([self.panel.get_center()[0], top - (i + j + 1) / 2 * self.lh + self.lh * 0.12 - 0.02, 0])
        return rect


def label(text, size=22, color=FG, font=SANS, weight=NORMAL):
    return Text(text, font=font, font_size=size, color=color, weight=weight)


def mono(text, size=22, color=FG):
    return Text(text, font=MONO, font_size=size, color=color, disable_ligatures=True)


def box(text, color=BLUE, w=None, h=0.8, size=22, sub=None, font=SANS, fill=0.14):
    """A rounded box with a caption (and an optional smaller second line)."""
    t = Text(text, font=font, font_size=size, color=FG, disable_ligatures=True)
    content = VGroup(t)
    if sub:
        content.add(Text(sub, font=font, font_size=size - 6, color=DIM))
        content.arrange(DOWN, buff=0.08)
        h = max(h, 1.0)
    r = RoundedRectangle(corner_radius=0.14, width=w or max(content.width + 0.5, 1.2), height=h,
                         stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=fill)
    content.move_to(r)
    g = VGroup(r, content)
    g.rect, g.text = r, t
    return g


def cell(text, color=BLUE, size=22, w=None, h=0.62):
    return box(str(text), color=color, w=w or max(0.62, 0.2 + 0.17 * len(str(text)) * size / 22), h=h, size=size, font=MONO)


def cells(values, color=BLUE, size=22, buff=0.12, w=None):
    return VGroup(*[cell(v, color, size, w) for v in values]).arrange(RIGHT, buff=buff)


def arrow(a, b, color=DIM, text=None, size=18, buff=0.12, **kw):
    """An arrow between two mobjects (or points), optionally labelled."""
    start = a if isinstance(a, (list, tuple)) or hasattr(a, "shape") else None
    if start is None:
        d = b.get_center() - a.get_center() if hasattr(b, "get_center") else RIGHT
        horizontal = abs(d[0]) >= abs(d[1])
        if horizontal:
            p, q = (a.get_right(), b.get_left()) if d[0] > 0 else (a.get_left(), b.get_right())
        else:
            p, q = (a.get_bottom(), b.get_top()) if d[1] < 0 else (a.get_top(), b.get_bottom())
    else:
        p, q = a, b
    arr = Arrow(p, q, buff=buff, color=color, stroke_width=3, max_tip_length_to_length_ratio=0.18, tip_length=0.18, **kw)
    if text:
        t = Text(text, font=SANS, font_size=size, color=color)
        t.next_to(arr.get_center(), UP if abs((q - p)[0]) >= abs((q - p)[1]) else RIGHT, buff=0.1)
        g = VGroup(arr, t)
        g.arr, g.text = arr, t
        return g
    return arr


def token(text="", color=YELLOW, size=18):
    """A small pill that travels along arrows: a request, a value, a message."""
    if not text:
        return Dot(radius=0.11, color=color)
    t = Text(text, font=MONO, font_size=size, color=BG, weight=BOLD)
    r = RoundedRectangle(corner_radius=0.16, width=t.width + 0.3, height=0.38, fill_color=color, fill_opacity=1, stroke_width=0)
    t.move_to(r)
    return VGroup(r, t)


class Ex(Scene):
    """Base class: dark frame, a title, a one-line goal, and a caption line at the bottom."""

    title = ""
    goal = ""

    def construct(self):
        head = Text(self.title, font=SANS, font_size=30, color=FG, weight=BOLD)
        if head.width > 13.4:
            head.scale_to_fit_width(13.4)
        head.to_corner(UL, buff=0.35)
        goal = Text(self.goal, font=SANS, font_size=20, color=DIM)
        if goal.width > 13.4:
            goal.scale_to_fit_width(13.4)
        goal.next_to(head, DOWN, buff=0.12, aligned_edge=LEFT)
        rule = Line(LEFT * 6.75, RIGHT * 6.75, stroke_color=BORDER, stroke_width=1.5).next_to(goal, DOWN, buff=0.18).set_x(0)
        self.add(head, goal, rule)
        self._caption = None
        self.top = rule.get_y()          # usable area: from self.top down to about y = -2.9
        self.wait(0.4)
        self.story()
        self.wait(1.6)

    # ---- narration -------------------------------------------------------------------------
    def say(self, text, color=FG, wait=1.6, size=22):
        """Replace the caption at the bottom of the frame."""
        new = Text(text, font=SANS, font_size=size, color=color)
        if new.width > 13.2:
            new.scale_to_fit_width(13.2)
        new.move_to([0, -3.45, 0])
        if self._caption is None:
            self.play(FadeIn(new, shift=UP * 0.15), run_time=0.35)
        else:
            self.play(FadeOut(self._caption, run_time=0.2), FadeIn(new, shift=UP * 0.15, run_time=0.35))
        self._caption = new
        self.wait(wait)

    def win(self, text, wait=1.2):
        self.say("✓  " + text, color=GREEN, wait=wait)

    def warn(self, text, wait=1.6):
        self.say("✗  " + text, color=RED, wait=wait)

    # ---- small conveniences ----------------------------------------------------------------
    def show(self, *mobs, t=0.5, **kw):
        self.play(*[FadeIn(m, **kw) for m in mobs], run_time=t)

    def hide(self, *mobs, t=0.35):
        self.play(*[FadeOut(m) for m in mobs], run_time=t)

    def focus(self, code, i, j=None, color=YELLOW, t=0.4):
        """Move (or create) the highlight bar on a CodeBlock."""
        bar = code.bar(i, j, color)
        old = getattr(code, "_bar", None)
        if old is None:
            self.play(FadeIn(bar), run_time=t)
        else:
            self.play(Transform(old, bar), run_time=t)
            bar = old
        code._bar = bar
        return bar

    def travel(self, tok, *stops, t=0.55, fade=True):
        """Move a token through a list of mobjects/points, then optionally fade it out."""
        pts = [s if not hasattr(s, "get_center") else s.get_center() for s in stops]
        tok.move_to(pts[0])
        self.play(FadeIn(tok, scale=0.6), run_time=0.2)
        for p in pts[1:]:
            self.play(tok.animate.move_to(p), run_time=t)
        if fade:
            self.play(FadeOut(tok, scale=0.6), run_time=0.2)

    def flash(self, mob, color=YELLOW, t=0.5):
        self.play(Indicate(mob, color=color, scale_factor=1.08), run_time=t)

    def recolor(self, b, color, t=0.3):
        """Change a box's colour (stroke and fill)."""
        self.play(b.rect.animate.set_stroke(color).set_fill(color, opacity=0.14), run_time=t)


# ---- higher-level building blocks ---------------------------------------------------------
def chain(labels, color=BLUE, w=None, buff=0.55, size=20, vertical=False, h=0.8, subs=None):
    """Boxes connected by arrows. Returns (boxes, arrows)."""
    colors = color if isinstance(color, (list, tuple)) else [color] * len(labels)
    boxes = VGroup(*[box(l, colors[i], w=w, size=size, h=h, sub=(subs[i] if subs else None)) for i, l in enumerate(labels)])
    boxes.arrange(DOWN if vertical else RIGHT, buff=buff)
    arrows = VGroup(*[arrow(boxes[i], boxes[i + 1]) for i in range(len(labels) - 1)])
    return boxes, arrows


class Lanes(VGroup):
    """A timeline: one horizontal lane per name, time running left to right."""

    def __init__(self, names, total, x0=-3.6, x1=6.2, top=1.1, gap=0.75, size=18, **kw):
        super().__init__(**kw)
        self.x0, self.x1, self.total, self.top, self.gap = x0, x1, total, top, gap
        for i, n in enumerate(names):
            y = top - i * gap
            t = Text(n, font=SANS, font_size=size, color=DIM)
            t.move_to([x0 - 0.25 - t.width / 2, y, 0])
            self.add(t, Line([x0, y, 0], [x1, y, 0], stroke_color=BORDER, stroke_width=1.5))

    def x(self, t):
        return self.x0 + (self.x1 - self.x0) * t / self.total

    def bar(self, lane, t0, t1, text="", color=BLUE, size=16):
        y = self.top - lane * self.gap
        r = RoundedRectangle(corner_radius=0.08, width=max(self.x(t1) - self.x(t0), 0.12), height=0.46,
                             fill_color=color, fill_opacity=0.35, stroke_color=color, stroke_width=2)
        r.move_to([(self.x(t0) + self.x(t1)) / 2, y, 0])
        g = VGroup(r)
        if text:
            g.add(Text(text, font=SANS, font_size=size, color=FG).move_to(r))
        return g

    def mark(self, t, text="", color=YELLOW, size=16, lanes=None):
        n = lanes if lanes is not None else (len(self.submobjects) // 2)
        line = DashedLine([self.x(t), self.top + 0.4, 0], [self.x(t), self.top - (n - 1) * self.gap - 0.4, 0], color=color, stroke_width=2.5)
        g = VGroup(line)
        if text:
            g.add(Text(text, font=SANS, font_size=size, color=color).next_to(line, UP, buff=0.08))
        return g


def bullets(items, size=20, color=FG, buff=0.22, width=None):
    g = VGroup(*[Text(("•  " + i) if not i.startswith(" ") else i, font=SANS, font_size=size, color=color) for i in items])
    g.arrange(DOWN, buff=buff, aligned_edge=LEFT)
    return g


def _ex_walk(self, code, steps, wait=1.5):
    """steps: [(line or (first, last), caption), ...] -> highlight then narrate."""
    for where, text in steps:
        if isinstance(where, tuple):
            self.focus(code, *where)
        else:
            self.focus(code, where)
        self.say(text, wait=wait)


def _ex_grow(self, *bars, t=0.5):
    self.play(*[GrowFromEdge(b[0], LEFT) for b in bars], *[FadeIn(b[1]) for b in bars if len(b) > 1], run_time=t)


def _ex_note(self, text, pos, color=DIM, size=18, mono_font=False):
    t = (mono if mono_font else label)(text, size, color).move_to(pos)
    self.play(FadeIn(t), run_time=0.3)
    return t


Ex.walk, Ex.grow, Ex.note = _ex_walk, _ex_grow, _ex_note


class Deep(Ex):
    """A longer, concept-only explainer in several parts (no solution code on screen).

    parts = ["The problem", "The idea", ...]; call self.part() to clear the stage and start the
    next one, and self.recap([...]) for the closing list. Captions stay up long enough to read.
    The stage runs from about y = 1.9 down to y = -2.9.
    """

    parts = []

    def construct(self):
        self._part = 0
        self._chip = None
        super().construct()

    def say(self, text, color=FG, wait=None, size=22):
        super().say(text, color, wait if wait is not None else 1.3 + 0.034 * len(text), size)

    def win(self, text, wait=None):
        self.say("✓  " + text, color=GREEN, wait=wait)

    def warn(self, text, wait=None):
        self.say("✗  " + text, color=RED, wait=wait)

    def part(self):
        """Clear the stage and announce the next part."""
        keep = set(self.mobjects[:3])
        stage = [m for m in self.mobjects if m not in keep]
        if stage:
            self.play(*[FadeOut(m) for m in stage], run_time=0.3)
        self._caption = None
        name = self.parts[self._part]
        self._part += 1
        dots = VGroup(*[Dot(radius=0.06, color=YELLOW if i < self._part else BORDER) for i in range(len(self.parts))]).arrange(RIGHT, buff=0.12)
        text = Text(f"PART {self._part} OF {len(self.parts)}  ·  {name.upper()}", font=SANS, font_size=16, color=YELLOW)
        chip = VGroup(dots, text).arrange(RIGHT, buff=0.3).move_to([0, self.top - 0.32, 0])
        self._chip = chip
        self.play(FadeIn(chip), run_time=0.3)

    def recap(self, items, size=21):
        """The closing part: the points to remember, one after another."""
        self.part()
        rows = VGroup(*[Text("•  " + i, font=SANS, font_size=size, color=FG) for i in items]).arrange(DOWN, buff=0.34, aligned_edge=LEFT)
        if rows.width > 12.6:
            rows.scale_to_fit_width(12.6)
        rows.move_to([0, -0.6, 0])
        for r in rows:
            self.play(FadeIn(r, shift=RIGHT * 0.2), run_time=0.35)
            self.wait(0.9 + 0.03 * len(r.text))
        self.wait(1.2)


# ---- solution walkthroughs -------------------------------------------------------------------
import glob as _glob
import os as _os

ROOT = _os.path.dirname(_os.path.dirname(_os.path.abspath(__file__)))


def solution_dir(nn):
    """The Solutions folder of module nn (module 17 keeps it under Generator/)."""
    mod = _glob.glob(_os.path.join(ROOT, "modules", f"{nn}-*"))[0]
    for cand in ("Solutions", _os.path.join("Generator", "Solutions")):
        if _os.path.isdir(_os.path.join(mod, cand)):
            return _os.path.join(mod, cand)
    raise FileNotFoundError(nn)


def extract(nn, anchor, file=None, until=None, drop_comments=True):
    """Cut one member out of the reference solution: from the line containing `anchor` to the end
    of its body (matching braces, or the first ';' for an expression-bodied member)."""
    files = sorted(_glob.glob(_os.path.join(solution_dir(nn), file or "*.cs")))
    for path in files:
        rows = open(path, encoding="utf-8").read().split("\n")
        for i, row in enumerate(rows):
            if anchor in row and not row.lstrip().startswith("//"):
                start = i
                while start > 0 and rows[start - 1].lstrip().startswith("["):   # keep attributes
                    start -= 1
                depth, seen, j = 0, False, i
                while j < len(rows):
                    code = rows[j].split("//")[0]
                    if until and until in rows[j] and j > i:
                        j -= 1
                        break
                    depth += code.count("{") - code.count("}")
                    seen = seen or "{" in code
                    if (seen and depth <= 0) or (not seen and code.rstrip().endswith(";")):
                        break
                    j += 1
                out = rows[start:j + 1]
                if drop_comments:
                    out = [r for r in out if not r.lstrip().startswith("//")]
                while out and not out[-1].strip():
                    out.pop()
                pad = min(len(r) - len(r.lstrip()) for r in out if r.strip())
                return [r[pad:] for r in out]
    raise LookupError(f"{anchor!r} not found in module {nn}")


def _wrap(row, width=100):
    """Break an over-long line so that it fits the frame: at a comma outside <...> and (...) pairs
    opened on that line's tail, else at '=>' or '?'. The rest is indented one level deeper."""
    indent = " " * (len(row) - len(row.lstrip()) + 4)
    out = []
    while len(row) > width:
        depth, commas = 0, []
        for i, ch in enumerate(row[:width]):
            if ch == "<" and row[i + 1:i + 2] not in (" ", "="):
                depth += 1
            elif ch == ">" and depth and row[i - 1:i] != "=":
                depth -= 1
            elif ch == "," and depth == 0 and i >= 40 and row[i + 1:i + 2] == " ":
                commas.append(i + 1)
        body = row.rfind(") => ", 40, width)          # an expression-bodied member: break before its body
        cut = body + 4 if body > 0 else max(commas[-1] if commas else 0, row.rfind(" => ", 40, width) + 3, row.rfind(" ? ", 40, width))
        if cut <= 3:
            break
        out.append(row[:cut].rstrip())
        row = indent + row[cut:].lstrip()
    return out + [row]


class Sol(Ex):
    """A line-by-line walkthrough of a reference solution.

    module = "15"; anchor = "CountWords("     -> the code is read from the Solutions folder
    steps  = [(line or (first, last), caption, values), ...]   values: text for the side panel
                                                               ("" keeps the previous values)
    why    = [...]  reasons shown in the Solutions README (not in the clip)
    """

    module, anchor, file, until = "", "", None, None
    rows = None          # (first, last): show only these lines of the member (for long classes)
    steps, why = [], []
    pause = 2.6

    @classmethod
    def source(cls):
        out = extract(cls.module, cls.anchor, cls.file, cls.until)
        if cls.rows:
            out = out[cls.rows[0]:cls.rows[1] + 1]
            pad = min(len(r) - len(r.lstrip()) for r in out if r.strip())
            out = [r[pad:] for r in out]
        return [piece for r in out for piece in _wrap(r)]

    @classmethod
    def located(cls):
        """The steps with every position turned into (first, last) line indexes.

        A position may be a line index, a (first, last) pair, or text to search for:
        "await next" is the first line containing it, "return@2" the second such line, and
        ("try", "finally") spans from one match to the other (the second is searched after the first).
        """
        src = cls.source()

        def find(key, after=0):
            if isinstance(key, int):
                return key
            text, _, nth = key.partition("@") if re.search(r"@\d+$", key) else (key, "", "")
            hits = [k for k, row in enumerate(src) if k >= after and text in row]
            if len(hits) < int(nth or 1):
                raise LookupError(f"{cls.__name__}: {key!r} not found in the solution code")
            return hits[int(nth or 1) - 1]

        out = []
        for where, text, *rest in cls.steps:
            if isinstance(where, tuple):
                i = find(where[0])
                j = find(where[1], i if isinstance(where[1], str) else 0)
            else:
                i = j = find(where)
            if j >= len(src) or j < i:
                raise ValueError(f"{cls.__name__}: step {where!r} is outside the code")
            out.append(((i, j), text, rest[0] if rest else ""))
        return out

    def story(self):
        src = self.source()
        n = len(src)
        rows = [f"{k + 1:>2}  {r}" for k, r in enumerate(src)]     # line numbers, as in the README table
        widest = max(len(r) for r in rows)
        top, bottom = self.top - 0.2, -3.05
        lead = 0.0245

        def fits(size, max_w, max_h):
            cw = Text("M" * 10, font=MONO, font_size=size, disable_ligatures=True).width / 10
            return widest * cw + 0.5 <= max_w, n * size * lead + 0.35 <= max_h

        side, size = None, None
        for sz in (16, 15, 14, 13, 12):                      # code left, values right
            w_ok, h_ok = fits(sz, 9.2, top - bottom)
            if w_ok and h_ok:
                side, size = True, sz
                break
        if size is None and fits(12, 9.2, 0)[0]:
            side, size = True, 12                            # too tall: show a moving window
        if size is None:
            for sz in (14, 13, 12, 11):                      # code on top, values underneath
                w_ok, h_ok = fits(sz, 13.6, top - bottom - 1.25)
                if w_ok and h_ok:
                    side, size = False, sz
                    break
        if size is None:
            side = False
            size = next((sz for sz in (11, 10, 9) if fits(sz, 13.6, 0)[0]), None)
            if size is None:
                raise ValueError(f"{type(self).__name__}: lines of {widest} characters are too wide")
        room = (top - bottom) if side else (top - bottom - 1.25)
        visible = min(n, int((room - 0.35) / (size * lead)))

        blocks = {}

        def block(start):
            if start not in blocks:
                part = rows[start:start + visible]
                b = CodeBlock("\n".join(part), size=size, lead=lead, gutter=2)
                # every window gets the same panel width, so nothing jumps between steps
                full = widest * b.cw + 0.5
                left = b.panel.get_left()[0]
                b.panel.stretch_to_fit_width(full)
                b.panel.shift(RIGHT * (left - b.panel.get_left()[0]))
                x = (-6.85 + full / 2) if side else 0
                b.shift([x - b.panel.get_center()[0], top - b.panel.get_top()[1], 0])
                marks = VGroup()
                if start > 0:
                    marks.add(Text("▲ more above", font=SANS, font_size=12, color=DIM).next_to(b.panel, UP, buff=0.04, aligned_edge=RIGHT))
                if start + visible < n:
                    marks.add(Text("▼ more below", font=SANS, font_size=12, color=DIM).next_to(b.panel, DOWN, buff=0.04, aligned_edge=RIGHT))
                blocks[start] = (b, marks)
            return blocks[start]

        code, marks = block(0)
        if side:
            px0 = code.panel.get_right()[0] + 0.3
            px1 = min(6.85, px0 + 6.0)
            panel = RoundedRectangle(corner_radius=0.12, width=px1 - px0, height=min(3.4, top - bottom),
                                     stroke_color=BORDER, stroke_width=1.5, fill_color=PANEL, fill_opacity=0.6)
            panel.move_to([(px0 + px1) / 2, top - panel.height / 2, 0])
        else:
            room_below = code.panel.get_bottom()[1] - 0.3 - bottom
            panel = RoundedRectangle(corner_radius=0.12, width=13.6, height=max(1.0, min(2.5, room_below)),
                                     stroke_color=BORDER, stroke_width=1.5, fill_color=PANEL, fill_opacity=0.6)
            panel.move_to([0, bottom + panel.height / 2, 0])
        head = Text("values while it runs", font=SANS, font_size=14, color=DIM)
        head.move_to(panel.get_corner(UL) + RIGHT * (head.width / 2 + 0.2) + DOWN * 0.22)
        # Hard cuts instead of fades: easier to read, and the GIF stays small.
        self.add(code, marks, panel, head)
        start, shown, last, bar = 0, None, None, None
        for (i, j), text, values in self.located():
            if i < start or j >= start + visible:            # scroll so the lines are in view
                new_start = max(0, min(i - max(0, (visible - (j - i + 1)) // 2), n - visible))
                self.remove(code, marks)
                start = new_start
                code, marks = block(start)
                self.add(code, marks)
            if bar is not None:
                self.remove(bar)
            bar = code.bar(i - start, min(j, start + visible - 1) - start)
            self.add(bar)
            if values and values != last:
                lines = values.split("\n")
                fit = max(2, int((panel.height - 0.5) / 0.34))
                if len(lines) > fit:   # too many rows for the panel: use two columns
                    half = (len(lines) + 1) // 2
                    wide = max(len(l) for l in lines[:half]) + 6
                    lines = [lines[k].ljust(wide) + (lines[k + half] if k + half < len(lines) else "") for k in range(half)]
                new = VGroup(*[Text(l, font=MONO, font_size=15, color=YELLOW, disable_ligatures=True) for l in lines if l])
                new.arrange(DOWN, buff=0.13, aligned_edge=LEFT)
                if new.width > panel.width - 0.4:
                    new.scale_to_fit_width(panel.width - 0.4)
                new.move_to(panel.get_corner(UL) + RIGHT * (new.width / 2 + 0.2) + DOWN * (new.height / 2 + 0.48))
                if shown is not None:
                    self.remove(shown)
                self.add(new)
                shown, last = new, values
            cap = Text(text, font=SANS, font_size=21, color=FG)
            if cap.width > 13.4:
                cap.scale_to_fit_width(13.4)
            cap.move_to([0, -3.5, 0])
            if self._caption is not None:
                self.remove(self._caption)
            self.add(cap)
            self._caption = cap
            self.wait(self.pause + 0.03 * len(text))
