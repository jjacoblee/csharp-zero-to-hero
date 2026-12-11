from lib import *


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


class M21E1(Ex):
    title = "21 · Exercise 1 · Connect"
    goal = "A connection string says where the server is and who you are. Then you open and ask."

    def story(self):
        parts = VGroup(
            box("where?", BLUE, w=3.0, h=0.9, size=17, sub="server + database"),
            box("who?", PURPLE, w=3.0, h=0.9, size=17, sub="Windows user, or name + password"),
            box("how?", TEAL, w=3.0, h=0.9, size=17, sub="encrypted, timeout, app name"),
        ).arrange(DOWN, buff=0.25).move_to([-4.6, -0.3, 0])
        self.show(parts)
        self.say("Every database connection needs the same three answers.")
        builder = box("builder", YELLOW, w=2.2, h=1.0, size=18, sub="one property each").move_to([-0.6, -0.3, 0])
        self.play(*[FadeIn(arrow(p, builder)) for p in parts], FadeIn(builder), run_time=0.5)
        text = box("one line of text", GREEN, w=3.4, h=1.0, size=18, sub="Server=...;Database=...;...").move_to([4.2, -0.3, 0])
        self.play(FadeIn(arrow(builder, text)), FadeIn(text), run_time=0.5)
        self.say("A builder takes each answer as a property and writes the text for you.")
        pw = mono("password:  p;ss=w'ord", 17, ORANGE).move_to([4.2, -1.7, 0])
        self.show(pw)
        self.warn("Glue the text yourself and a password with ; or = in it breaks the whole line.")
        self.win("The builder escapes such values. That is the reason to use it.")
        self.hide(parts, builder, text, pw, *[m for m in self.mobjects[3:] if isinstance(m, Arrow)])
        app = box("your code", BLUE, w=2.4, size=18).move_to([-4.8, 0.2, 0])
        pool = box("pool", YELLOW, w=2.0, size=18, sub="open connections").move_to([-0.6, 0.2, 0])
        db = box("SQL Server", ORANGE, w=2.6, size=18).move_to([4.4, 0.2, 0])
        self.show(app, pool, db, arrow(app, pool), arrow(pool, db))
        self.say("Open: you borrow a connection from a pool that .NET keeps for you.")
        self.travel(token("which database am I in?", YELLOW, 12), app, db, t=0.7)
        self.travel(token("CSharpCourse_M21", GREEN, 12), db, app, t=0.7)
        self.say("Ask for ONE value: a single answer comes back, not a table.")
        self.win("Done? The connection goes back to the pool for the next caller.")


