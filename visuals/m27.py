from lib import *


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


def swap(scene, old, new, t=0.4):
    scene.play(Transform(old, new.move_to(old)), run_time=t)


def row_box(text, sub, color=TEAL, w=4.6):
    """A table row or a process: a caption and a second line that is large enough to read."""
    t = Text(text, font=SANS, font_size=16, color=FG, disable_ligatures=True)
    u = Text(sub, font=MONO, font_size=15, color=YELLOW, disable_ligatures=True)
    content = VGroup(t, u).arrange(DOWN, buff=0.14)
    r = RoundedRectangle(corner_radius=0.14, width=max(w, content.width + 0.6), height=1.15,
                         stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=0.14)
    content.move_to(r)
    g = VGroup(r, content)
    g.rect, g.text = r, t
    return g


class M27E1(Deep):
    title = "27 · Exercise 1 · Cut it into pieces"
    goal = "A million rows will not fit in memory, or in one request. Handle them a piece at a time."
    parts = ["All at once", "A piece at a time", "A fresh list each time", "Remember"]

    def story(self):
        self.part()
        src = cells(range(1, 9), BLUE, 16).move_to([-2.6, 1.2, 0])
        dots = label("... 1,000,000", 16, DIM).next_to(src, RIGHT, buff=0.3)
        mem = box("memory", RED, w=7.5, h=1.3, size=17, sub="every row, all at the same time").move_to([0, -0.9, 0])
        self.show(src, dots)
        self.say("A long sequence: rows from a file, a table, a machine. Far more than eight.")
        self.show(mem)
        self.warn("Read it all into a list first, and the whole thing sits in memory before work even starts.")
        self.say("And one request with a million rows in it is refused by most systems anyway.")

        self.part()
        src = cells(range(1, 9), BLUE, 16).move_to([-2.2, 1.2, 0])
        nxt = label("not read yet", 14, DIM).next_to(src, RIGHT, buff=0.3)
        self.show(src, nxt)
        self.say("Instead: take items from the source only as you need them. Here, three at a time.")
        outs = []
        for k, (a, b, text) in enumerate([(0, 3, "[1, 2, 3]"), (3, 6, "[4, 5, 6]"), (6, 8, "[7, 8]")]):
            for c in src[a:b]:
                c.rect.set_stroke(YELLOW).set_fill(YELLOW, opacity=0.14)
            self.wait(0.3)
            o = box(text, GREEN, w=2.4, h=0.7, size=16, font=MONO).move_to([-3.2 + 3.2 * k, -0.9, 0])
            self.show(o, t=0.35)
            for c in src[a:b]:
                c.rect.set_stroke(DIM).set_fill(DIM, opacity=0.14)
            outs.append(o)
            if k == 0:
                self.say("Three items are read, handed out as one chunk, and worked on. Nothing else was read yet.")
        self.say("The last chunk is whatever is left. It may be shorter. It is never empty.")
        self.win("At any moment only one chunk is in memory, however long the source is.")

        self.part()
        a = box("[7, 8]", RED, w=2.4, h=0.7, size=16, font=MONO).move_to([-3.2, 0.9, 0])
        b = box("[7, 8]", RED, w=2.4, h=0.7, size=16, font=MONO).move_to([0, 0.9, 0])
        c = box("[7, 8]", RED, w=2.4, h=0.7, size=16, font=MONO).move_to([3.2, 0.9, 0])
        t = label("what a caller sees who kept all three chunks", 15, DIM).move_to([0, 1.8, 0])
        self.show(t, a, b, c)
        self.warn("A classic slip: hand out the same list every time, and just empty and refill it.")
        self.say("Every chunk the caller kept is that one list. They all show the last contents.")
        for o, text in ((a, "[1, 2, 3]"), (b, "[4, 5, 6]"), (c, "[7, 8]")):
            swap(self, o, box(text, GREEN, w=2.4, h=0.7, size=16, font=MONO), t=0.3)
            self.recolor(o, GREEN, t=0.15)
        self.win("Start a NEW list after handing one out. What you gave away is no longer yours.")

        self.recap([
            "Pull items from the source as needed. Never copy it into a list first.",
            "Full chunk: hand it out, start a new list.",
            "Leftover at the end: hand it out too, unless it is empty.",
            "Check the arguments at the call, before any reading starts.",
        ])


