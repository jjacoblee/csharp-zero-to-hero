from lib import *


def row_box(text, sub, color=TEAL, w=4.0, h=1.15):
    """A caption and a second line in mono that is large enough to read."""
    t = Text(text, font=SANS, font_size=16, color=FG, disable_ligatures=True)
    u = Text(sub, font=MONO, font_size=15, color=YELLOW, disable_ligatures=True)
    content = VGroup(t, u).arrange(DOWN, buff=0.14)
    r = RoundedRectangle(corner_radius=0.14, width=max(w, content.width + 0.6), height=h,
                         stroke_color=color, stroke_width=2.5, fill_color=color, fill_opacity=0.14)
    content.move_to(r)
    g = VGroup(r, content)
    g.rect, g.text, g.sub = r, t, u
    return g


def json_lines(pairs, size=16, color=FG, highlight=()):
    """A small JSON object, one property per line. pairs: [(name, value-text)]."""
    rows = [mono("{", size, DIM)]
    for i, (k, v) in enumerate(pairs):
        col = YELLOW if k in highlight else color
        comma = "," if i < len(pairs) - 1 else ""
        rows.append(mono('  "' + k + '": ' + v + comma, size, col))
    rows.append(mono("}", size, DIM))
    return VGroup(*rows).arrange(DOWN, buff=0.08, aligned_edge=LEFT)


def mark(ok, pos, size=26):
    return Text("✓" if ok else "✗", font=SANS, font_size=size, color=GREEN if ok else RED).move_to(pos)


class M33E1(Deep):
    title = "33 · Exercise 1 · Read what you need, keep the rest"
    goal = "A collector at plant A starts sending a new field. Twenty readers get the message."
    parts = ["One new field", "Take what you need", "Report every problem", "Remember"]

    def story(self):
        self.part()
        msg = json_lines([("version", "3"), ("lineId", '"L5"'), ("good", "410"), ("scrap", "9"), ("oee", "0.83")], highlight=("oee",))
        msg.move_to([-4.2, -0.4, 0])
        self.show(msg)
        self.say("The new collector adds \"oee\". Nobody told the readers.")
        strict = row_box("strict reader", "unknown member 'oee'", RED, w=3.4).move_to([1.4, 0.4, 0])
        tol = row_box("tolerant reader", "L5: 410 good, 9 scrap", GREEN, w=3.4).move_to([1.4, -1.2, 0])
        self.play(Create(arrow(msg, strict)), FadeIn(strict), run_time=0.5)
        self.warn("A reader that refuses unknown fields stops the plant's data at the first new field.")
        self.play(Create(arrow(msg, tol)), FadeIn(tol), run_time=0.5)
        self.win("A tolerant reader takes the fields it needs and ignores the rest.")

        self.part()
        msg = json_lines([("version", "3"), ("lineId", '"L5"'), ("good", "410"), ("scrap", "9"), ("oee", "0.83"), ("crew", '"B"')])
        msg.move_to([-4.4, -0.4, 0])
        self.show(msg)
        need = row_box("needed", "version, lineId, good, scrap", BLUE, w=4.0).move_to([2.6, 0.9, 0])
        opt = row_box("optional, with a default", "shift  (missing: \"unknown\")", TEAL, w=4.0).move_to([2.6, -0.4, 0])
        keep = row_box("unknown: kept, not thrown away", "oee: 0.83   crew: \"B\"", YELLOW, w=4.0).move_to([2.6, -1.7, 0])
        for b in (need, opt, keep):
            self.play(FadeIn(b, shift=LEFT * 0.2), run_time=0.4)
            self.wait(0.5)
        self.say("Strict about what you need. Defaults for what is optional. Everything else is kept.")
        self.say("A consumer in the middle forwards \"oee\" to the newer program that wants it.")

        self.part()
        bad = json_lines([("version", "3"), ("lineId", '""'), ("good", "-5"), ("scrap", '"nine"')], highlight=("lineId", "good", "scrap"))
        bad.move_to([-4.2, -0.4, 0])
        self.show(bad)
        errs = VGroup(mono("lineId is missing", 17, RED), mono("good cannot be negative", 17, RED),
                      mono("scrap must be a whole number", 17, RED)).arrange(DOWN, buff=0.3, aligned_edge=LEFT).move_to([2.4, -0.4, 0])
        self.say("A broken message has three problems. Stop at the first, and the sender fixes one per release.")
        for e in errs:
            self.play(FadeIn(e, shift=LEFT * 0.2), run_time=0.35)
            self.wait(0.4)
        self.win("Check everything, collect every error, and return them all at once.")

        self.recap([
            "Never fail on a field you do not know.",
            "Keep unknown fields, so they reach the reader that wants them.",
            "Be strict only about what you need; default what is optional.",
            "Report every problem in one answer.",
        ])


