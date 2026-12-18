from lib import *


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


def table(header, lines, size=18, at=(0, 0.6), color=BLUE):
    """A small table: a header row in DIM, then one mono row per line, on a panel."""
    head = mono(header, size, DIM)
    body = [mono(l, size, FG) for l in lines]
    g = VGroup(head, *body).arrange(DOWN, buff=0.12, aligned_edge=LEFT)
    panel = RoundedRectangle(corner_radius=0.12, width=g.width + 0.5, height=g.height + 0.35,
                             stroke_color=color, stroke_width=1.5, fill_color=PANEL, fill_opacity=1)
    panel.move_to(g)
    t = VGroup(panel, g).move_to([at[0], at[1], 0])
    t.head, t.rows, t.panel = head, body, panel
    return t


def mark_row(scene, t, i, color=YELLOW, t_=0.3):
    r = SurroundingRectangle(t.rows[i], color=color, buff=0.05, stroke_width=2)
    scene.play(Create(r), run_time=t_)
    return r


class M36E1(Deep):
    title = "36 · Exercise 1 · What is it now"
    goal = "The dashboard needs every machine's newest reading. Millions of rows, one query."
    parts = ["Two obvious ways", "Number them, newest first", "Keep every machine", "Remember"]

    def story(self):
        self.part()
        dash = box("dashboard", BLUE, w=2.4, h=0.9, size=16).move_to([-4.8, 0.6, 0])
        db = box("SQL Server", TEAL, w=2.6, h=0.9, size=16).move_to([4.4, 0.6, 0])
        self.show(dash, db)
        for k in range(5):
            self.travel(token("machine " + str(k + 6), YELLOW, 12), dash.get_right() + RIGHT * 0.3, db.get_left() + LEFT * 0.3, t=0.25)
        self.warn("One query per machine: forty machines, forty round trips, every few seconds.")
        self.hide(dash, db)
        t = table("MachineId  ReadAt   Temperature", ["6          06:02    73.0", "6          06:02    73.4", "7          06:05    41.2"], at=(0, 0.5))
        q = mono("GROUP BY MachineId ... MAX(ReadAt), join back", 15, ORANGE).next_to(t, UP, buff=0.3)
        self.show(q, t)
        a = mark_row(self, t, 0, RED)
        b = mark_row(self, t, 1, RED)
        self.warn("The classic GROUP BY MAX query: two readings at 06:02, so Filler 1 comes back TWICE.")

        self.part()
        t = table("MachineId  ReadAt   Id  Temperature   Rn",
                  ["6          06:02     6  73.4           1",
                   "6          06:02     5  73.0           2",
                   "6          06:01     4  72.5           3",
                   "7          06:05     8  41.2           1",
                   "7          06:00     7  40.0           2"], at=(0, 0.35))
        self.show(t)
        self.say("ROW_NUMBER() OVER (PARTITION BY MachineId ORDER BY ReadAt DESC, Id DESC)")
        p1 = SurroundingRectangle(VGroup(*t.rows[0:3]), color=BLUE, buff=0.06)
        p2 = SurroundingRectangle(VGroup(*t.rows[3:5]), color=PURPLE, buff=0.06)
        self.show(p1, p2)
        self.say("PARTITION BY: each machine is counted on its own. The count starts at 1 again.")
        self.say("ORDER BY ReadAt DESC: newest first. The same time? Then the higher Id is newer.")
        r1 = mark_row(self, t, 0, GREEN)
        r2 = mark_row(self, t, 3, GREEN)
        self.win("Exactly one row per machine has number 1. Ties cannot make two.")

        self.part()
        ms = VGroup(*[box(n, BLUE, w=2.3, h=0.6, size=15) for n in ["Filler 1", "Capper 1", "Filler 2", "Mixer", "Oven"]]).arrange(DOWN, buff=0.12).move_to([-4.3, 0.1, 0])
        vals = ["73.4", "41.2", "69.9", "55.0", "NULL"]
        rs = VGroup(*[box(v, GREEN if v != "NULL" else DIM, w=1.6, h=0.6, size=15, font=MONO) for v in vals]).arrange(DOWN, buff=0.12).move_to([1.6, 0.1, 0])
        self.show(ms)
        self.say("Start from the list that must be complete: the machines.")
        for i in range(5):
            self.play(GrowArrow(arrow(ms[i], rs[i])), FadeIn(rs[i]), run_time=0.25)
        self.say("LEFT JOIN the rows numbered 1. The oven has never sent a reading: it stays, with NULL.")
        self.win("One query. Every machine. One row each.")

        self.recap([
            "Newest per group: ROW_NUMBER() OVER (PARTITION BY ... ORDER BY ... DESC), keep 1.",
            "Always add a unique tie-breaker to that ORDER BY.",
            "Number in a CTE, filter in the outer query: WHERE cannot see window functions.",
            "LEFT JOIN from the complete list, with the Rn = 1 condition in the ON.",
        ])


