from lib import *


def db(x, y, text="database"):
    top = Ellipse(width=2.2, height=0.5, color=PURPLE, fill_opacity=0.25, stroke_width=2.5).move_to([x, y + 0.55, 0])
    body = Rectangle(width=2.2, height=1.1, color=PURPLE, fill_opacity=0.12, stroke_width=0).move_to([x, y, 0])
    sides = VGroup(Line([x - 1.1, y + 0.55, 0], [x - 1.1, y - 0.55, 0], color=PURPLE, stroke_width=2.5), Line([x + 1.1, y + 0.55, 0], [x + 1.1, y - 0.55, 0], color=PURPLE, stroke_width=2.5))
    bot = Arc(radius=1.1, start_angle=PI, angle=PI, color=PURPLE, stroke_width=2.5).stretch_to_fit_height(0.25).move_to([x, y - 0.67, 0])
    t = label(text, 16, FG).move_to([x, y - 0.05, 0])
    return VGroup(body, sides, bot, top, t)


class M10E1(Ex):
    title = "10 · Exercise 1 · OnModelCreating"
    goal = "Tell EF Core the rules of your tables: sizes, required columns, uniqueness."

    def story(self):
        code = CodeBlock("""
customer.Property(c => c.Name)
        .IsRequired().HasMaxLength(100);
customer.Property(c => c.Email).HasMaxLength(200);
customer.HasIndex(c => c.Email).IsUnique();
product.Property(p => p.Version)
       .IsConcurrencyToken();""", size=15).move_to([-3.3, -0.2, 0])
        sql = CodeBlock("""
CREATE TABLE Customers (
  Id    INTEGER PRIMARY KEY,
  Name  TEXT NOT NULL,   -- max 100
  Email TEXT NOT NULL    -- max 200
);
CREATE UNIQUE INDEX ... ON Customers (Email);""", size=14, plain=True).move_to([3.5, -0.2, 0])
        self.show(code)
        self.say("Your classes are the model. The fluent API adds what a C# class cannot say.")
        self.play(FadeIn(sql), run_time=0.5)
        self.focus(code, 0, 1); self.focus(sql, 2); self.say("Required + max length become column rules.", wait=1.2)
        self.focus(code, 3); self.focus(sql, 5); self.say("A unique index makes the DATABASE reject a second customer with the same email.", wait=1.4)
        self.focus(code, 4, 5, color=ORANGE)
        self.win("A concurrency token: EF checks this value has not changed when it saves (exercise 5).")


class M10E2(Deep):
    title = "10 · Exercise 2 · GetCustomerSummariesAsync"
    goal = "Ask the database for exactly the numbers you need, in one query."
    parts = ["The slow way: N + 1", "The idea: describe, then run once", "What travels over the wire", "Remember"]

    def story(self):
        self.part()
        app = box("your code", BLUE, w=2.4, size=18).move_to([-4.8, 0.2, 0])
        db = box("database", ORANGE, w=2.4, size=18).move_to([4.8, 0.2, 0])
        cnt = mono("round trips: 0", 18, YELLOW).move_to([0, -1.7, 0])
        self.show(app, db, cnt)

        def trip(text, n, t=0.3):
            self.travel(token(text, YELLOW, 12), app, db, t=t)
            self.play(Transform(cnt, mono(f"round trips: {n}", 18, YELLOW).move_to(cnt)), run_time=0.15)

        trip("all customers", 1, t=0.45)
        self.say("Step 1: load the customers. One trip to the database.")
        for i in range(5):
            trip(f"orders of #{i + 1}", i + 2, t=0.22)
        self.warn("Step 2: for EACH customer, load their orders. 1 trip + N more: the 'N + 1 problem'.")
        self.say("With 5 customers nobody notices. With 5000 it is 5001 trips and the page takes a minute.", color=ORANGE)

        self.part()
        steps = VGroup(*[box(t, PURPLE, w=3.0, h=0.7, size=15) for t in ["start from Customers", "sort by name", "pick: name, count, total"]]).arrange(RIGHT, buff=0.5).move_to([0, 0.9, 0])
        self.show(steps[0])
        self.say("A query is first only DESCRIBED. Nothing is sent to the database yet.")
        for i in (1, 2):
            self.play(FadeIn(arrow(steps[i - 1], steps[i])), FadeIn(steps[i]), run_time=0.4)
        self.say("Each further step adds to the description: how to sort, which values to pick.")
        sql = box("ONE statement in the database's own language (SQL)", GREEN, w=8.6, h=0.8, size=16).move_to([0, -1.0, 0])
        self.play(*[FadeIn(arrow(s.get_bottom(), sql.get_top() + RIGHT * (i - 1) * 2.6, DIM)) for i, s in enumerate(steps)], FadeIn(sql), run_time=0.5)
        self.say("Only when you ask for the results is the whole description translated and sent. Once.")
        self.win("Counting and adding up happen inside the database, which is what it is best at.")

        self.part()
        left = VGroup(label("load whole objects", 16, RED), cells(["Id", "Name", "Email", "Orders…", "Lines…"], RED, 13)).arrange(DOWN, buff=0.2).move_to([-3.4, 0.6, 0])
        right = VGroup(label("pick just what the screen shows", 16, GREEN), cells(["Name", "OrderCount", "Total"], GREEN, 13)).arrange(DOWN, buff=0.2).move_to([3.4, 0.6, 0])
        self.show(left)
        self.say("Loading entire customers with all their orders and lines moves a lot of data you do not show.")
        self.show(right)
        self.say("Picking three values per customer moves three values per customer.")
        row = VGroup(mono("Ada   2 orders   4200", 17, FG), mono("Bob   0 orders      0", 17, FG)).arrange(DOWN, buff=0.15, aligned_edge=LEFT).move_to([0, -1.6, 0])
        self.show(row)
        self.win("Bob has no orders and still appears, because the query started from customers.")

        self.recap([
            "Looping over objects and loading related data inside the loop = N + 1 trips.",
            "Describe the whole question first. It is sent as one statement.",
            "Ask for the values you need, not for whole objects.",
            "Counts and sums belong in the database, not in a C# loop.",
            "Start from the table whose rows must all appear in the result.",
        ])


