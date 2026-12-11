from lib import *


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


class M25E1(Deep):
    title = "25 · Exercise 1 · One write, not two"
    goal = "Save an order AND tell another system about it. Why is that harder than two lines of code?"
    parts = ["Two writes", "The other way round", "The outbox", "Remember"]

    def actors(self):
        svc = box("your service", BLUE, w=2.8, h=0.9, size=17).move_to([-4.8, 1.2, 0])
        db = box("your database", TEAL, w=2.8, h=0.9, size=17).move_to([0, 1.2, 0])
        br = box("broker", PURPLE, w=2.4, h=0.9, size=17, sub="to the MES").move_to([4.6, 1.2, 0])
        return svc, db, br

    def story(self):
        self.part()
        svc, db, br = self.actors()
        self.show(svc, db, br)
        s1 = label("1. save the order", 16, GREEN).move_to([-2.4, 0.0, 0])
        self.show(s1)
        self.recolor(db, GREEN)
        self.say("Step one: save the order in your database. Done.")
        s2 = label("2. send 'order placed'", 16, RED).move_to([2.6, 0.0, 0])
        self.show(s2)
        self.recolor(br, RED)
        self.warn("Step two: tell the broker. But right now the broker is down, or your process crashes.")
        r = label("The order exists. The MES is never told. Nobody builds it.", 17, RED).move_to([0, -1.5, 0])
        self.show(r)
        self.warn("Two systems, two writes, and always a moment in between where things can stop.")

        self.part()
        svc, db, br = self.actors()
        self.show(svc, db, br)
        s1 = label("1. send 'order placed'", 16, GREEN).move_to([2.6, 0.0, 0])
        self.show(s1)
        self.recolor(br, GREEN)
        self.say("Swap them? Send first ...")
        s2 = label("2. save the order", 16, RED).move_to([-2.4, 0.0, 0])
        self.show(s2)
        self.recolor(db, RED)
        self.warn("... and now the save fails. The MES builds an order that does not exist.")
        r = label("No ordering of two separate writes is safe.", 17, ORANGE).move_to([0, -1.5, 0])
        self.show(r)
        self.say("This is the dual-write problem. The cure is not a cleverer order. It is ONE write.")

        self.part()
        svc, db, br = self.actors()
        self.show(svc, db, br)
        t1 = box("orders", GREEN, w=2.2, h=0.6, size=15).move_to([-1.2, -0.3, 0])
        t2 = box("outbox", YELLOW, w=2.2, h=0.6, size=15, ).move_to([1.2, -0.3, 0])
        frame = SurroundingRectangle(VGroup(t1, t2), color=TEAL, buff=0.25)
        fl = label("ONE transaction: both rows, or neither", 15, TEAL).next_to(frame, DOWN, buff=0.15)
        self.show(t1, t2)
        self.say("Write the message into a table in YOUR database, next to the order. The 'outbox'.")
        self.show(frame, fl)
        self.win("One database, one transaction. It is impossible to have the order without its message.")
        self.recolor(br, DIM)
        self.say("The broker is not involved at all here. It may be down. The order is still safe.")
        later = label("a background job carries the outbox rows to the broker later (exercise 2)", 15, ORANGE).move_to([0, -2.3, 0])
        self.show(later)
        self.say("Getting the message out becomes a separate job that can retry as long as it takes.")

        self.recap([
            "Two writes to two systems cannot be made safe by ordering them.",
            "Store the message in your own database, in the same transaction as the data.",
            "The service that places the order never talks to the broker.",
            "Give the message an id that is derived from the business data.",
        ])