class M27E2(Deep):
    title = "27 · Exercise 2 · Full, or waited long enough"
    goal = "Readings arrive one at a time, all day. Writing each one alone is a round trip each."
    parts = ["One trip per reading", "Full", "Waited long enough", "Remember"]

    def stage(self, count, sub):
        m = box("machines", BLUE, w=2.4, h=0.9, size=16).move_to([-5.0, 0.9, 0])
        buf = row_box("buffer", sub, YELLOW, w=3.4).move_to([-0.6, 0.9, 0])
        db = box("database", TEAL, w=2.4, h=0.9, size=16).move_to([4.6, 0.9, 0])
        return m, buf, db

    def story(self):
        self.part()
        m = box("machines", BLUE, w=2.4, h=0.9, size=16).move_to([-4.6, 0.9, 0])
        db = box("database", TEAL, w=2.4, h=0.9, size=16).move_to([4.6, 0.9, 0])
        self.show(m, db)
        for _ in range(4):
            self.travel(token("", YELLOW), m.get_right(), db.get_left(), t=0.3)
        n = mono("500 readings per second  =  500 round trips per second", 16, RED).move_to([0, -0.7, 0])
        self.show(n)
        self.warn("Each reading makes its own trip. The database spends its time on trips, not on data.")

        self.part()
        m, buf, db = self.stage(0, "0 of 5")
        self.show(m, buf, db)
        self.say("Put a buffer in between. A reading goes into the buffer and nothing is sent.")
        for i in range(1, 6):
            self.travel(token("", YELLOW), m.get_right(), buf.get_left(), t=0.22)
            swap(self, buf, row_box("buffer", "%d of 5" % i, YELLOW, w=3.4), t=0.15)
        self.flash(buf, GREEN)
        self.travel(token("5 readings", GREEN, 13), buf.get_right() + RIGHT * 0.9, db.get_left() + LEFT * 0.9, t=0.6)
        swap(self, buf, row_box("buffer", "0 of 5", YELLOW, w=3.4), t=0.2)
        self.win("The reading that fills the buffer sends all of them in ONE trip. Then it starts again.")

        self.part()
        m, buf, db = self.stage(2, "2 of 5")
        self.show(m, buf, db)
        clock = mono("03:00:00   the night shift is quiet", 16, DIM).move_to([0, -0.6, 0])
        self.show(clock)
        self.warn("At night only two readings arrive. The buffer never fills. They would wait until morning.")
        c2 = mono("03:00:02   the oldest has waited 2 seconds", 16, ORANGE).move_to([0, -1.1, 0])
        self.show(c2)
        self.travel(token("2 readings", GREEN, 13), buf.get_right() + RIGHT * 0.9, db.get_left() + LEFT * 0.9, t=0.6)
        swap(self, buf, row_box("buffer", "0 of 5", YELLOW, w=3.4), t=0.2)
        self.win("So a timer looks at the buffer too. Once the OLDEST reading has waited long enough, send.")
        self.warn("Measure from the oldest, not the newest. A slow trickle must not postpone the send for ever.")

        self.recap([
            "Two triggers: the batch is full, or its oldest item has waited long enough.",
            "Whichever comes first.",
            "Many threads add at once: one lock around every look at the buffer.",
            "Hand the batch out, then write it outside the lock.",
        ])