class M21E2(Deep):
    title = "21 · Exercise 2 · Read rows"
    goal = "Send a question with values from outside, safely, and turn the answer into objects."
    parts = ["The danger: gluing text", "The fix: parameters", "Reading the answer", "Remember"]

    def story(self):
        self.part()
        sql = mono("... WHERE Category = '", 18, FG)
        hole = mono("Books", 18, YELLOW)
        end = mono("'", 18, FG)
        line = VGroup(sql, hole, end).arrange(RIGHT, buff=0.04).move_to([0, 0.9, 0])
        self.show(line)
        self.say("The tempting way: put the user's text straight into the SQL text.")
        self.say("With a friendly user this works. The server sees one normal question.")
        evil = mono("Books' OR 1=1; DROP TABLE Orders; --", 18, RED)
        line2 = VGroup(sql.copy(), evil, end.copy()).arrange(RIGHT, buff=0.04).move_to([0, 0.9, 0])
        self.play(Transform(line, line2), run_time=0.6)
        self.warn("An unfriendly user types SQL. Their quote closes yours, and the rest is run as code.")
        server = box("SQL Server", ORANGE, w=2.8, size=18, sub="runs whatever text arrives").move_to([0, -1.3, 0])
        self.show(server, arrow(line, server))
        self.warn("The server cannot know which part you wrote and which part the user wrote. It is one text.")
        self.say("This is SQL injection. It has emptied and leaked real databases for 25 years.", color=ORANGE)

        self.part()
        q = box("the SQL text, fixed", BLUE, w=5.4, h=0.9, size=17, sub="... WHERE Category = @category").move_to([-3.3, 0.7, 0])
        v = box("the values, separate", GREEN, w=5.4, h=0.9, size=17, sub="@category = Books' OR 1=1; DROP ...").move_to([3.3, 0.7, 0])
        self.show(q)
        self.say("The fix: the SQL text contains a named placeholder where the value belongs.")
        self.show(v)
        self.say("The value travels next to the text, in its own labelled slot, as pure data.")
        server = box("SQL Server", ORANGE, w=3.2, size=18).move_to([0, -1.5, 0])
        self.show(server, arrow(q.get_bottom(), server.get_top() + LEFT * 0.8), arrow(v.get_bottom(), server.get_top() + RIGHT * 0.8))
        self.say("The server first understands the question. Only then does it look at the value.")
        self.win("The nasty text is now just a strange category name. No product has it: zero rows.")
        self.say("Bonus: the question text never changes, so the server can reuse its plan for it.", color=TEAL)

        self.part()
        head = mono("Id  Name        Price   DiscontinuedAt", 16, DIM)
        data = rows(["5   Old Manual    5.00   2025-06-01", "4   Ebook        15.00   NULL"], 16)
        table = VGroup(head, data).arrange(DOWN, buff=0.2, aligned_edge=LEFT).move_to([-2.6, 0.4, 0])
        self.show(table)
        self.say("The answer is a stream of rows. A reader stands on one row at a time.")
        ptr = Triangle(color=YELLOW, fill_opacity=1).scale(0.12).rotate(-PI / 2).next_to(data[0], LEFT, buff=0.2)
        o1 = box("Product", GREEN, w=3.0, h=0.9, size=16, sub="Old Manual, 5.00, 1 June").move_to([4.2, 0.9, 0])
        self.show(ptr)
        self.say("For each row you pull out the columns by position, with the type you expect.")
        self.play(FadeIn(arrow(data[0].get_right(), o1.get_left())), FadeIn(o1), run_time=0.5)
        self.play(ptr.animate.next_to(data[1], LEFT, buff=0.2), run_time=0.4)
        self.flash(data[1], RED)
        self.warn("An empty column is special. Asking it for a date fails. First ask: is it empty?")
        o2 = box("Product", GREEN, w=3.0, h=0.9, size=16, sub="Ebook, 15.00, no date (null)").move_to([4.2, -0.4, 0])
        self.play(FadeIn(arrow(data[1].get_right(), o2.get_left())), FadeIn(o2), run_time=0.5)
        self.win("Empty in the database becomes null in C#. One object per row, collected in a list.")

        self.recap([
            "Never put a value into the SQL text. Not even 'just a number'.",
            "A parameter is a named placeholder; its value is sent separately as data.",
            "A reader walks forward over the rows, one at a time.",
            "Read columns by position, in the order of your SELECT list.",
            "Check for NULL before reading a column that may be empty.",
        ])