class M36E2(Deep):
    title = "36 · Exercise 2 · Parts from a counter"
    goal = "The PLC only says how many parts since it started. And sometimes it restarts."
    parts = ["Look at the row before", "The counter restarted", "Add it up", "Remember"]

    def samples(self):
        return table("SampledAt  Value   previous   parts",
                     ["06:00       1000   NULL",
                      "06:15       1120   1000       120",
                      "06:30       1250   1120       130",
                      "06:45         30   1250       ?",
                      "07:00        180     30       150"], at=(0, 0.5))

    def story(self):
        self.part()
        t = self.samples()
        self.show(t)
        self.say("Every 15 minutes the historian writes down the counter. It only ever grows.")
        self.say("Parts in an interval = this value minus the previous one.")
        self.say("LAG(Value) OVER (ORDER BY SampledAt): the previous row's value, on this row.")
        mark_row(self, t, 0, DIM)
        self.say("The first sample has no previous one. It starts no interval: leave it out.")

        self.part()
        t = self.samples()
        self.show(t)
        mark_row(self, t, 3, RED)
        bad = mono("30 - 1250 = -1220 parts ?", 17, RED).next_to(t, DOWN, buff=0.35)
        self.show(bad)
        self.warn("The PLC restarted at 06:40. The counter began again at 0. Minus 1,220 parts makes no sense.")
        good = mono("it went DOWN: a reset, so parts = 30", 17, GREEN).move_to(bad)
        self.play(Transform(bad, good), run_time=0.4)
        self.win("A drop means a reset. Since then it made exactly what it shows now.")
        self.say("CASE WHEN Value >= PrevValue THEN Value - PrevValue ELSE Value END")

        self.part()
        parts = [120, 130, 30, 150]
        totals = [120, 250, 280, 430]
        times = ["06:00-06:15", "06:15-06:30", "06:30-06:45", "06:45-07:00"]
        for i, (p, s, tm) in enumerate(zip(parts, totals, times)):
            x = -4.5 + i * 3.0
            b = Rectangle(width=1.4, height=p / 70, fill_color=BLUE, fill_opacity=0.5, stroke_color=BLUE)
            b.move_to([x, -1.5 + p / 140, 0])
            lab = mono(str(p) + " parts", 14, FG).next_to(b, UP, buff=0.08)
            when = mono(tm, 13, DIM).move_to([x, -1.8, 0])
            tot = mono("total " + str(s), 15, YELLOW).move_to([x, -2.3, 0])
            self.play(GrowFromEdge(b, DOWN), FadeIn(lab), FadeIn(when), run_time=0.35)
            self.play(FadeIn(tot), run_time=0.2)
        self.say("SUM(Parts) OVER (ORDER BY ToTime ROWS UNBOUNDED PRECEDING): a running total.")
        self.win("Parts per interval and the total so far, for the shift board, in one query.")

        self.recap([
            "LAG and LEAD read the previous and next row, without a self-join or a loop.",
            "Filter to one machine inside the CTE, before LAG, or machines run into each other.",
            "Absolute counters reset. A drop is a reset, not negative production.",
            "A window SUM with ROWS UNBOUNDED PRECEDING is a running total.",
        ])


