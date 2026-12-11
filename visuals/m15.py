from lib import *


class M15E1(Ex):
    title = "15 · Exercise 1 · CountWords"
    goal = "Count words by walking the characters once. No new strings, no arrays."

    def story(self):
        text = "hi  big world"
        row = cells([("␣" if c == " " else c) for c in text], BLUE, 18, w=0.62, buff=0.06).move_to([0, 1.0, 0])
        for i, c in enumerate(text):
            if c == " ":
                row[i].rect.set_stroke(BORDER).set_fill(BORDER, 0.15)
        self.show(row)
        self.warn("text.Split(' ') would create a new array and a new string for every word.", wait=1.3)
        cnt = mono("count = 0", 22, YELLOW).move_to([-2.6, -0.5, 0]); st = mono("inWord = false", 22, DIM).move_to([2.6, -0.5, 0])
        self.show(cnt, st)
        ptr = Triangle(color=YELLOW, fill_opacity=1).scale(0.12).rotate(PI).next_to(row[0], UP, buff=0.1)
        self.play(FadeIn(ptr), run_time=0.2)
        n = 0; inw = False
        for i, c in enumerate(text):
            anims = [ptr.animate.next_to(row[i], UP, buff=0.1)]
            if c == " ":
                if inw:
                    inw = False; s2 = mono("inWord = false", 22, DIM).move_to(st); anims.append(Transform(st, s2))
            elif not inw:
                inw = True; n += 1
                c2 = mono(f"count = {n}", 22, YELLOW).move_to(cnt); s2 = mono("inWord = true", 22, GREEN).move_to(st)
                anims += [Transform(cnt, c2), Transform(st, s2), row[i].rect.animate.set_fill(GREEN, 0.45)]
            self.play(*anims, run_time=0.22)
        self.say("Count a word at the moment you step from whitespace onto a letter.")
        self.win("One pass, two local variables, zero allocations.")


class M15E2(Ex):
    title = "15 · Exercise 2 · TryParseCsvInts"
    goal = "Parse numbers out of text into a buffer the caller already owns."

    def story(self):
        text = "1, 22,333"
        row = cells(list(text.replace(" ", "␣")), BLUE, 18, w=0.62, buff=0.06).move_to([0, 1.3, 0])
        lab = label("line (ReadOnlySpan<char>)", 15, DIM).next_to(row, UP, buff=0.12)
        self.show(row, lab)
        dest = cells(["", "", "", ""], BORDER, 18, w=1.0, buff=0.08).move_to([0, -1.0, 0])
        dl = label("destination (Span<int>), supplied by the caller", 15, DIM).next_to(dest, DOWN, buff=0.12)
        self.show(dest, dl)
        self.say("A span is a window onto memory that already exists. Slicing it copies nothing.")
        parts = [((0, 0), "1"), ((2, 4), "22"), ((6, 8), "333")]
        for k, ((a, b), val) in enumerate(parts):
            r = SurroundingRectangle(VGroup(row[a], row[b]), color=YELLOW, buff=0.05, corner_radius=0.08)
            self.play(Create(r), run_time=0.25)
            t = token(val, GREEN, 16).move_to(r)
            self.play(t.animate.move_to(dest[k]), FadeOut(r), run_time=0.45)
        self.say("line.Split(',') yields ranges. Trim() the slice, then int.TryParse it. No strings made.")
        self.win("Return false with written = 0 for a bad number or a destination that is too small.")