class M10E3(Ex):
    title = "10 · Exercise 3 · GetOrderDetailsAsync"
    goal = "Load an object together with the related objects you are about to show."

    def story(self):
        o = box("Order #7", BLUE, w=2.2, size=18).move_to([-4.4, 0.5, 0])
        l1 = box("Line: 2 ×", GREEN, w=2.0, size=17).move_to([-0.8, 1.1, 0]); l2 = box("Line: 1 ×", GREEN, w=2.0, size=17).move_to([-0.8, -0.1, 0])
        p1 = box("Product: Mug", ORANGE, w=2.8, size=17).move_to([3.4, 1.1, 0]); p2 = box("Product: Pen", ORANGE, w=2.8, size=17).move_to([3.4, -0.1, 0])
        self.show(o)
        self.say("By default EF loads only the order. order.Lines would be empty.")
        self.play(GrowArrow(arrow(o.get_right(), l1.get_left())), GrowArrow(arrow(o.get_right(), l2.get_left())), FadeIn(l1), FadeIn(l2), run_time=0.6)
        self.note(".Include(o => o.Lines)", [-2.7, 1.85, 0], YELLOW, 16, True)
        self.play(GrowArrow(arrow(l1, p1)), GrowArrow(arrow(l2, p2)), FadeIn(p1), FadeIn(p2), run_time=0.6)
        self.note(".ThenInclude(l => l.Product)", [2.4, 1.85, 0], YELLOW, 16, True)
        self.say("Include follows a link. ThenInclude follows the next link from there.")
        nt = mono(".AsNoTracking()", 20, TEAL).move_to([0, -1.6, 0])
        self.show(nt)
        self.win("Read-only? AsNoTracking skips the change-tracking bookkeeping: faster, less memory.")


class M10E4(Ex):
    title = "10 · Exercise 4 · ApplyCategoryDiscountAsync"
    goal = "Change many rows with one UPDATE, without loading any of them."

    def story(self):
        rows = [("Mug", "kitchen", 1000), ("Pan", "kitchen", 3000), ("Pen", "office", 200)]
        tbl = VGroup(*[VGroup(cell(n, BLUE, 18, w=1.2), cell(c, PURPLE, 18, w=1.7), cell(p, GREEN, 18, w=1.2)).arrange(RIGHT, buff=0.06) for n, c, p in rows]).arrange(DOWN, buff=0.12).move_to([0, 0.6, 0])
        head = label("Products", 16, DIM).next_to(tbl, UP, buff=0.12)
        self.show(tbl, head)
        code = mono("Where(p => p.Category == \"kitchen\").ExecuteUpdateAsync(...)", 17, YELLOW).move_to([0, -1.0, 0])
        self.show(code)
        self.play(tbl[0][1].rect.animate.set_fill(YELLOW, 0.35), tbl[1][1].rect.animate.set_fill(YELLOW, 0.35), run_time=0.4)
        self.say("Where picks the rows. ExecuteUpdateAsync turns straight into UPDATE ... WHERE ...")
        n0 = cell(900, ORANGE, 18, w=1.2).move_to(tbl[0][2]); n1 = cell(2700, ORANGE, 18, w=1.2).move_to(tbl[1][2])
        self.play(Transform(tbl[0][2], n0), Transform(tbl[1][2], n1), run_time=0.5)
        self.say("10% off: price * (100 - 10) / 100. Whole-number maths, done by the database.")
        self.win("It returns the number of rows changed: 2. No entities loaded, no SaveChanges.")