class M36E3(Deep):
    title = "36 · Exercise 3 · How long was it down"
    goal = "Machines log each change of state. How long was each one stopped this shift?"
    parts = ["Events into periods", "The edges of the shift", "Add it up", "Remember"]

    # minutes after 05:30
    CAPPER = [(20, RED), (40, GREEN), (90, RED), (95, GREEN), (120, RED), (121, GREEN)]
    FILLER = [(0, GREEN), (50, RED), (65, GREEN), (130, RED)]

    def stage(self, events=True):
        lanes = Lanes(["Capper 1", "Filler 1"], 150, x0=-4.9, x1=6.3, top=0.9, gap=1.3)
        ticks = VGroup()
        for m, txt in ((0, "05:30"), (30, "06:00"), (90, "07:00"), (150, "08:00")):
            ticks.add(mono(txt, 13, DIM).move_to([lanes.x(m), -1.0, 0]))
        dots = VGroup()
        if events:
            for lane, evs in ((0, self.CAPPER), (1, self.FILLER)):
                for m, c in evs:
                    dots.add(Dot([lanes.x(m), lanes.top - lane * lanes.gap, 0], color=c, radius=0.08))
        key = VGroup(Dot(color=RED, radius=0.07), label("stopped or fault", 13, RED),
                     Dot(color=GREEN, radius=0.07), label("running", 13, GREEN)).arrange(RIGHT, buff=0.15).move_to([3.6, 1.75, 0])
        return lanes, ticks, dots, key

    def periods(self, lanes, clip=False):
        spans = [(0, 20, 40), (0, 90, 95), (0, 120, 121), (1, 50, 65), (1, 130, 150)]
        out = VGroup()
        for lane, a, b in spans:
            if clip:
                a = max(a, 30)
            out.add(lanes.bar(lane, a, b, "", RED))
        return out

    def story(self):
        self.part()
        lanes, ticks, dots, key = self.stage()
        self.show(lanes, ticks, key)
        self.show(dots)
        self.say("The table holds events: 'stopped at 05:50', 'running at 06:10'. Not periods.")
        self.say("LEAD(ChangedAt) gives each event the time of the NEXT one: now each row is a period.")
        bars = self.periods(lanes)
        self.play(*[GrowFromEdge(b[0], LEFT) for b in bars], run_time=0.6)
        self.win("Each red bar is a stop, from its own event to the next event of the same machine.")

        self.part()
        lanes, ticks, dots, key = self.stage()
        bars = self.periods(lanes)
        start = lanes.mark(30, "shift 06:00", YELLOW, lanes=2)
        self.add(lanes, ticks, key, dots, bars)
        self.show(start)
        self.flash(bars[0], RED)
        self.warn("Read only rows from 06:00 on, and the capper's stop from 05:50 is gone.")
        self.say("Keep every period that ENDS after the shift starts, even when it began before.")
        self.play(Transform(bars[0], lanes.bar(0, 30, 40, "", ORANGE)), run_time=0.5)
        self.say("Then clip it to the shift: only the 10 minutes after 06:00 count.")
        self.flash(bars[4], RED)
        self.say("Filler 1 went into fault at 07:40 and nothing since. LEAD has no next row.")
        self.win("Give LEAD a default, the end of the window: LEAD(ChangedAt, 1, @to).")

        self.part()
        lanes, ticks, dots, key = self.stage()
        bars = self.periods(lanes, clip=True)
        start = lanes.mark(30, "shift 06:00", YELLOW, lanes=2)
        self.add(lanes, ticks, key, dots, bars, start)
        res = rows(["Capper 1   600 + 300 + 60 s  =  960 s, 3 stops",
                    "Filler 1   900 + 1200 s      = 2100 s, 2 stops"], 16, YELLOW).move_to([0.6, -1.9, 0])
        self.show(res)
        self.say("DATEDIFF(SECOND, start, end) for each clipped period, then SUM and COUNT per machine.")
        self.win("The availability part of OEE, straight from the event log, in one query.")

        self.recap([
            "Events become periods with LEAD: a state lasts until the next change.",
            "No next change? LEAD's default: the end of the window.",
            "Keep periods that overlap the window, then clip both ends.",
            "Faults are downtime too: State <> 'Running'.",
        ])