class M25E2(Deep):
    title = "25 · Exercise 2 · Carry the messages out"
    goal = "A background job moves outbox rows to the broker. It can be interrupted at any line."
    parts = ["The loop", "The broker is down", "Which step first?", "Remember"]

    def table(self, marks):
        rws = VGroup(*[box("m%d   %s" % (i + 1, m), GREEN if m == "sent" else YELLOW, w=2.8, h=0.5, size=14) for i, m in enumerate(marks)]).arrange(DOWN, buff=0.1)
        return rws.move_to([-4.4, 0.2, 0])

    def story(self):
        self.part()
        t = self.table(["waiting", "waiting", "waiting"])
        br = box("broker", PURPLE, w=2.4, h=1.6, size=17).move_to([4.4, 0.2, 0])
        job = box("relay", ORANGE, w=2.0, h=0.9, size=17, sub="every few seconds").move_to([0, 0.2, 0])
        self.show(t, job, br)
        self.say("The relay wakes up every few seconds and reads the waiting rows, oldest first.")
        for i in range(3):
            tok = token("m%d" % (i + 1), YELLOW, 12).move_to(t[i])
            self.play(tok.animate.move_to(br.get_center() + DOWN * 0.45 + RIGHT * (i - 1) * 0.65), run_time=0.45)
            done = box("m%d   sent" % (i + 1), GREEN, w=2.8, h=0.5, size=14).move_to(t[i])
            self.play(Transform(t[i], done), run_time=0.2)
            if i == 0:
                self.say("For each row: publish the message, then mark the row as sent.")
        self.win("Sent rows are skipped next time. The outbox empties itself, in order.")

        self.part()
        t = self.table(["sent", "sent", "waiting", "waiting"])
        br = box("broker", RED, w=2.4, h=1.6, size=17, sub="DOWN").move_to([4.4, 0.2, 0])
        job = box("relay", ORANGE, w=2.0, h=0.9, size=17).move_to([0, 0.2, 0])
        self.show(t, job, br)
        self.flash(t[2], RED)
        self.warn("The broker goes down at message 3. The relay stops right there.")
        self.say("It does NOT skip ahead to message 4. A later message must not overtake an earlier one.")
        up = box("broker", PURPLE, w=2.4, h=1.6, size=17, sub="back up").move_to(br)
        self.play(Transform(br, up), run_time=0.3)
        self.win("Next run: the broker is back, and it continues with 3, then 4. Nothing lost, order kept.")

        self.part()
        a = box("mark as sent  ->  publish", RED, w=5.2, h=0.8, size=16).move_to([-3.2, 1.2, 0])
        b = box("publish  ->  mark as sent", GREEN, w=5.2, h=0.8, size=16).move_to([3.2, 1.2, 0])
        self.show(a, b)
        self.say("The job can crash between its two steps. So the order of the steps matters.")
        ra = rows(["crash in between:", "row says 'sent'", "message never left", "LOST, silently"], 15, RED).next_to(a, DOWN, buff=0.35)
        self.show(ra)
        self.warn("Mark first: after a crash the row claims 'sent' and the message is gone for ever.")
        rb = rows(["crash in between:", "message is out", "row still says 'waiting'", "sent AGAIN next run"], 15, GREEN).next_to(b, DOWN, buff=0.35)
        self.show(rb)
        self.win("Publish first: after a crash the message goes out twice. A duplicate, never a loss.")
        self.say("That is 'at least once'. The receiver handles the duplicate, by the message id.", color=TEAL)

        self.recap([
            "Read waiting rows oldest first, in small batches.",
            "Publish, THEN mark as sent. One small transaction per row.",
            "Broker down: stop, keep the rest, try again next run.",
            "A crash can cause a duplicate. It can never cause a loss.",
        ])


class M25E3(Ex):
    title = "25 · Exercise 3 · Process each message once"
    goal = "The same message will arrive twice some day. Its effect must happen once."

    def story(self):
        msg = token("m1: 5 valves used", YELLOW, 13).move_to([-5.2, 1.4, 0])
        inbox = box("inbox", TEAL, w=2.6, h=1.0, size=17, sub="ids already processed").move_to([-1.6, -0.2, 0])
        stock = box("stock", GREEN, w=2.6, h=1.0, size=17, sub="valves: 100").move_to([1.8, -0.2, 0])
        frame = SurroundingRectangle(VGroup(inbox, stock), color=TEAL, buff=0.3)
        fl = label("ONE transaction", 15, TEAL).next_to(frame, UP, buff=0.12)
        self.show(msg, inbox, stock)
        self.say("A message arrives: 5 valves were used. The consumer must book them out of stock.")
        self.show(frame, fl)
        self.say("It writes the message's id into an 'inbox' table AND books the stock, in one transaction.")
        s2 = box("stock", GREEN, w=2.6, h=1.0, size=17, sub="valves: 95").move_to(stock)
        i2 = box("inbox", TEAL, w=2.6, h=1.0, size=17, sub="m1").move_to(inbox)
        self.play(Transform(stock, s2), Transform(inbox, i2), run_time=0.4)
        self.win("Both are stored together. 95 valves, and a record that m1 has been done.")
        msg2 = token("m1: 5 valves used", YELLOW, 13).move_to([-5.2, 0.9, 0])
        self.show(msg2)
        self.flash(inbox, ORANGE)
        self.say("The same message again. Its id is already in the inbox: skip it. Still 95.")
        self.warn("If the booking fails, the id must vanish too. Otherwise the retry would be skipped.")


