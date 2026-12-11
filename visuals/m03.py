from lib import *


def order_card(title, lines, x, y, color=BLUE):
    cs = VGroup(*[cell(l, color, 18, w=1.15) for l in lines]).arrange(RIGHT, buff=0.08)
    t = label(title, 16, DIM).next_to(cs, UP, buff=0.1)
    g = VGroup(cs, t).move_to([x, y, 0])
    g.cs = cs
    return g


class M03E1(Ex):
    title = "03 · Exercise 1 · TotalRevenue"
    goal = "Flatten orders into one stream of lines, then add them up."

    def story(self):
        o1 = order_card("order 1", ["2 × 10", "1 × 5"], -4.2, 0.9)
        o2 = order_card("order 2", ["3 × 4"], -0.6, 0.9, GREEN)
        o3 = order_card("order 3", ["1 × 20", "2 × 1"], 3.2, 0.9, PURPLE)
        self.show(o1, o2, o3)
        self.say("Each order holds a small list of lines: quantity × unit price.")
        flat_vals = [("20", BLUE), ("5", BLUE), ("12", GREEN), ("20", PURPLE), ("2", PURPLE)]
        flat = VGroup(*[cell(v, c, 20, w=0.9) for v, c in flat_vals]).arrange(RIGHT, buff=0.15).move_to([0, -0.5, 0])
        srcs = [o1.cs[0], o1.cs[1], o2.cs[0], o3.cs[0], o3.cs[1]]
        m = mono(".SelectMany(o => o.Lines)", 18, YELLOW).move_to([0, 0.15, 0])
        self.show(m, t=0.3)
        self.play(*[TransformFromCopy(s, f) for s, f in zip(srcs, flat)], run_time=0.9)
        self.say("SelectMany removes one level of nesting: a list of lists becomes one list.")
        s = mono(".Sum(l => l.Quantity * l.UnitPrice)", 18, YELLOW).move_to([0, -1.25, 0])
        total = cell("59", ORANGE, 26, w=1.3).move_to([0, -2.1, 0])
        self.show(s, t=0.3)
        self.play(FadeIn(total, shift=DOWN * 0.3), run_time=0.5)
        self.win("Two steps: flatten, then sum.")


class M03E2(Ex):
    title = "03 · Exercise 2 · TopCustomers"
    goal = "A query is a pipeline. Each step hands a smaller, tidier table to the next."

    def story(self):
        steps = ["Join", "GroupBy", "Sum", "OrderBy ↓", "Take(2)"]
        boxes, arrs = chain(steps, BLUE, w=1.9, buff=0.65, size=18)
        boxes.move_to([0, 1.25, 0]); arrs.move_to([0, 1.25, 0])
        self.show(boxes, arrs)

        def table(rows, y=-0.75, color=TEAL):
            g = VGroup(*[VGroup(cell(a, color, 18, w=1.6), cell(b, GREEN, 18, w=1.1)).arrange(RIGHT, buff=0.06) for a, b in rows]).arrange(DOWN, buff=0.1)
            return g.move_to([0, y, 0])

        stages = [
            (0, [("Ada", "50"), ("Bob", "20"), ("Ada", "30"), ("Cy", "90")], "Join: attach the customer's name to each order."),
            (1, [("Ada", "50, 30"), ("Bob", "20"), ("Cy", "90")], "GroupBy: one bucket per customer."),
            (2, [("Ada", "80"), ("Bob", "20"), ("Cy", "90")], "Sum: one number per bucket."),
            (3, [("Cy", "90"), ("Ada", "80"), ("Bob", "20")], "OrderByDescending, then ThenBy(name) to break ties."),
            (4, [("Cy", "90"), ("Ada", "80")], "Take(count): keep only the top rows."),
        ]
        cur = None
        for i, rows, text in stages:
            t = table(rows)
            anims = [boxes[i].rect.animate.set_stroke(YELLOW).set_fill(YELLOW, 0.25)]
            if i: anims.append(boxes[i - 1].rect.animate.set_stroke(BLUE).set_fill(BLUE, 0.14))
            if cur is None: self.play(FadeIn(t), *anims, run_time=0.5)
            else: self.play(ReplacementTransform(cur, t), *anims, run_time=0.6)
            cur = t
            self.say(text, wait=1.2)
        self.win("Finish with .ToList() to actually run the query and keep the result.")