class M36E4(Deep):
    title = "36 · Exercise 4 · Everything under Packaging"
    goal = "Site, area, line, machine: a tree of any depth, walked in one query."
    parts = ["One level at a time", "A query that uses itself", "A loop in the data", "Remember"]

    def tree(self):
        root = box("Packaging", BLUE, w=2.4, h=0.6, size=15).move_to([0, 1.6, 0])
        l1 = box("Line 1", BLUE, w=1.9, h=0.6, size=15).move_to([-2.6, 0.4, 0])
        l2 = box("Line 2", BLUE, w=1.9, h=0.6, size=15).move_to([2.6, 0.4, 0])
        m1 = box("Filler 1", BLUE, w=1.9, h=0.6, size=15).move_to([-3.9, -0.8, 0])
        m2 = box("Capper 1", BLUE, w=1.9, h=0.6, size=15).move_to([-1.4, -0.8, 0])
        m3 = box("Filler 2", BLUE, w=1.9, h=0.6, size=15).move_to([2.6, -0.8, 0])
        edges = VGroup(*[Line(a.get_bottom(), b.get_top(), color=BORDER, stroke_width=2)
                         for a, b in [(root, l1), (root, l2), (l1, m1), (l1, m2), (l2, m3)]])
        return VGroup(edges, root, l1, l2, m1, m2, m3)

    def story(self):
        self.part()
        t = self.tree()
        self.show(t)
        self.say("Every row of dbo.Equipment points at its parent. How deep does it go? It depends.")
        self.warn("A loop in C#, one query per level: as many round trips as the tree is deep.")
        self.warn("Three self-joins in SQL: correct until somebody adds a fourth level.")

        self.part()
        t = self.tree()
        edges, root, l1, l2, m1, m2, m3 = t
        self.show(t)
        for b in (root, l1, l2, m1, m2, m3):
            b.rect.set_stroke(DIM).set_fill(DIM, opacity=0.08)
        self.recolor(root, GREEN)
        self.say("The anchor: the starting row. Depth 0, path 'Packaging'.")
        self.play(*[b.rect.animate.set_stroke(GREEN).set_fill(GREEN, opacity=0.14) for b in (l1, l2)], run_time=0.4)
        self.say("Round 1: the children of what was found so far. Depth 1, path 'Packaging / Line 1'.")
        self.play(*[b.rect.animate.set_stroke(GREEN).set_fill(GREEN, opacity=0.14) for b in (m1, m2, m3)], run_time=0.4)
        self.say("Round 2: their children. Depth 2. Round 3 finds nothing new, and the query stops.")
        self.win("WITH tree AS (anchor UNION ALL children-of-tree): any depth, one statement.")

        self.part()
        t = self.tree()
        edges, root, l1, l2, m1, m2, m3 = t
        self.show(t)
        loop = CurvedArrow(m1.get_left() + LEFT * 0.05, root.get_left() + LEFT * 0.05, angle=-TAU / 4, color=RED)
        self.play(Create(loop), run_time=0.5)
        self.warn("A bad edit: Packaging's parent is now Filler 1. Each round finds the same nodes again.")
        stop = mono("OPTION (MAXRECURSION 32)  ->  error 530", 16, YELLOW).move_to([0, -2.0, 0])
        self.show(stop)
        self.win("A recursion limit: the query fails fast with a clear error instead of running on.")

        self.recap([
            "Recursive CTE: an anchor, UNION ALL, and a part that joins to the CTE itself.",
            "Each round adds the children of the rows found in the round before.",
            "Both halves must return the same types: CAST the path in both.",
            "OPTION (MAXRECURSION n) turns a loop in the data into an error.",
        ])


class M36E5(Deep):
    title = "36 · Exercise 5 · Save the whole list in one trip"
    goal = "3,000 settings: some new, some changed, most the same. One round trip, no races."
    parts = ["Row by row", "One parameter that is a table", "Two people, same moment", "Remember"]

    def story(self):
        self.part()
        app = box("screen", BLUE, w=2.2, h=0.9, size=16).move_to([-4.8, 0.6, 0])
        db = box("SQL Server", TEAL, w=2.6, h=0.9, size=16).move_to([4.4, 0.6, 0])
        self.show(app, db)
        for s in ("exists Speed?", "UPDATE Speed", "exists Mode?", "INSERT Mode"):
            self.travel(token(s, YELLOW, 12), app.get_right() + RIGHT * 0.3, db.get_left() + LEFT * 0.3, t=0.3)
        self.warn("'Does it exist? Then update, else insert': two round trips per setting. 6,000 for the import.")
        self.warn("One IN (...) with a parameter per value? SQL Server stops at 2,100 parameters.")

        self.part()
        tvp = table("@rows  dbo.SettingList", ["Speed        130", "Temperature  72", "Pressure     2.5", "... 3,000 rows"], at=(-3.4, 0.2), color=YELLOW)
        self.show(tvp)
        self.say("A table-valued parameter: the whole list as ONE parameter, of a table type.")
        t = table("dbo.MachineSettings (machine 6)", ["Speed        120", "Temperature  72"], at=(3.4, 0.6), color=TEAL)
        self.show(t)
        a1 = arrow(tvp.rows[0], t.rows[0], ORANGE, "UPDATE: differs", 13)
        self.play(GrowArrow(a1.arr), FadeIn(a1.text), run_time=0.4)
        self.say("UPDATE ... FROM @rows JOIN: only where the value really differs.")
        new = mono("Pressure     2.5", 15, GREEN).next_to(t, DOWN, buff=0.3)
        self.show(new)
        self.say("INSERT ... WHERE NOT EXISTS: only the names that are missing.")
        res = mono("1 inserted · 1 updated · 1 unchanged", 16, GREEN).move_to([0, -2.2, 0])
        self.show(res)
        self.win("@@ROWCOUNT after each statement says what happened. One round trip in total.")

        self.part()
        lanes = Lanes(["Ana", "Ben"], 10, x0=-4.2, x1=5.8, top=0.8, gap=1.0)
        self.show(lanes)
        self.grow(lanes.bar(0, 1, 3, "not there", BLUE), lanes.bar(1, 1.5, 3.5, "not there", BLUE))
        self.grow(lanes.bar(0, 4, 5, "INSERT", GREEN), lanes.bar(1, 4.5, 5.5, "INSERT", RED))
        self.warn("Both looked before either inserted. Ben's insert fails with a duplicate key.")
        self.say("WITH (UPDLOCK, HOLDLOCK) on what you read: the lock is held until COMMIT.")
        self.win("Ben waits for Ana, then sees her row and updates instead.")

        self.recap([
            "Send lists as one table-valued parameter: one trip, no 2,100 limit.",
            "Upsert = UPDATE what differs + INSERT what is missing, in one transaction.",
            "UPDLOCK, HOLDLOCK on the reads, or two callers insert the same row.",
            "Compare exact values (COLLATE ..._BIN2) when case matters.",
        ])