class M27E3(Deep):
    title = "27 · Exercise 3 · One bad row in ten thousand"
    goal = "The database refuses a whole batch because of one row. Which one?"
    parts = ["All or nothing", "Halve it", "Is it about the data?", "Remember"]

    def batch(self, y=1.2):
        g = cells(range(1, 9), BLUE, 16).move_to([0, y, 0])
        g[5].rect.set_stroke(RED).set_fill(RED, opacity=0.3)
        return g

    def story(self):
        self.part()
        b = self.batch()
        db = box("database", TEAL, w=2.6, h=0.8, size=16).move_to([0, -1.0, 0])
        self.show(b, db)
        self.say("A batch of eight rows. Row 6 has a part number that is too long.")
        self.flash(db, RED)
        self.warn("A batch goes in completely or not at all. One bad row: all eight are refused.")
        self.warn("One at a time would find it, with a trip per row. For a batch of 1,000 that is 1,000 trips.")

        self.part()
        b = self.batch(1.4)
        self.show(b)
        self.say("Cut the refused batch in half and try each half.")
        left = SurroundingRectangle(VGroup(*b[0:4]), color=GREEN, buff=0.1)
        right = SurroundingRectangle(VGroup(*b[4:8]), color=RED, buff=0.1)
        self.show(left)
        self.win("Rows 1 to 4 go in. Four rows are finished with one trip.")
        self.show(right)
        self.warn("Rows 5 to 8 are refused. The bad row is in there. Halve again.")
        r1 = SurroundingRectangle(VGroup(*b[4:6]), color=RED, buff=0.05)
        r2 = SurroundingRectangle(VGroup(*b[6:8]), color=GREEN, buff=0.05)
        self.hide(right)
        self.show(r1, r2)
        self.say("5 and 6: refused. 7 and 8: in.")
        r3 = SurroundingRectangle(b[4], color=GREEN, buff=0.03)
        r4 = SurroundingRectangle(b[5], color=RED, buff=0.03)
        self.hide(r1)
        self.show(r3, r4)
        self.win("5: in. 6 alone: refused. A refused batch of ONE row is the culprit. Note it, move on.")
        n = mono("seven rows written, one reported.   1,000 rows: about 20 trips, not 1,000", 15, YELLOW).move_to([0, -0.6, 0])
        self.show(n)
        self.say("Each halving throws away half of the suspects. That is why it is so few trips.")

        self.part()
        b = cells(range(1, 9), BLUE, 16).move_to([0, 1.2, 0])
        db = box("database", RED, w=2.6, h=0.8, size=16, sub="not answering").move_to([0, -0.9, 0])
        self.show(b, db)
        self.warn("Now the server is down. The batch fails. Halve it? Both halves fail. Every single row 'fails'.")
        self.warn("The report would say: eight bad rows. All eight were fine.")
        self.win("Only split when the database says the DATA is wrong. A timeout is not about the data: let it pass.")

        self.recap([
            "Batches are all or nothing. One bad row refuses the batch.",
            "Refused: halve it and try both halves. A refused single row is the culprit.",
            "Keep going. One typo costs one row, not the whole load.",
            "Split only for data errors. Outages are handled by retrying later.",
        ])


class M27E4(Deep):
    title = "27 · Exercise 4 · A table that does not fit in memory"
    goal = "Read every row, a page at a time, while other people keep changing the table."
    parts = ["Skip N rows", "After the last key", "Remember"]

    def story(self):
        self.part()
        t = cells(range(1, 10), BLUE, 16).move_to([0, 1.2, 0])
        self.show(t)
        p1 = SurroundingRectangle(VGroup(*t[0:3]), color=GREEN, buff=0.08)
        l1 = label("page 1: skip 0, take 3", 14, GREEN).next_to(p1, DOWN, buff=0.15)
        self.show(p1, l1)
        self.say("The obvious way to page: 'skip 0, take 3', then 'skip 3, take 3', and so on.")
        self.play(FadeOut(t[1]), run_time=0.4)
        self.warn("While you work on page 1, somebody deletes row 2. Everything behind it moves up one place.")
        p2 = SurroundingRectangle(VGroup(*t[4:7]), color=ORANGE, buff=0.08)
        l2 = label("page 2: skip 3, take 3", 14, ORANGE).next_to(p2, DOWN, buff=0.15)
        self.show(p2, l2)
        self.flash(t[3], RED)
        self.warn("'Skip 3' now skips 1, 3 and 4. Row 4 is never read. No error, no warning.")
        self.say("And the server must count past all skipped rows each time. Page 500 is slow.")

        self.part()
        t = cells(range(1, 10), BLUE, 16).move_to([0, 1.2, 0])
        self.show(t)
        p1 = SurroundingRectangle(VGroup(*t[0:3]), color=GREEN, buff=0.08)
        l1 = label("first 3", 14, GREEN).next_to(p1, DOWN, buff=0.15)
        self.show(p1, l1)
        k = mono("last key seen: 3", 16, YELLOW).move_to([0, -0.6, 0])
        self.show(k)
        self.say("Remember the KEY of the last row you saw, not how many rows you have read.")
        self.play(FadeOut(t[1]), run_time=0.4)
        p2 = SurroundingRectangle(VGroup(*t[3:6]), color=GREEN, buff=0.08)
        l2 = label("next 3 after key 3", 14, GREEN).next_to(p2, DOWN, buff=0.15)
        self.show(p2, l2)
        self.win("Row 2 is deleted. 'The next three after key 3' is still 4, 5, 6. Nothing shifts.")
        k2 = mono("last key seen: 6", 16, YELLOW).move_to(k)
        self.play(Transform(k, k2), run_time=0.3)
        self.say("It is also fast on every page: the server jumps straight to the key through the index.")
        self.say("Handle each page before fetching the next. Stop at an empty page, or a short one.")

        self.recap([
            "Page by key: 'the next rows after the last key I saw'.",
            "Changes to rows you have passed cannot make you skip or repeat.",
            "One page in memory. Finish it before fetching the next.",
            "A short page was the last. An empty page means you are done.",
        ])