class M15E3(Ex):
    title = "15 · Exercise 3 · ToHex"
    goal = "Build a string by writing straight into its memory: one allocation, the result."

    def story(self):
        b = cells(["0", "255", "26"], PURPLE, 18, w=1.3, buff=0.9).move_to([0, 1.3, 0])
        bl = label("bytes", 15, DIM).next_to(b, LEFT, buff=0.3)
        out = cells(["", "", "", "", "", ""], BORDER, 20, w=0.9, buff=0.12).move_to([0, -0.6, 0])
        ol = label("new string, 2 chars per byte", 15, DIM).next_to(out, DOWN, buff=0.15)
        self.show(b, bl, out, ol)
        self.say("string.Create(length, state, fill) hands you the new string's memory to fill in.")
        hexes = ["0", "0", "f", "f", "1", "a"]
        notes = ["0 = 0000 0000", "255 = 1111 1111", "26 = 0001 1010"]
        for i in range(3):
            n = mono(notes[i], 16, YELLOW).move_to([0, 0.4, 0])
            self.play(FadeIn(n), run_time=0.2)
            t1 = token(hexes[2 * i], GREEN, 18).move_to(b[i]); t2 = token(hexes[2 * i + 1], GREEN, 18).move_to(b[i])
            self.play(t1.animate.move_to(out[2 * i]), t2.animate.move_to(out[2 * i + 1]), run_time=0.5)
            self.play(FadeOut(n), run_time=0.15)
        self.say("High half: b >> 4.   Low half: b & 0xF.   Each is 0..15, an index into \"0123456789abcdef\".")
        self.win("No StringBuilder, no temporary char[]. Just the final string \"00ff1a\".")


class M15E4(Deep):
    title = "15 · Exercise 4 · NormalizeWhitespace"
    goal = "Need a scratch buffer? Small: use the stack. Large: borrow from a pool."
    parts = ["Why allocations cost", "Three places for a buffer", "One pass, one flag", "Remember"]

    def story(self):
        self.part()
        heap = RoundedRectangle(corner_radius=0.14, width=8.0, height=2.3, stroke_color=BORDER, stroke_width=2).move_to([-1.6, 0.1, 0])
        hl = label("the heap: where 'new' puts things", 15, DIM).next_to(heap, UP, buff=0.1)
        gc = box("garbage\ncollector", RED, w=2.4, h=1.3, size=16).move_to([5.0, 0.1, 0])
        self.show(heap, hl, gc)
        junk = VGroup(*[cell("", ORANGE, 12, w=0.5, h=0.4) for _ in range(36)]).arrange_in_grid(4, 9, buff=0.12).move_to(heap)
        self.play(LaggedStart(*[FadeIn(j) for j in junk], lag_ratio=0.05), run_time=1.8)
        self.say("Every temporary array or string is a small object on the heap.")
        self.say("Creating one is cheap. But someone has to clean up: the garbage collector.")
        self.flash(gc, RED)
        self.play(*[FadeOut(j) for j in junk], run_time=0.6)
        self.warn("In code that runs millions of times, cleaning up short-lived garbage becomes the main cost.")
        self.say("So in hot paths, the game is: do the work without creating garbage.", color=GREEN)

        self.part()
        a = box("the stack", GREEN, w=3.6, h=1.5, size=18, sub="free, gone when the method returns").move_to([-4.5, 0.5, 0])
        b = box("a shared pool", YELLOW, w=3.6, h=1.5, size=18, sub="borrow an array, give it back").move_to([0, 0.5, 0])
        c = box("a new array", RED, w=3.6, h=1.5, size=18, sub="garbage for the collector").move_to([4.5, 0.5, 0])
        self.show(a)
        self.say("The stack is the method's own scratch space. Using it costs nothing, but it is small.")
        na = label("only for small sizes\n(here: up to 256 characters)", 14, DIM).next_to(a, DOWN, buff=0.25)
        self.show(na, t=0.3)
        self.show(b)
        self.say("For big buffers, borrow an array from a shared pool and return it when done.")
        nb = label("MUST be returned,\neven if something throws", 14, DIM).next_to(b, DOWN, buff=0.25)
        self.show(nb, t=0.3)
        self.show(c)
        self.say("Allocating a fresh array each time is the simple way, and the one we are avoiding.", color=ORANGE)

        self.part()
        text = "  a   b "
        src = VGroup(*[cell("·" if ch == " " else ch, BLUE if ch != " " else BORDER, 18, w=0.62) for ch in text]).arrange(RIGHT, buff=0.08).move_to([0, 1.0, 0])
        sl = label("input", 14, DIM).next_to(src, LEFT, buff=0.3)
        out = VGroup(*[cell("", GREEN, 18, w=0.62) for _ in range(3)]).arrange(RIGHT, buff=0.08).move_to([0, -0.9, 0])
        ol = label("buffer", 14, DIM).next_to(out, LEFT, buff=0.3)
        flag = mono("space owed: no", 17, YELLOW).move_to([4.4, -0.9, 0])
        self.show(src, sl, out, ol, flag)
        ptr = Triangle(color=YELLOW, fill_opacity=1).scale(0.12).rotate(PI).next_to(src[0], UP, buff=0.08)
        self.show(ptr, t=0.2)

        def at(i):
            self.play(ptr.animate.next_to(src[i], UP, buff=0.08), run_time=0.2)

        def setflag(v):
            self.play(Transform(flag, mono(f"space owed: {v}", 17, YELLOW).move_to(flag)), run_time=0.15)

        def write(k, ch):
            new = cell("·" if ch == " " else ch, GREEN, 18, w=0.62).move_to(out[k])
            self.play(Transform(out[k], new), run_time=0.25)

        at(1)
        self.say("Walk the characters once. Spaces at the start: nothing written yet, so nothing is owed.")
        at(2); write(0, "a")
        self.say("A letter is copied to the buffer.")
        at(5); setflag("yes")
        self.say("Three spaces in a row only set a flag: 'one space is owed'. Setting it three times changes nothing.")
        at(6); write(1, " "); setflag("no"); write(2, "b")
        self.say("The next letter first pays the owed space, then is copied itself.")
        at(7); setflag("yes")
        self.say("The trailing space sets the flag again, but no letter follows, so it is never paid.")
        self.win('Result: "a b". One string is created at the very end, and nothing else.')

        self.recap([
            "Short-lived garbage is the hidden cost of convenient code.",
            "Small scratch buffer: the stack. Large one: borrow from the array pool.",
            "Always return a borrowed array, in a finally block.",
            "'Owed space' handles leading, trailing and repeated whitespace with one flag.",
            "Measure first. These techniques belong in hot paths, not everywhere.",
        ])