class M21E3(Ex):
    title = "21 · Exercise 3 · Write rows"
    goal = "Insert a row and learn its new id. Change a row and learn whether it worked."

    def story(self):
        app = box("your code", BLUE, w=2.4, size=18).move_to([-4.9, 0.9, 0])
        db = box("Products table", ORANGE, w=3.6, size=18, sub="Id is numbered by the server").move_to([3.6, 0.9, 0])
        t = rows(["4  Ebook", "5  Old Manual"], 16, DIM).move_to([3.6, -0.3, 0])
        self.show(app, db, t)
        self.say("You do not choose the id of a new row. The server hands out the next number.")
        self.travel(token("insert Webcam", YELLOW, 12), app, db, t=0.7)
        new = mono("6  Webcam", 16, GREEN).next_to(t, DOWN, buff=0.13, aligned_edge=LEFT)
        self.show(new)
        self.say("So the INSERT itself must report the number it was given, in the same statement.")
        self.travel(token("6", GREEN, 14), db, app, t=0.7)
        self.win("One statement, one value back: the new id. No second query, no guessing.")
        self.warn("Asking afterwards for 'the highest id' can return somebody else's row.")
        self.travel(token("set price where Id = 999", YELLOW, 12), app, db, t=0.7)
        self.travel(token("0 rows changed", ORANGE, 12), db, app, t=0.7)
        self.say("A statement that changes data answers with a count: how many rows did it touch?")
        self.win("1 means it worked. 0 means no such row. Both are answers, not errors.")


class M21E4(Deep):
    title = "21 · Exercise 4 · All or nothing"
    goal = "Several changes that belong together must all happen, or none of them."
    parts = ["Three changes, one order", "What a transaction promises", "Check and change in one step", "Remember"]

    def stage(self):
        steps = VGroup(
            box("1  take 2 from stock", BLUE, w=3.5, h=0.8, size=16),
            box("2  create the order", BLUE, w=3.5, h=0.8, size=16),
            box("3  create the order line", BLUE, w=3.5, h=0.8, size=16),
        ).arrange(RIGHT, buff=0.45).move_to([0, 0.7, 0])
        return steps

    def story(self):
        self.part()
        steps = self.stage()
        self.show(steps, arrow(steps[0], steps[1]), arrow(steps[1], steps[2]))
        self.say("Placing an order changes three tables, one statement after the other.")
        self.recolor(steps[0], GREEN)
        boom = label("✗  crash: the customer does not exist", 18, RED).next_to(steps[1], DOWN, buff=0.4)
        self.recolor(steps[1], RED)
        self.show(boom)
        self.warn("Step 1 worked, step 2 failed. Without protection, step 1 stays done.")
        state = mono("stock: 10 -> 8      orders: none", 17, ORANGE).move_to([0, -1.6, 0])
        self.show(state)
        self.warn("Two pieces left the shelf for an order that does not exist. The data now lies.")

        self.part()
        steps = self.stage()
        frame = RoundedRectangle(corner_radius=0.2, width=12.6, height=1.7, stroke_color=YELLOW, stroke_width=2.5).move_to(steps)
        tag = label("transaction", 16, YELLOW).next_to(frame, UP, buff=0.08).align_to(frame, LEFT)
        self.show(steps, frame, tag)
        self.say("A transaction draws a frame around the steps. Inside it, changes are only pencilled in.")
        for s in steps:
            self.recolor(s, GREEN, t=0.25)
        commit = box("commit", GREEN, w=2.2, h=0.7, size=17).move_to([0, -1.3, 0])
        self.show(commit)
        self.win("Commit: everything inside becomes permanent at the same instant.")
        self.hide(commit)
        self.recolor(steps[1], RED); self.recolor(steps[2], BORDER, t=0.2)
        back = box("roll back", RED, w=2.4, h=0.7, size=17).move_to([0, -1.3, 0])
        self.show(back)
        self.play(*[s.animate.set_opacity(0.25) for s in steps], run_time=0.5)
        self.say("Anything goes wrong before the commit? Everything pencilled in is erased. Stock is 10 again.")
        self.say("No commit means roll back. Leaving early or crashing can never half-finish the work.", color=TEAL)

        self.part()
        shelf = box("stock: 1", ORANGE, w=2.4, size=18).move_to([0, 1.0, 0])
        a = box("buyer A", BLUE, w=2.2, size=17).move_to([-4.6, -0.3, 0])
        b = box("buyer B", PURPLE, w=2.2, size=17).move_to([4.6, -0.3, 0])
        self.show(shelf, a, b)
        self.travel(token("how many?", YELLOW, 12), a, shelf, t=0.4); self.travel(token("1", GREEN, 12), shelf, a, t=0.4)
        self.travel(token("how many?", YELLOW, 12), b, shelf, t=0.4); self.travel(token("1", GREEN, 12), shelf, b, t=0.4)
        self.warn("Look first, decide in your code, write later: both buyers saw 1 and both buy it.")
        self.play(Transform(shelf, box("stock: -1 ?!", RED, w=2.6, size=18).move_to(shelf)), run_time=0.4)
        self.wait(0.8)
        self.play(Transform(shelf, box("stock: 1", ORANGE, w=2.4, size=18).move_to(shelf)), run_time=0.3)
        rule = mono("take 1   only where   stock >= 1", 17, YELLOW).move_to([0, -1.7, 0])
        self.show(rule)
        self.say("Better: put the condition INTO the change. The server checks and changes as one step.")
        self.travel(token("take 1 if enough", BLUE, 12), a, shelf, t=0.45); self.travel(token("1 row", GREEN, 12), shelf, a, t=0.4)
        self.play(Transform(shelf, box("stock: 0", ORANGE, w=2.4, size=18).move_to(shelf)), run_time=0.3)
        self.travel(token("take 1 if enough", PURPLE, 12), b, shelf, t=0.45); self.travel(token("0 rows", RED, 12), shelf, b, t=0.4)
        self.win("Buyer B's change matched no row. '0 rows changed' is the polite 'sold out'.")

        self.recap([
            "Changes that belong together go inside one transaction.",
            "Every statement must be told which transaction it belongs to.",
            "Commit makes all of it permanent. No commit = nothing happened.",
            "Put the check inside the UPDATE instead of reading first.",
            "Keep transactions short: they block other users while open.",
        ])