class M33E2(Deep):
    title = "33 · Exercise 2 · Every version, one reader"
    goal = "Three message formats are in the queue at once: 2019, 2022 and this year's."
    parts = ["Three senders", "Small steps up", "Meaning, not names", "Newer than you know", "Remember"]

    def story(self):
        self.part()
        snd = VGroup(row_box("line 1, 2019 collector", "version 1", ORANGE, w=3.6),
                     row_box("plant B", "version 2", BLUE, w=3.6),
                     row_box("plant A", "version 3", GREEN, w=3.6)).arrange(DOWN, buff=0.35).move_to([-4.0, -0.4, 0])
        q = box("queue", DIM, w=1.6, h=0.7, size=18).move_to([0.4, -0.4, 0])
        rd = row_box("MES consumer", "reads ...?", PURPLE, w=3.0).move_to([4.4, -0.4, 0])
        self.show(snd, q, rd)
        self.play(*[Create(arrow(s, q)) for s in snd], Create(arrow(q, rd)), run_time=0.6)
        self.say("Plant B upgrades in six weeks. Line 1's collector will never be upgraded.")
        self.warn("Three readers, one per version, means three places to fix every bug.")

        self.part()
        boxes, arrows = chain(["v1", "v2", "v3"], [ORANGE, BLUE, GREEN], w=1.6, buff=1.6, size=22)
        boxes.move_to([-1.2, 0.3, 0])
        arrows = VGroup(*[arrow(boxes[i], boxes[i + 1]) for i in range(2)])
        lbl = VGroup(mono("v1 -> v2", 15, DIM).next_to(arrows[0], UP, buff=0.12), mono("v2 -> v3", 15, DIM).next_to(arrows[1], UP, buff=0.12))
        reader = row_box("ONE reader", "for version 3", PURPLE, w=2.6).move_to([4.8, 0.3, 0])
        self.show(boxes, arrows, lbl, reader)
        self.play(Create(arrow(boxes[2], reader)), run_time=0.4)
        self.say("Each step lifts a message one version. The reader only ever sees version 3.")
        for start in (0, 1, 2):
            tok = token("msg", YELLOW, 16)
            self.travel(tok, *([boxes[i] for i in range(start, 3)] + [reader]), t=0.45)
        self.say("A new format later? Add one step, v3 -> v4. The old steps never change.")

        self.part()
        v1 = json_lines([("line", '"L1"'), ("count", "124"), ("rejects", "4")], highlight=("count",)).move_to([-4.2, 0.0, 0])
        wrong = json_lines([("version", "2"), ("lineId", '"L1"'), ("good", "124"), ("scrap", "4")], color=RED).move_to([1.2, 0.8, 0])
        right = json_lines([("version", "2"), ("lineId", '"L1"'), ("good", "120"), ("scrap", "4")], color=GREEN).move_to([1.2, -1.4, 0])
        self.show(v1)
        self.say("In 2019, \"count\" meant ALL parts, good and rejected.")
        self.play(Create(arrow(v1, wrong)), FadeIn(wrong), run_time=0.5)
        self.add(mark(False, wrong.get_right() + RIGHT * 0.5))
        self.warn("Renaming count to good: the names match, and every report since 2019 is 4 parts high.")
        self.play(Create(arrow(v1, right)), FadeIn(right), run_time=0.5)
        self.add(mark(True, right.get_right() + RIGHT * 0.5))
        self.win("good = count - rejects. That knowledge lives in one step, with a test, forever.")

        self.part()
        v4 = row_box("message", "version 4", ORANGE, w=2.4).move_to([-4.2, -0.4, 0])
        guess = row_box("guess it is v3", "wrong numbers in a report", RED, w=3.4).move_to([1.2, 0.6, 0])
        park = row_box("park it, alarm", "dead letter queue (module 25)", GREEN, w=3.4).move_to([1.2, -1.4, 0])
        self.show(v4)
        self.say("A sender was upgraded before you were. Its version is higher than any you know.")
        self.play(Create(arrow(v4, guess)), FadeIn(guess), run_time=0.5)
        self.warn("Guessing what a newer field means is how wrong numbers reach a report.")
        self.play(Create(arrow(v4, park)), FadeIn(park), run_time=0.5)
        self.win("Refuse it loudly. Upgrade the reader, then replay the parked messages.")

        self.recap([
            "Every message carries its version. No version: the oldest format.",
            "One reader for the newest version; small steps lift older messages.",
            "A step can change meaning, not just names. Test it.",
            "Never guess at a version newer than you know.",
        ])