class M27E5(Deep):
    title = "27 · Exercise 5 · Remember it for five minutes"
    goal = "The same recipe is asked for a hundred times a minute. It changes twice a year."
    parts = ["Look, load, keep", "How an old answer leaves", "Do not block the door", "Remember"]

    def actors(self, sub="(empty)"):
        c = box("caller", BLUE, w=2.2, h=0.9, size=16).move_to([-4.8, 1.0, 0])
        k = row_box("cache", sub, YELLOW, w=3.6).move_to([-0.6, 1.0, 0])
        e = box("ERP", TEAL, w=2.2, h=0.9, size=16, sub="slow").move_to([4.4, 1.0, 0])
        return c, k, e

    def story(self):
        self.part()
        c, k, e = self.actors()
        self.show(c, k, e)
        self.travel(token("recipe 7?", YELLOW, 13), c.get_right() + RIGHT * 0.8, k.get_left() + LEFT * 0.8, t=0.4)
        self.say("First look in the cache. It is empty: a 'miss'.")
        self.travel(token("recipe 7?", YELLOW, 13), k.get_right() + RIGHT * 0.8, e.get_left() + LEFT * 0.8, t=0.5)
        swap(self, k, row_box("cache", "recipe 7, until 10:05", YELLOW, w=3.6))
        self.say("So load it from the owner, and keep a copy with an expiry time.")
        self.travel(token("recipe 7?", YELLOW, 13), c.get_right() + RIGHT * 0.8, k.get_left() + LEFT * 0.8, t=0.4)
        self.flash(k, GREEN)
        self.win("Next time the answer comes straight from the cache: a 'hit'. No trip to the ERP.")

        self.part()
        c, k, e = self.actors("recipe 7, until 10:05")
        self.show(c, k, e)
        self.warn("A cached answer is a copy. The ERP can change the recipe and the cache will not notice.")
        t1 = mono("10:04   still good: hit", 16, GREEN).move_to([-0.6, -0.5, 0])
        t2 = mono("10:05   expired: load again", 16, ORANGE).move_to([-0.35, -0.95, 0])
        self.show(t1)
        self.show(t2)
        self.say("Way out number one: time. After five minutes the copy is thrown away, used or not.")
        swap(self, k, row_box("cache", "(empty)", YELLOW, w=3.6))
        t3 = mono("you saved recipe 7: forget it NOW", 16, YELLOW).move_to([-0.05, -1.4, 0])
        self.show(t3)
        self.win("Way out number two: when you KNOW it changed, remove it at once. Do not wait for the clock.")

        self.part()
        a = box("caller A", BLUE, w=2.4, h=0.7, size=15, sub="recipe 7").move_to([-4.8, 1.3, 0])
        b = box("caller B", BLUE, w=2.4, h=0.7, size=15, sub="recipe 8").move_to([-4.8, -0.2, 0])
        k = row_box("cache", "locked while A loads ...", RED, w=4.0).move_to([0.2, 0.55, 0])
        self.show(a, b, k)
        self.warn("A cache is shared, so it needs a lock. Hold the lock during the slow load and B waits for A.")
        self.say("B wants a different recipe. It has no reason to wait.")
        st = rows(["1. lock: look", "2. NO lock: load", "3. lock: store"], 17).move_to([4.6, 0.55, 0])
        self.show(st)
        swap(self, k, row_box("cache", "free while A loads", GREEN, w=4.0))
        self.recolor(k, GREEN)
        self.win("Lock briefly to look. Let go. Load. Lock briefly to store. Nobody waits for anybody's load.")

        self.recap([
            "Look in the cache. Miss: load and keep, with an expiry time.",
            "Old answers leave by time, and at once when you know they changed.",
            "Never hold the lock while loading.",
            "A failed load stores nothing. Count hits and misses.",
        ])