class M10E5(Deep):
    title = "10 · Exercise 5 · TryRenameAsync"
    goal = "Two people edit the same row. The second save must notice, not overwrite."
    parts = ["The lost update", "The idea: a version number", "Watch the conflict", "Remember"]

    def story(self):
        self.part()
        ln = Lanes(["Ann", "database", "Ben"], total=10, x0=-3.4, x1=6.2, top=1.1, gap=1.0, size=17)
        self.show(ln)
        dbv = ln.bar(1, 0.2, 4.8, 'name = "Mouse"', ORANGE, 14)
        self.grow(dbv, t=0.4)
        self.grow(ln.bar(0, 0.6, 2.0, "loads", BLUE, 13), ln.bar(2, 1.0, 2.4, "loads", PURPLE, 13), t=0.5)
        self.say("Ann and Ben both open the same product. Each has their own copy on screen.")
        self.grow(ln.bar(0, 4.0, 5.2, "saves", BLUE, 13), t=0.4)
        d2 = ln.bar(1, 4.8, 7.4, '"Mouse Pro"', BLUE, 14)
        self.grow(d2, t=0.3)
        self.say("Ann renames it and saves. Fine.")
        self.grow(ln.bar(2, 6.6, 7.8, "saves", PURPLE, 13), t=0.4)
        d3 = ln.bar(1, 7.4, 9.8, '"Budget Mouse"', PURPLE, 14)
        self.grow(d3, t=0.3)
        self.warn("Ben saves his older copy a minute later. Ann's change is gone, and nobody was told.")

        self.part()
        rowb = VGroup(cell("Id 7", BLUE, 16, w=1.2), cell('"Mouse"', BLUE, 16, w=2.2), cell("Version 1", YELLOW, 16, w=2.2)).arrange(RIGHT, buff=0.1).move_to([0, 1.0, 0])
        self.show(rowb)
        self.say("Give every row a version number. Every change must increase it.")
        rule = VGroup(
            label("To save, you must prove you saw the LATEST version:", 17, FG),
            mono('"change row 7  IF its version is still 1"', 18, YELLOW),
        ).arrange(DOWN, buff=0.25).move_to([0, -0.7, 0])
        self.show(rule)
        self.say("The check and the change are one single step in the database. Nobody can slip in between.")
        self.say("Nothing is locked while people think. That is why it is called OPTIMISTIC concurrency.", color=GREEN)

        self.part()
        ln = Lanes(["Ann", "database", "Ben"], total=10, x0=-3.4, x1=6.2, top=1.1, gap=1.0, size=17)
        self.show(ln)
        self.grow(ln.bar(1, 0.2, 4.6, "version 1", ORANGE, 14), t=0.4)
        self.grow(ln.bar(0, 0.6, 2.0, "loads v1", BLUE, 13), ln.bar(2, 1.0, 2.4, "loads v1", PURPLE, 13), t=0.5)
        self.grow(ln.bar(0, 3.6, 5.0, "save if v1", BLUE, 13), t=0.4)
        self.grow(ln.bar(1, 4.6, 9.8, "version 2  (Ann's change)", BLUE, 14), t=0.4)
        self.say("Ann saves: 'change it if the version is still 1'. It is. One row changed, version becomes 2.")
        ben = ln.bar(2, 6.4, 7.8, "save if v1", RED, 13)
        self.grow(ben, t=0.4)
        self.warn("Ben saves with the same condition. The version is 2 now, so ZERO rows match.")
        res = label("0 rows changed  =  someone else was faster", 16, RED).move_to([ln.x(5.0), -1.95, 0])
        self.show(res, t=0.3)
        self.say("Entity Framework turns 'zero rows' into a concurrency exception. Ann's change survives.")
        self.win("The code reloads the current values and tells Ben: please look again.")

        self.recap([
            "Without a check, the last save silently overwrites everyone before it.",
            "A version number (concurrency token) travels with every copy of the row.",
            "Save = 'change it only if the version is still the one I read'.",
            "Zero rows changed means a conflict: reload, show it, let the user decide.",
            "No locks are held while users think, so it scales.",
        ])


class M10E6(Ex):
    title = "10 · Exercise 6 · GetProductPageAsync"
    goal = "Return one page of a long list, plus the total count."

    def story(self):
        items = list("ABCDEFGHIJ")
        row = cells(items, BLUE, 20, w=0.75, buff=0.1).move_to([0, 1.0, 0])
        t = label("10 products, ordered by name", 16, DIM).next_to(row, UP, buff=0.12)
        self.show(row, t)
        self.say("Always OrderBy before paging. Without an order, \"page 2\" has no meaning.")
        skip = SurroundingRectangle(VGroup(row[0], row[2]), color=RED, buff=0.06, corner_radius=0.1)
        take = SurroundingRectangle(VGroup(row[3], row[5]), color=GREEN, buff=0.06, corner_radius=0.1)
        sl = mono("Skip((page - 1) * pageSize) = Skip(3)", 17, RED).move_to([-2.6, -0.1, 0])
        tl = mono("Take(pageSize) = Take(3)", 17, GREEN).move_to([3.3, -0.1, 0])
        self.play(Create(skip), FadeIn(sl), run_time=0.5)
        self.play(Create(take), FadeIn(tl), run_time=0.5)
        self.say("Page 2 with 3 per page: skip the first 3, take the next 3.")
        res = mono("Items = [D, E, F]     Total = 10", 20, YELLOW).move_to([0, -1.3, 0])
        self.show(res)
        self.win("Two statements: a COUNT for the total, and a SELECT with LIMIT / OFFSET for the page.")