class M03E3(Ex):
    title = "03 · Exercise 3 · UnitsPerSku"
    goal = "Group lines by product code and total each group into a dictionary."

    def story(self):
        lines = [("A", 2), ("B", 1), ("A", 3), ("C", 4), ("B", 5)]
        color = {"A": BLUE, "B": PURPLE, "C": ORANGE}
        row = VGroup(*[cell(f"{s}:{q}", color[s], 20, w=1.0) for s, q in lines]).arrange(RIGHT, buff=0.2).move_to([0, 1.2, 0])
        self.show(row)
        self.say("After SelectMany you have every line: a SKU (product code) and a quantity.")
        xs = {"A": -3.5, "B": 0, "C": 3.5}
        heads = VGroup(*[box(f"SKU {k}", color[k], w=2.6, size=18).move_to([x, 0.1, 0]) for k, x in xs.items()])
        self.show(heads, t=0.4)
        count = {"A": 0, "B": 0, "C": 0}
        anims = []
        for i, (s, q) in enumerate(lines):
            anims.append(row[i].animate.move_to([xs[s] - 0.55 + 1.1 * count[s], -0.75, 0]))
            count[s] += 1
        self.play(*anims, run_time=0.9)
        self.say("GroupBy(l => l.Sku) puts lines with the same key in the same bucket.")
        sums = VGroup(*[cell(v, GREEN, 24, w=1.0).move_to([x, -1.75, 0]) for (k, x), v in zip(xs.items(), [5, 6, 4])])
        self.show(sums)
        self.win("ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity))")


class M03E4(Ex):
    title = "03 · Exercise 4 · CustomersWithoutOrders"
    goal = "A left join keeps every customer, even when nothing matches on the right."

    def story(self):
        cust = ["Ada", "Bob", "Cy", "Dee"]
        left = VGroup(*[cell(c, BLUE, 20, w=1.4) for c in cust]).arrange(DOWN, buff=0.18).move_to([-4, -0.3, 0])
        lt = label("customers", 18, DIM).next_to(left, UP, buff=0.2)
        orders = {"Ada": "order 1", "Cy": "order 2"}
        right = VGroup(*[(cell(orders[c], GREEN, 18, w=1.7) if c in orders else cell("null", RED, 18, w=1.7)).move_to([0.2, left[i].get_y(), 0]) for i, c in enumerate(cust)])
        rt = label("matching order", 18, DIM).move_to([0.2, lt.get_y(), 0])
        self.show(left, lt)
        self.say("Start from the customers. For each one, look for an order.")
        arrs = VGroup(*[arrow(left[i], right[i], color=GREEN if c in orders else RED) for i, c in enumerate(cust)])
        self.show(rt, t=0.2)
        self.play(*[GrowArrow(a) for a in arrs], *[FadeIn(r) for r in right], run_time=0.8)
        self.say("No match? The row is kept anyway, with null on the right.")
        keep = VGroup(*[cell(c, YELLOW, 20, w=1.4) for c in ["Bob", "Dee"]]).arrange(DOWN, buff=0.18).move_to([4.2, -0.3, 0])
        kt = label("Where(order is null)", 18, YELLOW).next_to(keep, UP, buff=0.2)
        self.play(TransformFromCopy(left[1], keep[0]), TransformFromCopy(left[3], keep[1]), FadeIn(kt), run_time=0.7)
        self.win("Keep the rows with null, select the name, sort A to Z.")