class M27E6(Deep):
    title = "27 · Exercise 6 · Old is better than nothing"
    goal = "The recipe in the cache has expired, and the ERP is down for maintenance."
    parts = ["Expired, and no way to reload", "Two lifetimes", "Say that it is old", "Remember"]

    def story(self):
        self.part()
        line = box("production line", BLUE, w=3.0, h=0.9, size=16).move_to([-4.4, 1.0, 0])
        k = row_box("cache", "recipe 7, expired", ORANGE, w=3.6).move_to([0, 1.0, 0])
        e = box("ERP", RED, w=2.2, h=0.9, size=16, sub="down").move_to([4.4, 1.0, 0])
        self.show(line, k, e)
        self.say("The line asks for its recipe. The cached copy is six minutes old: expired.")
        self.flash(e, RED)
        self.warn("The cache tries to reload. The ERP does not answer. An ordinary cache now fails.")
        self.warn("The line stops, for lack of a recipe that is sitting right there in memory.")

        self.part()
        fresh = Rectangle(width=1.4, height=0.6, stroke_color=GREEN, fill_color=GREEN, fill_opacity=0.3).move_to([-4.6, 1.0, 0])
        usable = Rectangle(width=6.6, height=0.6, stroke_color=ORANGE, fill_color=ORANGE, fill_opacity=0.3).next_to(fresh, RIGHT, buff=0)
        gone = Rectangle(width=2.6, height=0.6, stroke_color=RED, fill_color=RED, fill_opacity=0.3).next_to(usable, RIGHT, buff=0)
        lf = label("fresh", 14, GREEN).next_to(fresh, UP, buff=0.1)
        lu = label("usable in an emergency", 14, ORANGE).next_to(usable, UP, buff=0.1)
        lg = label("too old", 14, RED).next_to(gone, UP, buff=0.1)
        a0 = mono("loaded", 13, DIM).next_to(fresh.get_corner(DL), DOWN, buff=0.1)
        a1 = mono("5 min", 13, DIM).next_to(fresh.get_corner(DR), DOWN, buff=0.1)
        a2 = mono("8 hours", 13, DIM).next_to(usable.get_corner(DR), DOWN, buff=0.1)
        self.show(fresh, lf, a0, a1)
        self.say("Give each value two lifetimes. For five minutes it is fresh: hand it out without asking.")
        self.show(usable, lu, a2)
        self.say("After that, always try the ERP first. If it answers, take the new value.")
        self.win("If it does NOT answer, the old value may still be used, for up to eight hours.")
        self.show(gone, lg)
        self.warn("Beyond that even an emergency does not justify it. Now the error goes to the caller.")

        self.part()
        r = rows(["value:     recipe 7", "source:    Stale", "loaded at: 06:00"], 17).move_to([-3.2, 0.6, 0])
        fr = SurroundingRectangle(r, color=ORANGE, buff=0.25)
        self.show(r, fr)
        self.say("The answer carries more than the value: where it came from, and when it was loaded.")
        scr = box("Recipe 7   (as of 06:00, ERP not reachable)", ORANGE, w=6.2, h=0.8, size=15).move_to([3.2, 0.6, 0])
        self.show(scr)
        self.win("The screen can say so. A critical step can refuse to run on stale data. Each caller decides.")
        self.warn("Serving a stale value must not make it look fresh. Keep asking the ERP on every request.")

        self.recap([
            "Fresh: serve from the cache. Not fresh: try the owner first.",
            "Owner down and the value not too old: serve it, marked as stale.",
            "Too old, or nothing cached: fail.",
            "Always return where the value came from and when it was loaded.",
        ])


