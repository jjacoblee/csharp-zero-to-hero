from lib import *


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


def pages(n, color=BLUE, cols=20, size=0.22, at=(0, 0.4)):
    """A grid of small squares: pages of a table or an index."""
    g = VGroup(*[Square(side_length=size, stroke_color=color, stroke_width=1.2, fill_color=color, fill_opacity=0.12) for _ in range(n)])
    g.arrange_in_grid(cols=cols, buff=0.05).move_to([at[0], at[1], 0])
    return g


def light(scene, squares, color=YELLOW, t=0.6):
    scene.play(*[s.animate.set_fill(color, opacity=0.6).set_stroke(color) for s in squares], run_time=t)


class M37E1(Deep):
    title = "37 · Exercise 1 · Measure before you change anything"
    goal = "'The report is slow.' Count the work a query does, instead of guessing."
    parts = ["Milliseconds lie", "Count the pages", "Remember"]

    def story(self):
        self.part()
        runs = table("run   elapsed", ["1     2,310 ms", "2       240 ms", "3       890 ms"], at=(0, 0.5))
        self.show(runs)
        self.say("Run the same query three times. Three different times.")
        self.warn("The first run read from disk; then the pages were in memory; then a backup ran.")
        self.warn("A change 'made it faster'? You cannot tell from milliseconds on a busy server.")

        self.part()
        grid = pages(80, BLUE, 20, at=(0, 0.7))
        self.show(grid)
        self.say("SQL Server stores tables in 8 KB pages, and answers a query by reading pages.")
        light(self, grid, RED, t=0.8)
        a = mono("Table 'Readings'. Scan count 1, logical reads 1712", 16, RED).move_to([0, -1.1, 0])
        self.show(a)
        self.say("SET STATISTICS IO ON: after each statement, a message with the pages it read.")
        grid2 = pages(80, BLUE, 20, at=(0, 0.7))
        self.play(Transform(grid, grid2), run_time=0.3)
        light(self, grid[:3], GREEN, t=0.4)
        b = mono("Table 'Readings'. Scan count 1, logical reads 6", 16, GREEN).move_to([0, -1.6, 0])
        self.show(b)
        self.win("Logical reads are the same on every run. Compare THOSE between two versions.")
        self.say("The messages arrive on SqlConnection.InfoMessage. Parse them, add them up per table.")

        self.recap([
            "Logical reads: pages read. The honest measure of a query's work.",
            "SET STATISTICS IO ON, on the same connection, before the query.",
            "Messages arrive on InfoMessage, several lines at a time.",
            "Time is reported, not compared. Reads are compared.",
        ])


class M37E2(Deep):
    title = "37 · Exercise 2 · Let the index do its job"
    goal = "The index exists. The query still reads every entry of it. Why?"
    parts = ["A column inside a function", "A type that does not match", "Remember"]

    def story(self):
        self.part()
        idx = table("index (MachineId, ReadAt)", ["7  2026-01-09 23:59", "7  2026-01-10 00:00", "7  2026-01-10 00:15", "...", "7  2026-01-10 23:45", "7  2026-01-11 00:00"], at=(-3.3, 0.3))
        self.show(idx)
        bad = mono("DATEDIFF(DAY, ReadAt, @day) = 0", 17, RED).move_to([3.3, 1.2, 0])
        self.show(bad)
        self.say("The index is sorted by ReadAt. But the query does not ask about ReadAt...")
        self.warn("...it asks about DATEDIFF(ReadAt). SQL Server must compute it for EVERY entry to know.")
        good = mono("ReadAt >= @day AND ReadAt < @nextDay", 17, GREEN).move_to([3.3, 0.3, 0])
        self.show(good)
        r = SurroundingRectangle(VGroup(*idx.rows[1:5]), color=GREEN, buff=0.06)
        self.play(Create(r), run_time=0.4)
        self.win("A bare column and a range: seek to the first entry of the day, read until the next day.")
        f = mono("Temperature * 9/5 + 32 > @f   ->   Temperature > (@f - 32) * 5/9", 16, YELLOW).move_to([0, -2.1, 0])
        self.show(f)
        self.say("Same idea for arithmetic: move the work to the parameter side, once.")

        self.part()
        col = box("Status  varchar(10)", TEAL, w=4.2, h=0.8, size=17, font=MONO).move_to([-3.4, 0.9, 0])
        par = box("@status nvarchar(4000)", ORANGE, w=4.6, h=0.8, size=17, font=MONO).move_to([3.4, 0.9, 0])
        self.show(col, par)
        self.say("Dapper sends a C# string as nvarchar. The column is varchar.")
        conv = mono("CONVERT_IMPLICIT(nvarchar, Status) = @status", 17, RED).move_to([0, -0.3, 0])
        self.show(conv)
        self.warn("To compare, SQL Server converts the COLUMN, every row. The index on Status is scanned.")
        fix = mono("new DbString { Value = s, IsAnsi = true, Length = 10 }", 17, GREEN).move_to([0, -1.3, 0])
        self.show(fix)
        self.win("Send varchar to a varchar column: a seek again, 40 times fewer reads here.")

        self.recap([
            "Sargable: the column stands alone on one side of the comparison.",
            "Dates: a half-open range [day, next day), not a function of the column.",
            "Arithmetic: on the parameter, not on the column.",
            "Types: send the column's own type. Look for CONVERT_IMPLICIT in plans.",
        ])