class M36E6(Deep):
    title = "36 · Exercise 6 · What was the recipe at 02:00"
    goal = "A bad batch at 02:00. The recipe was edited twice since. What did the line run with?"
    parts = ["Only today's values", "The server keeps every version", "Remember"]

    def story(self):
        self.part()
        t = table("dbo.Recipes", ["Tomato soup   88.0 °C   by ben"], at=(0, 0.8), color=TEAL)
        self.show(t)
        self.say("An UPDATE overwrites. The table knows only the newest values.")
        self.warn("An audit table written by the application? One screen forgot to write to it.")

        self.part()
        lanes = Lanes(["Recipe 1"], 12, x0=-4.6, x1=6.0, top=-0.4)
        self.show(lanes)
        v1 = lanes.bar(0, 0, 4, "85.0 seed", BLUE)
        v2 = lanes.bar(0, 4, 8, "90.0 ana", PURPLE)
        v3 = lanes.bar(0, 8, 12, "88.0 ben", GREEN)
        self.grow(v1)
        self.say("A temporal table: every UPDATE moves the old row into a history table, with times.")
        self.grow(v2, v3)
        self.say("Each version has ValidFrom and ValidTo, set by the server, in UTC.")
        at = lanes.mark(5.5, "02:00", YELLOW, lanes=1)
        self.show(at)
        self.flash(v2)
        self.win("FOR SYSTEM_TIME AS OF '02:00': the version that was valid then. 90.0, by ana.")
        q = mono("FROM dbo.Recipes FOR SYSTEM_TIME AS OF @at", 16, YELLOW).move_to([0, 1.3, 0])
        self.show(q)
        self.say("The rest of the query is normal SQL. FOR SYSTEM_TIME ALL returns every version.")
        self.warn("It does not record WHO. That is the ChangedBy column, set by the application.")

        self.recap([
            "System-versioned temporal table: the server keeps every old version.",
            "AS OF a moment: the table as it was. ALL: the whole history.",
            "Times are UTC and datetime2. Send them as DbType.DateTime2.",
            "Who and why are your columns. The server only knows when.",
        ])