class M33E3(Deep):
    title = "33 · Exercise 3 · Rename a column without stopping anyone"
    goal = "Count becomes GoodCount. Four plants, a report service, and somebody's Excel read the table."
    parts = ["One release", "Expand", "Migrate", "Contract", "Remember"]

    def table(self, cols, rows, x=-3.6, y=0.2, colors=None):
        g = VGroup()
        head = VGroup(*[cell(c, (colors or {}).get(c, BLUE), size=16, w=2.2) for c in cols]).arrange(RIGHT, buff=0.08)
        g.add(head)
        for r in rows:
            g.add(VGroup(*[cell(v, DIM, size=16, w=2.2) for v in r]).arrange(RIGHT, buff=0.08))
        g.arrange(DOWN, buff=0.08).move_to([x, y, 0])
        return g

    def readers(self):
        rs = VGroup(row_box("new code", "reads GoodCount", GREEN, w=2.8, h=0.95),
                    row_box("plant B, old code", "reads Count", ORANGE, w=2.8, h=0.95),
                    row_box("quality team's Excel", "reads Count", ORANGE, w=2.8, h=0.95)).arrange(DOWN, buff=0.25)
        return rs.move_to([4.2, -0.3, 0])

    def story(self):
        self.part()
        t = self.table(["Id", "GoodCount"], [["1", "120"], ["2", "88"]])
        rs = self.readers()
        self.show(t, rs)
        self.say("sp_rename in one release: the new code is happy.")
        self.recolor(rs[1], RED)
        self.recolor(rs[2], RED)
        self.warn("Plant B and the Excel sheet read Count, which no longer exists. The report shows zeros.")

        self.part()
        t = self.table(["Id", "Count", "GoodCount"], [["1", "120", "NULL"], ["2", "88", "NULL"]], colors={"GoodCount": GREEN})
        self.show(t)
        st = row_box("release 1 · expand", "ADD GoodCount NULL", GREEN, w=3.6).move_to([4.2, 0.2, 0])
        self.show(st)
        self.say("Add the new column, empty and nullable. Nobody reads it yet, so nothing can break.")
        self.win("Going back is easy: drop an empty column.")

        self.part()
        t = self.table(["Id", "Count", "GoodCount"], [["1", "120", "NULL"], ["2", "88", "NULL"], ["3", "95", "95"]], colors={"GoodCount": GREEN})
        self.show(t)
        rules = VGroup(mono("write: both columns", 17, GREEN), mono("read:  GoodCount ?? Count", 17, GREEN),
                       mono("backfill: 5000 rows at a time", 17, YELLOW)).arrange(DOWN, buff=0.3, aligned_edge=LEFT).move_to([3.8, 0.4, 0])
        self.show(rules)
        self.say("Release 2: new code writes both columns and reads the new one, falling back to the old.")
        for i, v in ((1, "120"), (2, "88")):
            c = t[i][2]
            new = cell(v, GREEN, size=16, w=2.2).move_to(c)
            self.play(Transform(c, new), run_time=0.4)
        self.say("A backfill copies old rows in small batches, so the line's inserts never wait long.")
        self.win("Old code still reads Count, and Count is still right. Both versions run side by side.")

        self.part()
        checks = VGroup(row_box("no row left to backfill", "0 rows with GoodCount NULL", GREEN, w=4.2, h=0.95),
                        row_box("no program reads Count", "Query Store: last read 41 days ago", GREEN, w=4.2, h=0.95),
                        row_box("plant B upgraded", "no app on the old version", GREEN, w=4.2, h=0.95)).arrange(DOWN, buff=0.25).move_to([-3.2, -0.3, 0])
        st = row_box("release 3 · contract", "DROP COLUMN Count", ORANGE, w=3.6).move_to([3.8, -0.3, 0])
        self.say("Weeks later. Drop the old column only on evidence, not on a feeling.")
        for c in checks:
            self.play(FadeIn(c, shift=RIGHT * 0.2), run_time=0.4)
            self.wait(0.5)
        self.play(Create(arrow(checks, st)), FadeIn(st), run_time=0.5)
        self.say("This is the one step that is hard to undo, so it goes last, on its own.")

        self.recap([
            "Expand: add the new, empty and nullable.",
            "Migrate: write both, read new-then-old, backfill in small batches.",
            "Contract: drop the old only when no reader is left.",
            "Three releases, each with its own way back.",
        ])