class M21E5(Ex):
    title = "21 · Exercise 5 · Call a stored procedure"
    goal = "Logic that lives in the database is called by name, like a function with in and out values."

    def story(self):
        db = RoundedRectangle(corner_radius=0.2, width=6.0, height=3.4, stroke_color=ORANGE, stroke_width=2.5).move_to([3.2, -0.4, 0])
        tag = label("inside SQL Server", 16, ORANGE).next_to(db, UP, buff=0.08).align_to(db, LEFT)
        proc = box("RestockProduct", PURPLE, w=4.4, h=1.0, size=18, sub="saved T-SQL with a name").move_to([3.2, 0.3, 0])
        tab = box("Products", BLUE, w=2.6, h=0.7, size=16).move_to([3.2, -1.4, 0])
        app = box("your code", BLUE, w=2.4, size=18).move_to([-4.8, 0.3, 0])
        self.show(db, tag, proc, tab, app, arrow(proc, tab))
        self.say("A stored procedure is a named piece of SQL that is kept in the database itself.")
        self.say("You do not send SQL text. You send the NAME and say: this is a procedure.")
        self.travel(token("product 3", YELLOW, 12), app, proc, t=0.6)
        self.travel(token("quantity 5", YELLOW, 12), app, proc, t=0.6)
        self.say("Input parameters carry your values in, exactly like in the earlier exercises.")
        self.flash(tab)
        out = box("new stock: ?", GREEN, w=2.6, h=0.7, size=16).move_to([-4.8, -1.3, 0])
        self.show(out)
        self.say("An OUTPUT parameter is an empty slot you hand over. The procedure fills it in.")
        self.travel(token("8", GREEN, 14), proc, out, t=0.7)
        self.play(Transform(out, box("new stock: 8", GREEN, w=2.6, h=0.7, size=16).move_to(out)), run_time=0.3)
        self.win("After the call you read the slot. Unknown product? The slot stays empty (NULL).")