class M36E7(Deep):
    title = "36 · Exercise 7 · Two systems, one report"
    goal = "Orders in the ERP, lab results in the quality system. Combine them in C#."
    parts = ["A search per order", "Read once, look up", "Keys never match", "Remember"]

    def story(self):
        self.part()
        o = VGroup(*[box(n, BLUE, w=1.9, h=0.55, size=14, font=MONO) for n in ["PO-1001", "PO-1002", "PO-1003"]]).arrange(DOWN, buff=0.15).move_to([-4.4, 0.3, 0])
        r = VGroup(*[box(n, TEAL, w=2.3, h=0.5, size=13, font=MONO) for n in ["PO-1002 salt", "PO-1001 salt", "PO-1003 pH", "PO-1001 visc"]]).arrange(DOWN, buff=0.1).move_to([3.6, 0.3, 0])
        self.show(o, r)
        self.say("No database sees both, so the join happens in C#.")
        for i in range(3):
            self.play(*[Indicate(x, color=YELLOW, scale_factor=1.03) for x in r], run_time=0.35)
        self.warn("results.Where(...) for every order: the whole list is searched again each time.")
        n = mono("50,000 orders x 200,000 results = 10,000,000,000 comparisons", 15, RED).move_to([0, -2.0, 0])
        self.show(n)

        self.part()
        o = VGroup(*[box(n, BLUE, w=1.9, h=0.55, size=14, font=MONO) for n in ["PO-1001", "PO-1002", "PO-1003"]]).arrange(DOWN, buff=0.15).move_to([-4.4, 0.3, 0])
        self.show(o)
        lk = table("lookup by order number", ["PO-1001 -> salt ✓, visc ✓", "PO-1002 -> salt ✗", "PO-1003 -> pH ✓"], at=(2.6, 0.4), color=YELLOW)
        self.show(lk)
        self.say("Read the results ONCE into a lookup: order number -> all its results. ToLookup.")
        for i in range(3):
            a = arrow(o[i], lk.rows[i], GREEN)
            self.play(GrowArrow(a), run_time=0.25)
        self.win("Each order finds its results in one step. Time grows with the rows, not rows times rows.")
        self.say("A missing order number gives an empty list: 'not tested'. No exception.")

        self.part()
        a = mono('ERP:  "PO-1002"', 18, BLUE).move_to([-2.8, 0.6, 0])
        b = mono('lab:  "po-1002 "', 18, TEAL).move_to([2.8, 0.6, 0])
        self.show(a, b)
        self.warn("Two systems, two spellings. Exact matching says: PO-1002 was never tested.")
        k = mono("Key(x) = x.Trim().ToUpperInvariant()", 18, GREEN).move_to([0, -0.8, 0])
        self.show(k)
        self.win("One key function, used on BOTH sides.")

        self.recap([
            "Data from two systems: read each side once.",
            "Put one side in a lookup (one-to-many) or dictionary, walk the other.",
            "Never a Where over all rows inside a loop over rows.",
            "Normalise keys in one place, on both sides.",
        ])


class M36E8(Deep):
    title = "36 · Exercise 8 · The same questions in LINQ"
    goal = "EF6 turns C# into SQL. Make sure the whole question becomes ONE statement."
    parts = ["Where the work happens", "What EF6 can translate", "Remember"]

    def story(self):
        self.part()
        app = box("your code", BLUE, w=2.4, h=0.9, size=16).move_to([-4.6, 0.8, 0])
        db = box("SQL Server", TEAL, w=2.6, h=0.9, size=16).move_to([4.4, 0.8, 0])
        self.show(app, db)
        bad = mono("db.Readings.ToList().GroupBy(...)", 16, RED).move_to([0, -0.4, 0])
        self.show(bad)
        self.travel(token("every row", RED, 13), db.get_left() + LEFT * 0.3, app.get_right() + RIGHT * 0.3, t=0.6)
        self.warn("ToList() first: the whole table crosses the network, then C# groups it.")
        good = mono("db.Readings.GroupBy(...).Select(...)", 16, GREEN).move_to(bad)
        self.play(Transform(bad, good), run_time=0.4)
        self.travel(token("4 rows", GREEN, 13), db.get_left() + LEFT * 0.3, app.get_right() + RIGHT * 0.3, t=0.6)
        self.win("Keep it IQueryable: EF6 sends GROUP BY, and only the answer comes back.")
        self.say("query.ToString() shows the SQL before anything runs. Look at it.")

        self.part()
        t = table("C#                                  SQL", [
            "g.Count(), g.Average(...)          COUNT, AVG",
            "g.OrderByDescending().First...()   OUTER APPLY TOP (1)",
            "DbFunctions.TruncateTime(t)        CONVERT(... date)",
            "r.ReadAt.Date                      NotSupportedException",
            "LAG, running totals                write SQL"], at=(0, 0.4))
        self.show(t)
        self.flash(t.rows[3], RED)
        self.warn("r.ReadAt.Date compiles and works on lists. EF6 refuses it at run time.")
        self.say("Project with an object initialiser: new MachineAverage { MachineId = ... }.")
        self.say("Window functions, recursion, upserts: LINQ cannot say them. Use SQL for those.")

        self.recap([
            "Return IQueryable. ToList() runs it, and only at the end.",
            "Read the SQL: ToString() in EF6, ToQueryString() in EF Core.",
            "EF6 needs DbFunctions for dates, and object initialisers for projections.",
            "LINQ for the everyday queries, reviewed SQL for the rest.",
        ])