class M33E4(Deep):
    title = "33 · Exercise 4 · One line, one plant, everyone"
    goal = "A new OEE screen is installed in every plant, switched off. Now turn it on, carefully."
    parts = ["Deploy is not release", "Rings", "Most specific wins", "The kill switch", "Remember"]

    def story(self):
        self.part()
        a = row_box("deploy", "the code is installed", BLUE, w=3.4).move_to([-3.2, 0.2, 0])
        b = row_box("release", "people can use it", GREEN, w=3.4).move_to([3.2, 0.2, 0])
        sw = box("flag: off", ORANGE, w=1.8, h=0.6, size=18).move_to([0, 0.2, 0])
        self.show(a, b, sw)
        self.play(Create(arrow(a, sw)), Create(arrow(sw, b)), run_time=0.5)
        self.say("The new screen ships in the normal release, behind a flag that is off.")
        self.say("Turning it on is a setting, not a release. Turning it off again is too.")

        self.part()
        rings = VGroup(row_box("ring 0", "berlin / L3", YELLOW, w=2.6), row_box("ring 1", "berlin, all lines", TEAL, w=2.6),
                       row_box("ring 2", "every plant", GREEN, w=2.6)).arrange(RIGHT, buff=1.1).move_to([0, 0.4, 0])
        days = VGroup(mono("3 days", 15, DIM), mono("1 week", 15, DIM))
        self.show(rings[0])
        self.say("First one pilot line, where an engineer is standing next to it.")
        for i in (1, 2):
            ar = arrow(rings[i - 1], rings[i])
            days[i - 1].next_to(ar, UP, buff=0.12)
            self.play(Create(ar), FadeIn(days[i - 1]), FadeIn(rings[i]), run_time=0.5)
            self.wait(0.6)
        self.say("Each ring runs for days before the next. A problem only ever reaches a few lines.")

        self.part()
        hd = VGroup(label("setting", 16, DIM), label("berlin / L3", 16, DIM), label("berlin / L4", 16, DIM), label("ohio / L1", 16, DIM))
        xs = [-4.4, -1.0, 1.8, 4.6]
        for h, x in zip(hd, xs):
            h.move_to([x, 1.2, 0])
        self.show(hd)
        rows = [("global: off", ["off", "off", "off"]), ("plant berlin: on", ["on", "on", "off"]), ("line berlin/L3: off", ["off", "on", "off"])]
        for i, (name, vals) in enumerate(rows):
            y = 0.5 - i * 0.75
            g = VGroup(mono(name, 16, FG).move_to([xs[0], y, 0]), *[mono(v, 17, GREEN if v == "on" else RED).move_to([xs[j + 1], y, 0]) for j, v in enumerate(vals)])
            self.play(FadeIn(g, shift=RIGHT * 0.2), run_time=0.4)
            self.wait(0.8)
        self.say("Line beats plant, plant beats global. L3 has the old scanner, so it stays off.")
        self.say("An unknown flag name is off. A typo never switches anything on.")

        self.part()
        lines = VGroup(*[box(n, GREEN, w=1.9, h=0.6, size=16) for n in ("berlin/L3", "berlin/L4", "ohio/L1", "ohio/L2", "pune/L1")]).arrange(RIGHT, buff=0.2).move_to([0, 0.3, 0])
        self.show(lines)
        self.say("Rolled out everywhere. Then at 02:10 the new screen slows the line PCs down.")
        kill = box("kill switch", RED, w=2.4, h=0.7, size=20).move_to([0, -1.2, 0])
        self.show(kill)
        self.play(*[l.rect.animate.set_stroke(RED).set_fill(RED, opacity=0.14) for l in lines], run_time=0.5)
        self.win("One setting, off everywhere, in seconds. It beats every other rule.")

        self.recap([
            "Ship code switched off; release it with a setting.",
            "Rings: one line, one plant, then everyone, with days in between.",
            "Most specific wins: line, then plant, then global.",
            "The kill switch wins over all. Unknown means off. Remove old flags.",
        ])