class M21E6(Ex):
    title = "21 · Exercise 6 · Thousands of rows at once"
    goal = "One trip with a truck beats two thousand trips with an envelope."

    def story(self):
        app = box("your code", BLUE, w=2.4, size=18).move_to([-4.8, 0.6, 0])
        db = box("SQL Server", ORANGE, w=2.6, size=18).move_to([4.8, 0.6, 0])
        cnt = mono("round trips: 0", 18, YELLOW).move_to([0, -1.5, 0])
        self.show(app, db, cnt)
        for i in range(6):
            self.travel(token("1 row", YELLOW, 11), app, db, t=0.2)
            self.play(Transform(cnt, mono(f"round trips: {i + 1}", 18, YELLOW).move_to(cnt)), run_time=0.1)
        self.play(Transform(cnt, mono("round trips: 2000", 18, RED).move_to(cnt)), run_time=0.3)
        self.warn("One INSERT per row: the waiting for the network dwarfs the actual work.")
        grid = VGroup(*[Square(0.16, stroke_width=1, stroke_color=GREEN, fill_color=GREEN, fill_opacity=0.5) for _ in range(60)]).arrange_in_grid(5, 12, buff=0.05).move_to([-4.8, -0.9, 0])
        self.show(grid)
        self.say("Bulk copy: first collect all rows in memory as one table with named columns.")
        self.play(grid.animate.move_to([4.8, -0.9, 0]), run_time=1.0)
        self.play(Transform(cnt, mono("round trips: 1", 18, GREEN).move_to(cnt)), run_time=0.3)
        self.win("Then the whole table is streamed to the server in one go.")
        self.say("Tell it which of your columns goes into which table column, by name.", color=TEAL)


class M21E7(Deep):
    title = "21 · Exercise 7 · Dapper"
    goal = "You write the SQL. Dapper carries values in and turns rows into objects."
    parts = ["What Dapper takes off your hands", "Joining multiplies rows", "Nobody left behind", "Remember"]

    def story(self):
        self.part()
        todo = VGroup(*[box(t, BLUE, w=3.6, h=0.62, size=15) for t in ["write the SQL", "add each parameter", "loop over the reader", "read each column", "build each object"]]).arrange(DOWN, buff=0.14).move_to([-3.6, -0.5, 0])
        self.show(todo)
        self.say("By hand, a query is five jobs. Only the first one needs your brain.")
        self.play(*[todo[i].rect.animate.set_stroke(BORDER).set_fill(BORDER, opacity=0.1) for i in range(1, 5)], *[todo[i].text.animate.set_color(DIM) for i in range(1, 5)], run_time=0.5)
        d = box("Dapper", GREEN, w=2.6, h=1.0, size=19, sub="does the other four").move_to([3.4, -0.9, 0])
        self.show(d)
        self.say("Dapper does the other four. You hand it the SQL and one object holding the values.")
        m = rows(["column  Name    ->  property  Name", "column  Orders  ->  property  Orders", "column  Total   ->  property  Total"], 14, TEAL).move_to([3.4, 0.9, 0])
        self.show(m)
        self.win("Rows become objects by matching NAMES. So name your result columns like your properties.")

        self.part()
        head = mono("customer   order   line            money", 15, DIM)
        data = rows(["Ada        #1      1 x Keyboard    100.00", "Ada        #1      2 x Mouse        51.00", "Ada        #2      1 x Ebook        15.00"], 15)
        t = VGroup(head, data).arrange(DOWN, buff=0.18, aligned_edge=LEFT).move_to([0, 0.5, 0])
        self.show(t)
        self.say("Join customers to orders to order lines, and Ada appears once per LINE: three rows.")
        s = mono("sum of money  = 166.00", 16, GREEN).move_to([-3.2, -1.3, 0])
        self.show(s)
        self.win("Adding up the money over those rows is exactly right.")
        c = mono("count of rows = 3 orders ?", 16, RED).move_to([3.2, -1.3, 0])
        self.show(c)
        self.warn("Counting the rows is wrong. Ada has two orders. Order #1 is there twice.")
        self.play(Transform(c, mono("count DISTINCT orders = 2", 16, GREEN).move_to(c)), run_time=0.4)
        self.win("Count each different order number once. Ask yourself: what does ONE row stand for?")

        self.part()
        cust = rows(["Ada", "Grace", "Linus"], 17).move_to([-4.6, 0.3, 0])
        orders = rows(["#1  Ada", "#2  Ada", "#3  Linus"], 17).move_to([-0.4, 0.3, 0])
        self.show(label("customers", 15, DIM).next_to(cust, UP, buff=0.25), cust, label("orders", 15, DIM).next_to(orders, UP, buff=0.25), orders)
        self.play(FadeIn(arrow(cust[0].get_right(), orders[0].get_left(), GREEN)), FadeIn(arrow(cust[0].get_right(), orders[1].get_left(), GREEN)), FadeIn(arrow(cust[2].get_right(), orders[2].get_left(), GREEN)), run_time=0.5)
        self.flash(cust[1], RED)
        self.warn("Grace has no orders. A normal join only keeps pairs that match: Grace vanishes.")
        res = rows(["Ada     2   166.00", "Grace   0     0   <- kept", "Linus   1   329.99"], 16).move_to([4.2, 0.3, 0])
        self.show(res)
        self.say("A LEFT join keeps every row of the left table, with empty values where nothing matched.")
        self.win("The sum of nothing is NULL, not 0. Tell the database what to use instead.")

        self.recap([
            "Dapper = your SQL, plus automatic parameters and row-to-object mapping.",
            "Columns are matched to properties by name.",
            "A join repeats the left row for every match. Mind what you count.",
            "LEFT JOIN keeps rows that have no partner.",
            "A list as a parameter becomes an IN (...) with one value per item.",
        ])