class M37E3(Deep):
    title = "37 · Exercise 3 · An index made for the query"
    goal = "WHERE MachineId = @m AND ReadAt >= @from ORDER BY ReadAt, forty times a minute."
    parts = ["No index: read it all", "Half an index", "Made for the query", "Remember"]

    def story(self):
        self.part()
        grid = pages(100, BLUE, 25, at=(0, 0.5))
        self.show(grid)
        light(self, grid, RED, t=0.8)
        self.warn("No index on MachineId: read every page of the table, about 1,800, then sort.")

        self.part()
        idx = table("index (MachineId)", ["7 -> row 1004", "7 -> row 1024", "7 -> row 1044", "..."], at=(-3.6, 0.5))
        tab = pages(40, BLUE, 10, at=(3.4, 0.5))
        self.show(idx, tab)
        self.say("An index on MachineId finds machine 7's rows quickly. It holds only MachineId.")
        for i, k in enumerate((3, 17, 29)):
            a = arrow(idx.rows[i], tab[k], ORANGE)
            self.play(GrowArrow(a), tab[k].animate.set_fill(ORANGE, opacity=0.6), run_time=0.3)
        self.warn("ReadAt and Temperature are in the table: one trip back per row. A Key Lookup.")
        self.warn("And the rows come out in table order: a Sort follows.")

        self.part()
        idx = table("IX_Readings_Dashboard (MachineId, ReadAt) INCLUDE (Temperature)",
                    ["6  02-04 17:15  71.2", "7  01-31 23:45  66.0", "7  02-01 00:00  66.1", "7  02-01 00:05  66.2", "7  ...", "8  01-01 00:00  60.4"], at=(0, 0.3))
        self.show(idx)
        self.say("Key: MachineId first (compared with =), then ReadAt (the range and the order).")
        r = SurroundingRectangle(VGroup(*idx.rows[2:5]), color=GREEN, buff=0.06)
        self.play(Create(r), run_time=0.4)
        self.win("Seek to 'machine 7, Feb 1', read forward: the rows are already in ReadAt order.")
        self.win("INCLUDE (Temperature): every column the query returns is in the index. No lookups.")
        n = mono("1,800 pages  ->  about 6", 20, GREEN).move_to([0, -2.2, 0])
        self.show(n)

        self.recap([
            "Equality columns first, then the one range or ORDER BY column.",
            "INCLUDE the other returned columns: no key lookups.",
            "Every index costs every write. Check usage stats, drop the unused.",
            "An index is designed for queries, not for columns.",
        ])