class M33E5(Deep):
    title = "33 · Exercise 5 · Live in one step, back in one step"
    goal = "Version 2.5.0 of the MES service, Saturday 02:00. The shift starts at 06:00."
    parts = ["Overwrite in place", "Two slots", "Healthy in a row", "Watch, then roll back", "Remember"]

    def slots(self, blue_v, green_v, live="blue"):
        b = row_box("blue", blue_v, BLUE, w=2.8).move_to([-3.0, -0.8, 0])
        g = row_box("green", green_v, GREEN, w=2.8).move_to([3.0, -0.8, 0])
        r = box("router", DIM, w=1.8, h=0.6, size=18).move_to([0, 1.0, 0])
        a = Arrow(r.get_bottom(), (b if live == "blue" else g).get_top(), buff=0.1, color=YELLOW, stroke_width=4)
        return b, g, r, a

    def story(self):
        self.part()
        s = row_box("the server", "2.4.0", BLUE, w=3.0).move_to([0, 0.0, 0])
        self.show(s)
        self.say("The old way: stop the service, copy the new files over the old ones, start it.")
        swap = row_box("the server", "2.5.0  (crashes)", RED, w=3.0).move_to(s)
        self.play(Transform(s, swap), run_time=0.5)
        self.warn("It fails at 05:30. 2.4.0 is gone, and reinstalling it takes an hour.")

        self.part()
        b, g, r, a = self.slots("2.4.0  live", "empty")
        self.show(b, g, r, a)
        self.say("Two installations side by side. The router sends traffic to one of them.")
        g2 = row_box("green", "2.5.0  starting", GREEN, w=2.8).move_to(g)
        self.play(Transform(g, g2), run_time=0.4)
        self.say("The new version goes into the idle slot. The live one is not touched.")

        self.part()
        b, g, r, a = self.slots("2.4.0  live", "2.5.0  idle")
        self.show(b, g, r, a)
        answers = [True, False, True, True, True]
        count = mono("in a row: 0", 18, YELLOW).move_to([3.0, 0.7, 0])
        self.show(count)
        n = 0
        dots = VGroup()
        for i, ok in enumerate(answers):
            n = n + 1 if ok else 0
            d = mark(ok, [1.8 + i * 0.6, -2.1, 0], 24)
            dots.add(d)
            new = mono("in a row: " + str(n), 18, YELLOW).move_to(count)
            self.play(FadeIn(d), Transform(count, new), run_time=0.35)
            self.wait(0.3)
        self.say("Three healthy answers in a row. One bad answer starts the count again.")
        a2 = Arrow(r.get_bottom(), g.get_top(), buff=0.1, color=YELLOW, stroke_width=4)
        g2 = row_box("green", "2.5.0  live", GREEN, w=2.8).move_to(g)
        b2 = row_box("blue", "2.4.0  still running", BLUE, w=2.8).move_to(b)
        self.play(Transform(a, a2), Transform(g, g2), Transform(b, b2), run_time=0.5)
        self.win("Only now does traffic move: one step.")

        self.part()
        b, g, r, a = self.slots("2.4.0  still running", "2.5.0  live", live="green")
        self.show(b, g, r, a)
        rate = mono("errors: 0.4 %", 18, GREEN).move_to([3.0, 0.7, 0])
        self.show(rate)
        for v, col in (("errors: 1.1 %", YELLOW), ("errors: 7.9 %", RED)):
            self.play(Transform(rate, mono(v, 18, col).move_to(rate)), run_time=0.4)
            self.wait(0.5)
        self.warn("The error rate climbs above the limit during the watch window.")
        a2 = Arrow(r.get_bottom(), b.get_top(), buff=0.1, color=YELLOW, stroke_width=4)
        self.play(Transform(a, a2), run_time=0.5)
        self.win("Traffic goes back to 2.4.0 automatically, in one step. The shift starts on time.")

        self.recap([
            "Never install over the running version.",
            "Install in the idle slot; switch only after healthy answers in a row.",
            "Watch the error rate after the switch; go back automatically.",
            "Keep the old version running for a while: rollback is the same one step.",
        ])