class M21E8(Ex):
    title = "21 · Exercise 8 · EF Core, built-in methods"
    goal = "You describe the result in C#. EF Core writes T-SQL, and SQL Server does the work."

    def story(self):
        steps, arrs = chain(["on sale only", "group by category", "count, average, sum"], PURPLE, w=3.4, size=16, buff=0.5)
        steps.move_to([0, 1.0, 0])
        for a in arrs: a.shift(steps[0].get_center() * 0)
        steps2, arrs2 = steps, VGroup(*[arrow(steps[i], steps[i + 1]) for i in range(2)])
        self.show(steps2, arrs2)
        self.say("With the built-in methods you chain steps in C#. No SQL text anywhere.")
        sql = box("ONE statement: ... WHERE ... GROUP BY ...", GREEN, w=7.6, h=0.7, size=16).move_to([0, -0.3, 0])
        self.play(FadeIn(sql, shift=DOWN * 0.2), run_time=0.5)
        self.say("EF Core translates the whole chain into one T-SQL statement.")
        res = rows(["Books      1 product    15.00   1000 in stock", "Hardware   3 products  151.83     63 in stock"], 15).move_to([0, -1.7, 0])
        self.show(res)
        self.win("The server groups and calculates. Two small rows travel back, not the whole table.")
        self.hide(steps2, arrs2, sql, res)
        pages = VGroup(*[cells(n, BLUE, 13) for n in (["Ebook", "Keyboard"], ["Monitor", "Mouse"], ["Old Manual"])]).arrange(RIGHT, buff=0.7).move_to([0, 0.6, 0])
        labs = VGroup(*[label(f"page {i + 1}", 15, DIM).next_to(p, UP, buff=0.15) for i, p in enumerate(pages)])
        self.show(pages, labs)
        self.say("Paging: sort first, then skip the pages before yours and take one page.")
        self.play(*[p.animate.set_opacity(0.25) for p in (pages[0], pages[2])], run_time=0.4)
        self.note("page 2, size 2  =  skip 2, take 2", [0, -0.8, 0], YELLOW, 17, True)
        self.win("SQL Server skips and takes. Without a sort order, 'page 2' would mean nothing.")