class M25E4(Deep):
    title = "25 · Exercise 4 · Complete, retry or set aside"
    goal = "You received a message. Now you owe the queue an answer: what became of it?"
    parts = ["Receive, then settle", "It failed", "The poison message", "Remember"]

    def story(self):
        self.part()
        q = box("queue", PURPLE, w=2.4, h=1.4, size=17).move_to([-4.6, 0.6, 0])
        c = box("consumer", BLUE, w=2.6, h=1.4, size=17).move_to([0.2, 0.6, 0])
        self.show(q, c)
        m = token("m1", YELLOW, 13).move_to(q)
        self.show(m)
        self.play(m.animate.move_to(c.get_center() + DOWN * 0.3), run_time=0.5)
        self.say("Receiving does not remove a message. It is only reserved for you while you work.")
        done = box("complete", GREEN, w=2.6, h=0.7, size=16, sub="done: remove it").move_to([4.6, 0.6, 0])
        self.show(done, arrow(c, done, GREEN))
        self.win("The work succeeded: tell the queue 'complete'. Only now is the message gone.")
        self.warn("Complete first and work second? A crash in between loses the message.")

        self.part()
        q = box("queue", PURPLE, w=2.4, h=1.4, size=17).move_to([-4.6, 0.6, 0])
        c = box("consumer", RED, w=2.6, h=1.4, size=17, sub="printer did not answer").move_to([0.2, 0.6, 0])
        self.show(q, c)
        m = token("m1  try 1", YELLOW, 12).next_to(c, DOWN, buff=0.2)
        self.show(m)
        self.say("The work failed, but it might work in a minute. Give the message back: 'abandon'.")
        m2 = token("m1  try 2", YELLOW, 12).next_to(q, DOWN, buff=0.2)
        self.play(Transform(m, m2), run_time=0.5)
        self.say("The queue delivers it again, and counts: this is delivery number 2.")
        self.win("Many failures heal this way without anyone noticing.")

        self.part()
        q = box("queue", PURPLE, w=2.4, h=1.4, size=17).move_to([-4.6, 0.9, 0])
        c = box("consumer", RED, w=2.6, h=1.4, size=17).move_to([0.2, 0.9, 0])
        dl = box("dead-letter queue", ORANGE, w=3.4, h=1.0, size=16, sub="with the reason").move_to([4.4, -1.2, 0])
        self.show(q, c)
        loop = label("try 1 ... try 2 ... try 3 ... try 4 ...", 16, RED).move_to([-2.2, -0.5, 0])
        self.show(loop)
        self.warn("Some messages fail EVERY time. Retried forever, one of them blocks or burns the system.")
        self.show(dl, arrow(c, dl, ORANGE))
        self.say("So there is a limit. After the last allowed delivery the message is set aside.")
        self.say("And a message that is plainly invalid is set aside at once. Retrying cannot fix it.")
        self.win("The queue keeps flowing. A person looks at the dead letters, fixes the cause, replays them.")
        self.warn("Always store WHY. And always raise an alarm: unseen dead letters are lost data.")

        self.recap([
            "Receive reserves a message. You must settle it exactly once.",
            "Worked: complete. Might work later: abandon. Never will: dead-letter.",
            "Do the work first, complete afterwards.",
            "Limit the deliveries, and write the reason on every dead letter.",
        ])


class M25E5(Deep):
    title = "25 · Exercise 5 · Undo without a rollback"
    goal = "Three systems, three steps, no common transaction. What if the third step fails?"
    parts = ["No rollback out here", "Every step brings its undo", "When undo fails", "Remember"]

    def steps(self, colors):
        names = ["reserve material", "book the machine", "confirm to ERP"]
        subs = ["warehouse system", "scheduling system", "ERP"]
        return VGroup(*[box(n, c, w=3.6, h=0.9, size=16, sub=s) for n, c, s in zip(names, colors, subs)]).arrange(RIGHT, buff=0.5).move_to([0, 1.1, 0])

    def story(self):
        self.part()
        s = self.steps([GREEN, GREEN, RED])
        self.show(s[0])
        self.say("Starting a production order: first reserve the material. Done, in the warehouse system.")
        self.show(s[1])
        self.say("Then book a slot on the machine. Done, in the scheduling system.")
        self.show(s[2])
        self.warn("Then confirm to the ERP. That fails.")
        r = label("The material is reserved and the machine is booked for an order that will not run.", 16, RED).move_to([0, -0.8, 0])
        self.show(r)
        self.warn("Inside one database, a rollback would undo it all. Across three systems, nobody will.")

        self.part()
        s = self.steps([GREEN, GREEN, RED])
        self.show(s)
        u = VGroup(box("release material", ORANGE, w=3.6, h=0.7, size=15), box("cancel the booking", ORANGE, w=3.6, h=0.7, size=15)).arrange(RIGHT, buff=0.5)
        u.move_to([s[0].get_center()[0] / 2 + s[1].get_center()[0] / 2, -0.6, 0])
        self.say("So each step comes with a second action that undoes it: a 'compensation'.")
        self.show(u[1], arrow(s[1], u[1], ORANGE))
        self.say("When a step fails, undo the completed ones. The NEWEST first ...")
        self.show(u[0], arrow(s[0], u[0], ORANGE))
        self.say("... then the one before it. Last in, first out. The failed step needs no undo.")
        self.win("Afterwards the world looks as if the operation had never started. This is a saga.")
        self.say("It is not a rollback: for a moment the reservation was real, and someone may have seen it.", color=ORANGE)

        self.part()
        s = self.steps([GREEN, GREEN, RED])
        self.show(s)
        u = VGroup(box("release material", GREEN, w=3.6, h=0.7, size=15), box("cancel the booking", RED, w=3.6, h=0.7, size=15, )).arrange(RIGHT, buff=0.5)
        u.move_to([s[0].get_center()[0] / 2 + s[1].get_center()[0] / 2, -0.6, 0])
        self.show(u[1])
        self.warn("An undo is a call to another system too. It can fail as well.")
        self.show(u[0])
        self.say("Do NOT stop there. Undo everything else that can be undone.")
        rep = label("report: failed at 'confirm to ERP'   undone: material   COULD NOT UNDO: machine booking", 14, YELLOW).move_to([0, -2.0, 0])
        self.show(rep)
        self.win("Then report exactly what could not be undone. That part needs a person.")

        self.recap([
            "Across systems there is no rollback. Each step needs its own undo.",
            "On failure, compensate the completed steps in reverse order.",
            "The step that failed is not compensated.",
            "A failed compensation is recorded, and the others still run.",
            "Put steps that cannot be undone (printing, shipping) last.",
        ])