class M37E4(Deep):
    title = "37 · Exercise 4 · Read a plan like a senior"
    goal = "A plan is XML, often hundreds of lines. A few patterns matter. Find them."
    parts = ["The plan as a tree", "What to look for", "Remember"]

    def story(self):
        self.part()
        s = box("Sort", RED, w=2.0, h=0.6, size=15).move_to([0, 1.5, 0])
        n = box("Nested Loops", BLUE, w=2.6, h=0.6, size=15).move_to([0, 0.4, 0])
        a = box("Index Seek  IX_Machine", GREEN, w=3.6, h=0.6, size=14).move_to([-2.6, -0.8, 0])
        b = box("Clustered Index Seek  Lookup=\"true\"", ORANGE, w=5.0, h=0.6, size=14).move_to([2.6, -0.8, 0])
        lines = VGroup(Line(s.get_bottom(), n.get_top(), color=BORDER), Line(n.get_bottom(), a.get_top(), color=BORDER), Line(n.get_bottom(), b.get_top(), color=BORDER))
        self.show(lines, s, n, a, b)
        self.say("Each operator is a <RelOp> element. Its children are the operators that feed it.")
        self.say("PhysicalOp names it. A scan or seek has an <Object Table=... Index=...> inside.")
        self.flash(b, ORANGE)
        self.say("SSMS draws this one as 'Key Lookup'. In the XML it is a clustered seek with Lookup=\"true\".")

        self.part()
        items = [("Implicit conversion: CONVERT_IMPLICIT(...)", RED),
                 ("Index Scan / Clustered Index Scan / Table Scan", RED),
                 ("Key Lookup  (Lookup=\"true\")", ORANGE),
                 ("Sort, and 'spilled to tempdb'", ORANGE)]
        rows = VGroup(*[label(t, 19, c) for t, c in items]).arrange(DOWN, buff=0.35, aligned_edge=LEFT).move_to([0, 0.3, 0])
        for r in rows:
            self.show(r, t=0.3)
        self.say("Look for these, in this order. Each one has a usual fix (the table in the README).")
        self.say("Every element is in the showplan XML namespace: Ns + \"RelOp\", not \"RelOp\".")
        self.warn("Ignore the cost percentages at first. They are estimates, and often far off.")

        self.recap([
            "A plan is a tree of RelOp elements; PhysicalOp names each one.",
            "Look for conversions, scans, key lookups, sorts and spills.",
            "Key Lookup = clustered seek with Lookup=\"true\" in the XML.",
            "XML namespaces: forget them and every query finds nothing.",
        ])


class M37E5(Deep):
    title = "37 · Exercise 5 · Read without waiting, without lying"
    goal = "The display reads a total every second. Controllers update it all day."
    parts = ["The default: wait", "NOLOCK: a lie", "Snapshot: the last committed value", "Remember"]

    def stage(self):
        lanes = Lanes(["controller", "display"], 10, x0=-4.4, x1=6.0, top=0.9, gap=1.3)
        return lanes

    def story(self):
        self.part()
        lanes = self.stage()
        self.show(lanes)
        self.grow(lanes.bar(0, 1, 7, "UPDATE Good = 999 ... (still open)", ORANGE))
        self.grow(lanes.bar(1, 2, 7, "waiting for the lock", RED))
        self.warn("READ COMMITTED, the default: the reader waits until the writer commits or rolls back.")
        self.say("A slow writer freezes the display. Many readers pile up behind it.")

        self.part()
        lanes = self.stage()
        self.show(lanes)
        self.grow(lanes.bar(0, 1, 6, "UPDATE Good = 999", ORANGE), lanes.bar(1, 2, 4.2, "reads 999", RED))
        rb = lanes.bar(0, 6, 7.5, "ROLLBACK", RED)
        self.grow(rb)
        self.warn("WITH (NOLOCK): no waiting, and it showed 999, a value that never existed.")
        self.say("NOLOCK can also skip rows or count them twice while pages move. It is not 'fast', it is wrong.")

        self.part()
        lanes = self.stage()
        self.show(lanes)
        self.grow(lanes.bar(0, 1, 7, "UPDATE Good = 999 (open)", ORANGE), lanes.bar(1, 2, 4.2, "reads 100", GREEN))
        store = box("version store: Good = 100 (committed)", TEAL, w=6.2, h=0.7, size=15).move_to([0.6, -1.6, 0])
        self.show(store)
        self.win("SNAPSHOT isolation: read the last COMMITTED version, kept by SQL Server. No waiting.")
        self.say("BeginTransaction(IsolationLevel.Snapshot), read inside it, commit.")

        self.recap([
            "READ COMMITTED readers wait for writers. That is the default.",
            "NOLOCK never waits, and can return data that was never committed.",
            "SNAPSHOT reads the last committed version without waiting.",
            "The database must allow it: ALLOW_SNAPSHOT_ISOLATION ON (or RCSI).",
        ])