class M33E6(Deep):
    title = "33 · Exercise 6 · Every message ever sent, on every build"
    goal = "Somebody edits the upgrade chain next year. How do they know nothing old broke?"
    parts = ["Saved payloads", "Run them all", "Remember"]

    def story(self):
        self.part()
        files = VGroup(*[box(n, BLUE, w=4.0, h=0.5, size=15, font=MONO) for n in
                         ("v1-line1-2019.json", "v1-no-rejects.json", "v2-plantB.json", "v2-with-oee.json",
                          "v3-plantA.json", "v3-good-410.0.json")]).arrange(DOWN, buff=0.12).move_to([-3.4, -0.4, 0])
        self.show(files)
        self.say("Every time a sender changes, save a REAL message from it next to the tests.")
        exp = VGroup(mono("known to mean:", 16, DIM), mono("L1, 120 good, 4 scrap", 17, GREEN)).arrange(DOWN, buff=0.15, aligned_edge=LEFT).move_to([2.8, 1.0, 0])
        self.show(exp)
        self.say("With each one, write down what it is known to mean. Include the odd ones: 410.0, a missing field.")

        self.part()
        files = VGroup(*[box(n, BLUE, w=3.6, h=0.5, size=15, font=MONO) for n in
                         ("v1-line1-2019", "v1-no-rejects", "v2-plantB", "v2-with-oee", "v3-plantA", "v3-good-410.0")]).arrange(DOWN, buff=0.12).move_to([-4.4, -0.4, 0])
        pipe = row_box("today's code", "upgrade + read", PURPLE, w=2.6).move_to([-0.6, -0.4, 0])
        self.show(files, pipe)
        out = VGroup()
        for i, f in enumerate(files):
            tok = token("", YELLOW, 12)
            self.travel(tok, f, pipe, t=0.25)
            ok = i != 0
            text = "ok" if ok else "good expected 120, got 124"
            m = mono(text, 15, GREEN if ok else RED).move_to([3.6, f.get_y(), 0])
            out.add(m)
            self.play(FadeIn(m), run_time=0.25)
        self.say("A change dropped \"- rejects\". It still parses. Only the saved 2019 message notices.")
        self.say("Keep going after a failure: the whole list is the useful answer.")
        self.win("This runs on every build, so the mistake never reaches a plant.")

        self.recap([
            "Save a real message from every sender version, forever.",
            "Write down what each one is known to mean.",
            "Run them all through today's code on every build.",
            "Check the numbers, not just that it parsed.",
        ])