class M03E5(Ex):
    title = "03 · Exercise 5 · FirstOrderPerCustomer"
    goal = "Per group, pick the whole item with the smallest date."

    def story(self):
        data = {"customer 1": ["Mar 9", "Jan 5", "Feb 1"], "customer 2": ["Apr 2", "Apr 1"]}
        groups, y = [], 0.9
        for k, dates in data.items():
            head = box(k, BLUE, w=2.6, size=18).move_to([-4.2, y, 0])
            cs = VGroup(*[cell(d, PURPLE, 18, w=1.4) for d in dates]).arrange(RIGHT, buff=0.15).next_to(head, RIGHT, buff=0.5)
            groups.append((head, cs)); y -= 1.3
        self.show(*[g for pair in groups for g in pair])
        self.say("GroupBy(o => o.CustomerId): each customer's orders sit together.")
        winners = [1, 1]
        for (head, cs), w in zip(groups, winners):
            self.play(*[c.animate.set_opacity(0.25) for i, c in enumerate(cs) if i != w], cs[w].rect.animate.set_stroke(GREEN).set_fill(GREEN, 0.3), run_time=0.5)
        self.say("MinBy(o => o.Date) returns the ORDER with the earliest date, not just the date.")
        code = mono("ToDictionary(g => g.Key, g => g.MinBy(o => o.Date)!)", 18, YELLOW).move_to([0, -2.0, 0])
        self.show(code)
        self.win("Min gives the smallest value. MinBy gives the item that has it.")


class M03E6(Ex):
    title = "03 · Exercise 6 · RevenueByCountryAndMonth"
    goal = "Group by two things at once by using a pair as the key."

    def story(self):
        rows = [("NO", "2026-01", 50), ("NO", "2026-01", 30), ("SE", "2026-01", 20), ("NO", "2026-02", 10)]
        tbl = VGroup(*[VGroup(cell(c, BLUE, 18, w=0.9), cell(m, PURPLE, 18, w=1.5), cell(v, GREEN, 18, w=0.9)).arrange(RIGHT, buff=0.06) for c, m, v in rows]).arrange(DOWN, buff=0.12).move_to([-3.8, -0.4, 0])
        self.show(tbl)
        self.say("Each order has a country (through its customer) and a month.")
        key = mono("GroupBy(o => (Country, Month))", 18, YELLOW).move_to([2.6, 1.3, 0])
        self.show(key)
        out_rows = [("NO", "2026-01", 80), ("NO", "2026-02", 10), ("SE", "2026-01", 20)]
        out = VGroup(*[VGroup(cell(c, BLUE, 18, w=0.9), cell(m, PURPLE, 18, w=1.5), cell(v, ORANGE, 18, w=0.9)).arrange(RIGHT, buff=0.06) for c, m, v in out_rows]).arrange(DOWN, buff=0.12).move_to([2.6, -0.3, 0])
        self.play(TransformFromCopy(VGroup(tbl[0], tbl[1]), out[0]), TransformFromCopy(tbl[3], out[1]), TransformFromCopy(tbl[2], out[2]), run_time=1.0)
        self.say("Two tuples are equal when all their parts are equal, so they work as a key.")
        self.win("Sum each group, then OrderBy(Country).ThenBy(Month).")


class M03E7(Ex):
    title = "03 · Exercise 7 · Window<T>"
    goal = "Your own lazy operator: produce each window only when someone asks for it."

    def story(self):
        src = cells([1, 2, 3, 4, 5, "…"], BLUE, 22, w=0.8).move_to([0, 1.2, 0])
        st = label("source (could be endless)", 16, DIM).next_to(src, UP, buff=0.12)
        self.show(src, st)
        frame = SurroundingRectangle(VGroup(src[0], src[2]), color=YELLOW, buff=0.08, corner_radius=0.1)
        self.play(Create(frame), run_time=0.4)
        self.say("Keep a small buffer of the last `size` items. Here size = 3.")
        outs = []
        for k in range(3):
            if k: self.play(frame.animate.move_to(VGroup(src[k], src[k + 2])), run_time=0.4)
            w = mono(f"[{k + 1}, {k + 2}, {k + 3}]", 20, GREEN).move_to([-3.4 + 3.4 * k, -0.2, 0])
            y = mono("yield return", 15, DIM).next_to(w, UP, buff=0.1)
            self.play(FadeIn(w, shift=DOWN * 0.3), FadeIn(y), run_time=0.4)
            outs.append(w)
            self.wait(0.3)
        self.say("yield return hands one window to the caller, then PAUSES until the next is requested.")
        self.say("So it never needs the whole source in memory, and works on infinite sequences.", color=ORANGE)
        self.win("Copy the buffer (ToArray) for each window, then drop the oldest item.")