class M25E6(Deep):
    title = "25 · Exercise 6 · The safety net"
    goal = "Two systems hold the same orders. Every night, a job checks whether they still agree."
    parts = ["Owner and copy", "Four kinds of difference", "Still on the way", "Remember"]

    def story(self):
        self.part()
        erp = box("ERP", BLUE, w=3.0, h=1.4, size=18, sub="OWNS production orders").move_to([-3.6, 0.8, 0])
        mes = box("MES", PURPLE, w=3.0, h=1.4, size=18, sub="has a COPY").move_to([3.6, 0.8, 0])
        self.show(erp, mes, arrow(erp, mes, YELLOW, "messages", 15))
        self.say("The ERP owns the orders. The MES holds copies, kept up to date by messages.")
        self.warn("Messages get lost by bugs, restored backups, manual clean-ups. Copies drift.")
        ver = label("every change by the owner raises a version number:  v1, v2, v3 ...", 16, TEAL).move_to([0, -1.2, 0])
        self.show(ver)
        self.say("A version number per order makes 'who is behind?' a simple comparison.")

        self.part()
        head = rows(["order     ERP    MES     what to do"], 16, DIM).move_to([0, 1.7, 0])
        body = rows(["PO-1      v3     v3      nothing: in sync",
                     "PO-2      v1     --      create it in the MES",
                     "PO-3      v4     v2      update the MES",
                     "PO-4      v2     v5      a person must look",
                     "PO-9      --     v1      a person must look"], 16, FG).next_to(head, DOWN, buff=0.25, aligned_edge=LEFT)
        self.show(head, body[0])
        self.say("Compare order by order. Same version on both sides: fine.")
        self.show(body[1]); self.play(body[1].animate.set_color(GREEN), run_time=0.2)
        self.say("The owner has it, the copy does not: a message was lost. Send it again.")
        self.show(body[2]); self.play(body[2].animate.set_color(GREEN), run_time=0.2)
        self.say("The copy is behind: send the current version.")
        self.show(body[3], body[4]); self.play(body[3].animate.set_color(ORANGE), body[4].animate.set_color(ORANGE), run_time=0.2)
        self.warn("The copy is AHEAD of its owner, or knows an order the owner does not? Do not guess.")
        self.say("Never delete or overwrite on a guess. Put it in front of a person.", color=ORANGE)

        self.part()
        line = rows(["PO-7      v2     v1      changed in the ERP 3 minutes ago"], 16, FG).move_to([0, 1.0, 0])
        self.show(line)
        self.say("This one looks behind. But the change is three minutes old.")
        fly = token("PO-7 v2", YELLOW, 12).move_to([-2.0, -0.4, 0])
        self.show(fly)
        self.play(fly.animate.move_to([2.0, -0.4, 0]), run_time=1.0)
        self.say("Its message is probably still travelling. That is not an error. That is 'eventually'.")
        self.warn("'Fixing' it now would send the change a second time.")
        g = label("skip everything the owner changed within the last few minutes", 16, GREEN).move_to([0, -1.6, 0])
        self.show(g)
        self.win("A grace period separates 'not yet' from 'never arrived'. The next run catches the rest.")

        self.recap([
            "One system owns the data. The others hold copies.",
            "Compare by key and version: missing, behind, ahead, unknown.",
            "Repair what is clearly behind. Escalate what makes no sense.",
            "Leave recent changes alone: they are still on their way.",
            "A boring reconciliation report is the proof that the real-time path works.",
        ])