class M27E7(Deep):
    title = "27 · Exercise 7 · Ask now, fetch once"
    goal = "Forty order lines each need their product. No line knows about the others."
    parts = ["One trip each", "Ask without fetching", "One trip for all", "Remember"]

    def lines(self, x=-4.8):
        ids = [7, 9, 7, 12]
        return VGroup(*[box("line %d: product %d" % (i + 1, p), BLUE, w=3.2, h=0.6, size=14) for i, p in enumerate(ids)]).arrange(DOWN, buff=0.15).move_to([x, 0.3, 0])

    def story(self):
        self.part()
        ls = self.lines()
        db = box("database", TEAL, w=2.4, h=1.0, size=16).move_to([4.4, 0.3, 0])
        self.show(ls, db)
        for l in ls:
            self.travel(token("", YELLOW), l.get_right(), db.get_left(), t=0.3)
        n = mono("4 lines: 4 round trips.   40 lines: 40.   One list page with 40 orders: 1,600.", 15, RED).move_to([0, -2.1, 0])
        self.show(n)
        self.warn("Each line fetches its own product. This is the 'N+1' problem, and it hides in tidy-looking code.")
        self.say("Product 7 is even fetched twice. The lines cannot know: each one only sees itself.")

        self.part()
        ls = self.lines()
        ld = row_box("loader", "waiting: (nothing)", YELLOW, w=3.8).move_to([0.2, 0.3, 0])
        db = box("database", TEAL, w=2.4, h=1.0, size=16).move_to([4.8, 0.3, 0])
        self.show(ls, ld, db)
        self.say("Put a loader in between. A line ASKS the loader, and gets a promise back, not a product.")
        for l, text in zip(ls, ["waiting: 7", "waiting: 7, 9", "waiting: 7, 9", "waiting: 7, 9, 12"]):
            self.travel(token("", YELLOW), l.get_right(), ld.get_left(), t=0.25)
            swap(self, ld, row_box("loader", text, YELLOW, w=3.8), t=0.15)
        self.win("Four questions, zero round trips. Product 7 was asked twice and is on the list once.")

        self.part()
        ls = self.lines()
        ld = row_box("loader", "waiting: 7, 9, 12", YELLOW, w=3.8).move_to([0.2, 0.3, 0])
        db = box("database", TEAL, w=2.4, h=1.0, size=16).move_to([4.8, 0.3, 0])
        self.show(ls, ld, db)
        q = mono("WHERE Id IN (7, 9, 12)", 15, GREEN).move_to([2.6, 1.5, 0])
        self.show(q)
        self.travel(token("7, 9, 12", GREEN, 13), ld.get_right() + RIGHT * 0.2, db.get_left() + LEFT * 0.2, t=0.6)
        self.say("Then one call says 'dispatch'. The loader fetches everything on its list in ONE trip.")
        for l in ls:
            l.rect.set_stroke(GREEN).set_fill(GREEN, opacity=0.14)
        swap(self, ld, row_box("loader", "waiting: (nothing)", YELLOW, w=3.8), t=0.2)
        self.win("Every promise is kept at that moment. Each line continues with its product.")
        self.warn("A product that does not exist fails only its own promise. A failed trip fails all of them, visibly.")

        self.recap([
            "Asking returns a promise. Nothing is fetched yet.",
            "The same key twice is one entry and one shared promise.",
            "Dispatch: one round trip, then complete every promise.",
            "One loader per request or job run. Then throw it away.",
        ])