class M15E5(Ex):
    title = "15 · Exercise 5 · IsValidSlug"
    goal = "Check that every character belongs to an allowed set, at CPU-vector speed."

    def story(self):
        sv = box("SearchValues: a-z  0-9  -", PURPLE, w=5.2, size=17, font=MONO, sub="built once, in a static readonly field").move_to([0, 1.5, 0])
        self.show(sv)
        ok = cells(list("my-post-2"), GREEN, 18, w=0.62, buff=0.06).move_to([-3.2, 0.2, 0])
        self.show(ok)
        scan = SurroundingRectangle(VGroup(ok[0], ok[3]), color=YELLOW, buff=0.05, corner_radius=0.08)
        self.play(Create(scan), run_time=0.2)
        self.play(scan.animate.move_to(VGroup(ok[5], ok[8])), run_time=0.5)
        self.play(FadeOut(scan), run_time=0.15)
        self.note("valid", [-3.2, -0.45, 0], GREEN, 16)
        self.say("ContainsAnyExcept(values) checks many characters per CPU instruction.")
        bad = cells(list("My_Post"), GREEN, 18, w=0.62, buff=0.06).move_to([3.2, 0.2, 0])
        self.show(bad)
        self.play(bad[0].rect.animate.set_stroke(RED).set_fill(RED, 0.4), bad[2].rect.animate.set_stroke(RED).set_fill(RED, 0.4), bad[3].rect.animate.set_stroke(RED).set_fill(RED, 0.4), run_time=0.4)
        self.note("invalid: M, _, P", [3.2, -0.45, 0], RED, 16)
        edge = mono('"-abc"   "abc-"   ""', 18, RED).move_to([0, -1.4, 0])
        self.show(edge)
        self.win("Also reject: empty, starting with '-', ending with '-'. Check those three first.")