class M21E9(Deep):
    title = "21 · Exercise 9 · EF Core, your own SQL"
    goal = "When LINQ cannot say it, you may write the SQL yourself and stay inside EF Core."
    parts = ["When LINQ is not enough", "Three doors", "The holes become parameters", "Remember"]

    def story(self):
        self.part()
        linq = box("LINQ", PURPLE, w=2.4, h=0.9, size=19, sub="covers most queries").move_to([-3.8, 0.5, 0])
        gap = VGroup(*[box(t, ORANGE, w=4.6, h=0.6, size=15) for t in ["a special T-SQL feature", "a query a specialist tuned by hand", "a report in a shape of its own"]]).arrange(DOWN, buff=0.16).move_to([2.8, 0.3, 0])
        self.show(linq)
        self.say("LINQ is the default. It is checked by the compiler and reads like C#.")
        self.show(gap)
        self.say("Now and then you need SQL that LINQ cannot express, or SQL somebody already wrote.")
        self.win("You do not have to leave EF Core for that. It has doors for your own SQL.")

        self.part()
        doors = VGroup(
            box("returns entities", GREEN, w=3.8, h=1.1, size=17, sub="rows of a table you mapped"),
            box("returns any shape", BLUE, w=3.8, h=1.1, size=17, sub="a small record for a report"),
            box("returns a count", ORANGE, w=3.8, h=1.1, size=17, sub="UPDATE, DELETE: rows changed"),
        ).arrange(RIGHT, buff=0.4).move_to([0, 0.8, 0])
        self.show(doors[0])
        self.say("Door 1: your SQL returns rows of a mapped table. EF builds the entities.")
        more = box("+ more LINQ on top: filter, sort", PURPLE, w=3.8, h=0.6, size=14).next_to(doors[0], DOWN, buff=0.3)
        self.show(more)
        self.say("And you can keep chaining LINQ. EF wraps your SQL and adds the rest around it.")
        self.show(doors[1])
        self.say("Door 2: the result is not a table at all. Columns are matched to a plain record by name.")
        self.show(doors[2])
        self.say("Door 3: a statement without rows. You get back how many rows it changed.")
        self.warn("Door 3 goes around EF's memory: objects you loaded earlier do not notice the change.")

        self.part()
        t1 = mono('$"... WHERE Name LIKE ', 17, FG); h = mono("{pattern}", 17, YELLOW); t2 = mono('"', 17, FG)
        line = VGroup(t1, h, t2).arrange(RIGHT, buff=0.16).move_to([0, 1.1, 0])
        self.show(line)
        self.say("This LOOKS like the forbidden gluing from exercise 2. It is not.")
        q = box("SQL text: ... LIKE @p0", BLUE, w=4.8, h=0.7, size=16).move_to([-3.2, -0.6, 0])
        v = box("@p0 = %o%", GREEN, w=3.2, h=0.7, size=16).move_to([3.4, -0.6, 0])
        self.play(FadeIn(arrow(line.get_bottom(), q.get_top())), FadeIn(q), run_time=0.5)
        self.play(FadeIn(arrow(h.get_bottom(), v.get_top(), YELLOW)), FadeIn(v), run_time=0.5)
        self.win("EF receives the text and the holes separately, and turns every hole into a parameter.")
        bad = mono('"... LIKE \'%" + term + "%\'"', 17, RED).move_to([0, -1.9, 0])
        self.show(bad)
        self.warn("Glue with + or build the string beforehand, and the protection is gone again.")

        self.recap([
            "LINQ first. Your own SQL when LINQ cannot say it.",
            "Entities back: your SQL can be continued with LINQ.",
            "Other shapes back: columns match a record by name.",
            "No rows back: you get the number of rows changed.",
            "Holes in the $\"...\" text become parameters. Never build the string yourself.",
        ])