class M37E6(Deep):
    title = "37 · Exercise 6 · Deadlocks: rare by design, harmless when they happen"
    goal = "Stock moves from bin 1 to bin 2 and from bin 2 to bin 1, at the same time."
    parts = ["Crossing locks", "Always the same order", "Run the victim again", "Remember"]

    def bins(self):
        b1 = box("bin 1", TEAL, w=2.0, h=0.9, size=17).move_to([-1.6, 0.4, 0])
        b2 = box("bin 2", TEAL, w=2.0, h=0.9, size=17).move_to([1.6, 0.4, 0])
        a = box("move A: 1 -> 2", BLUE, w=2.9, h=0.8, size=15).move_to([-4.8, 0.4, 0])
        b = box("move B: 2 -> 1", PURPLE, w=2.9, h=0.8, size=15).move_to([4.8, 0.4, 0])
        return b1, b2, a, b

    def story(self):
        self.part()
        b1, b2, a, b = self.bins()
        self.show(b1, b2, a, b)
        h1 = arrow(a, b1, BLUE, "holds", 14)
        h2 = arrow(b, b2, PURPLE, "holds", 14)
        self.play(GrowArrow(h1.arr), FadeIn(h1.text), GrowArrow(h2.arr), FadeIn(h2.text), run_time=0.5)
        self.say("A locks bin 1 first, its source. B locks bin 2 first, its source.")
        w1 = CurvedArrow(a.get_bottom(), b2.get_bottom(), angle=TAU / 6, color=RED)
        w2 = CurvedArrow(b.get_top(), b1.get_top(), angle=TAU / 6, color=RED)
        self.play(Create(w1), Create(w2), run_time=0.6)
        self.warn("Now each wants the other's bin. Each waits for the other. For ever.")
        self.say("SQL Server notices within seconds, rolls one back: error 1205, the deadlock victim.")

        self.part()
        b1, b2, a, b = self.bins()
        self.show(b1, b2, a, b)
        h1 = arrow(a, b1, BLUE, "1st", 14)
        self.play(GrowArrow(h1.arr), FadeIn(h1.text), run_time=0.4)
        wait = mono("B also wants bin 1 first: it waits, holding nothing", 16, YELLOW).move_to([0, -1.2, 0])
        self.show(wait)
        self.win("Rule: lock the lowest Id first, whichever is the source. Now B simply queues behind A.")
        self.say("No cycle is possible when everybody takes locks in the same order.")

        self.part()
        lanes = Lanes(["attempt 1", "attempt 2"], 10, x0=-4.0, x1=6.0, top=0.9, gap=1.2)
        self.show(lanes)
        self.grow(lanes.bar(0, 0.5, 4, "1205: victim, rolled back", RED))
        self.grow(lanes.bar(1, 4.4, 9.6, "whole transaction again: OK", GREEN))
        self.say("Other code can still deadlock with yours. The victim's transaction is fully undone...")
        self.win("...so running the WHOLE transaction again is safe. Only for 1205, a few times, with a pause.")

        self.recap([
            "A deadlock needs two sessions taking locks in opposite orders.",
            "Same order everywhere (lowest Id first) makes it impossible between them.",
            "Error 1205: the whole transaction was rolled back. Retry all of it.",
            "Retry only deadlocks, a limited number of times. Log each one.",
        ])


class M37E7(Deep):
    title = "37 · Exercise 7 · Delete a year without stopping the plant"
    goal = "Millions of old events must go. The line keeps writing new ones meanwhile."
    parts = ["One huge DELETE", "Small batches", "Remember"]

    def story(self):
        self.part()
        lanes = Lanes(["purge", "line inserts"], 12, x0=-4.2, x1=6.0, top=0.9, gap=1.3)
        self.show(lanes)
        self.grow(lanes.bar(0, 0.5, 11, "DELETE ... WHERE At < @cutoff  (one transaction, 1 hour)", RED))
        self.grow(lanes.bar(1, 1.5, 11, "waiting: the table is locked", RED))
        self.warn("After about 5,000 row locks SQL Server takes ONE lock on the whole table.")
        self.warn("The log grows for an hour, and cancelling means rolling back for an hour.")

        self.part()
        lanes = Lanes(["purge", "line inserts"], 12, x0=-4.2, x1=6.0, top=0.9, gap=1.3)
        self.show(lanes)
        for k in range(5):
            x0 = 0.5 + k * 2.2
            self.grow(lanes.bar(0, x0, x0 + 1.5, "4,000", GREEN), lanes.bar(1, x0 + 1.55, x0 + 2.15, "", BLUE), t=0.3)
        self.say("DELETE TOP (4000) ... in a loop. Each batch is its own short transaction.")
        self.win("Between batches the line's inserts get through. Nothing waits for long.")
        self.say("Stop when a batch deletes fewer rows than its size: nothing old is left.")

        self.recap([
            "Never one huge DELETE or UPDATE on a table people are using.",
            "Batches under about 5,000 rows avoid escalation to a table lock.",
            "Each batch commits on its own. Progress survives a cancel.",
            "An index on the filter column keeps every batch cheap.",
        ])
