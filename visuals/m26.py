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


class M26E1(Deep):
    title = "26 · Exercise 1 · The table of allowed moves"
    goal = "An order has a life. What may happen next depends on where it is now."
    parts = ["Flags", "States and arrows", "One function", "Remember"]

    def story(self):
        self.part()
        f = VGroup(
            box("IsReleased = false", BLUE, w=3.4, h=0.8, size=16, font=MONO),
            box("IsRunning = true", BLUE, w=3.4, h=0.8, size=16, font=MONO),
            box("IsCompleted = true", BLUE, w=3.4, h=0.8, size=16, font=MONO),
        ).arrange(RIGHT, buff=0.4).move_to([0, 0.9, 0])
        self.show(f)
        self.say("Many programs describe an order with a few yes/no flags.")
        q = label("running AND completed, but never released?", 18, RED).move_to([0, -0.6, 0])
        self.show(q)
        self.warn("Three flags allow 8 combinations. Most of them describe an order that cannot exist.")
        self.say("Every piece of code that reads the flags must guess what such an order means.")

        self.part()
        P = box("Planned", BLUE, w=2.0, h=0.7, size=16).move_to([-5.0, 1.0, 0])
        R = box("Released", BLUE, w=2.0, h=0.7, size=16).move_to([-1.7, 1.0, 0])
        U = box("Running", BLUE, w=2.0, h=0.7, size=16).move_to([1.6, 1.0, 0])
        C = box("Completed", GREEN, w=2.0, h=0.7, size=16).move_to([4.9, 1.0, 0])
        Z = box("Paused", ORANGE, w=2.0, h=0.7, size=16).move_to([1.6, -1.3, 0])
        X = box("Cancelled", RED, w=2.0, h=0.7, size=16).move_to([-3.35, -1.3, 0])
        self.show(P, R, U, C, Z, X)
        self.say("Instead: a short list of STATES. An order is in exactly one of them.")
        a1 = arrow(P, R, DIM, "Release", 13)
        a2 = arrow(R, U, DIM, "Start", 13)
        a3 = arrow(U, C, DIM, "Complete", 13)
        a4 = arrow([1.35, 0.6, 0], [1.35, -0.9, 0], DIM)
        a5 = arrow([1.85, -0.9, 0], [1.85, 0.6, 0], DIM)
        l45 = label("Pause / Resume", 13, DIM).move_to([3.0, -0.15, 0])
        a6 = arrow(P, X, DIM)
        a7 = arrow(R, X, DIM)
        a8 = arrow(Z, X, DIM, "Cancel", 13)
        self.show(a1, a2, a3, a4, a5, l45, a6, a7, a8)
        self.say("And arrows: each one is a TRIGGER that leads from one state to another.")
        tok = token("PO-1", YELLOW, 13)
        self.travel(tok, P.get_top() + UP * 0.3, R.get_top() + UP * 0.3, U.get_top() + UP * 0.3, C.get_top() + UP * 0.3, t=0.7)
        self.win("An order's life is a walk along the arrows.")
        self.flash(C, RED)
        self.warn("'Start' on a completed order? No arrow leaves Completed. Refused, without a special rule.")

        self.part()
        i = box("state + trigger", BLUE, w=3.0, h=0.9, size=17).move_to([-4.4, 1.0, 0])
        fn = box("ONE function", YELLOW, w=3.0, h=0.9, size=17, sub="knows every arrow").move_to([0, 1.0, 0])
        o = box("next state, or 'no'", GREEN, w=3.2, h=0.9, size=17).move_to([4.5, 1.0, 0])
        self.show(i, fn, o, arrow(i, fn), arrow(fn, o))
        self.say("In code the whole picture is one function: given a state and a trigger, what comes next?")
        ex = rows([
            "Planned   + Release   ->  Released",
            "Running   + Pause     ->  Paused",
            "Completed + Start     ->  not allowed",
        ], 16).move_to([0, -1.0, 0])
        for r in ex:
            self.show(r, t=0.3)
        self.play(ex[2].animate.set_color(RED), run_time=0.2)
        self.say("It looks nothing up and changes nothing. It only answers. So it is trivial to test.")
        self.win("Screens, APIs and message handlers all ask this one function. They cannot disagree.")

        self.recap([
            "A state is one value from a closed list, not a set of flags.",
            "Arrows are the only allowed moves. Everything else is refused.",
            "One pure function holds the table: (state, trigger) -> next state or no.",
            "Final states simply have no arrows out.",
        ])


class M26E2(Deep):
    title = "26 · Exercise 2 · Allowed here, but allowed now?"
    goal = "The table says a move exists. A guard says whether THIS order may make it right now."
    parts = ["Two questions", "Check first, change last", "Remember"]

    def story(self):
        self.part()
        order = row_box("PO-1  ·  Running", "produced 99 of 100", BLUE).move_to([-3.6, 1.0, 0])
        trig = token("Complete", YELLOW, 14).next_to(order, UP, buff=0.2)
        self.show(order, trig)
        self.say("The operator presses 'Complete' on a running order.")
        q1 = box("1. Is there an arrow?", TEAL, w=4.6, h=0.8, size=16).move_to([2.9, 1.4, 0])
        a1 = label("Running -> Completed: yes", 15, GREEN).next_to(q1, DOWN, buff=0.12)
        self.show(q1, a1)
        self.say("Question one goes to the table. Running to Completed exists.")
        q2 = box("2. Guard: all parts produced?", ORANGE, w=4.6, h=0.8, size=16).move_to([2.9, -0.4, 0])
        a2 = label("99 of 100: no", 15, RED).next_to(q2, DOWN, buff=0.12)
        self.show(q2, a2)
        self.warn("Question two is about this order today. One part is missing. Refused, with that reason.")
        o2 = row_box("PO-1  ·  Running", "produced 100 of 100", BLUE)
        swap(self, order, o2)
        a2b = label("100 of 100: yes", 15, GREEN).move_to(a2)
        self.play(Transform(a2, a2b), run_time=0.3)
        o3 = row_box("PO-1  ·  Completed", "produced 100 of 100", GREEN)
        swap(self, order, o3)
        self.recolor(order, GREEN)
        self.win("Both answers are yes. Now, and only now, the order moves.")

        self.part()
        order = row_box("PO-1  ·  Planned", "material not at the line", BLUE).move_to([-3.6, 1.0, 0])
        hist = box("history", PURPLE, w=4.6, h=1.0, size=16, sub="(empty)").move_to([-3.6, -0.9, 0])
        self.show(order, hist)
        steps = rows(["1. arrow exists?", "2. guards pass?", "3. write history line", "4. set the new state"], 17).move_to([3.0, 0.2, 0])
        self.show(steps)
        self.say("The order of the work matters: all the checking first, all the changing last.")
        self.play(steps[0].animate.set_color(GREEN), run_time=0.2)
        self.play(steps[1].animate.set_color(RED), run_time=0.2)
        self.flash(order, RED)
        self.warn("'Release' fails its guard: no material. Nothing was changed yet, so nothing is half done.")
        o2 = row_box("PO-1  ·  Planned", "material at the line", BLUE)
        swap(self, order, o2)
        self.play(*[s.animate.set_color(GREEN) for s in steps], run_time=0.3)
        h2 = box("history", PURPLE, w=4.6, h=1.0, size=16, sub="06:00  Planned -Release-> Released")
        swap(self, hist, h2)
        o3 = row_box("PO-1  ·  Released", "material at the line", GREEN)
        swap(self, order, o3)
        self.win("Every move leaves a line: from, trigger, to, when. That is your audit trail.")

        self.recap([
            "Table first: is this move possible at all from here?",
            "Guards second: is it right for this order now? Say what is missing.",
            "Change nothing until every check has passed.",
            "One place applies moves, so one place can record them.",
        ])


class M26E3(Deep):
    title = "26 · Exercise 3 · Two people, one order"
    goal = "The state is in a table. Between your read and your write, someone else can change it."
    parts = ["The lost update", "A version number", "Read again, decide again", "Remember"]

    def actors(self, sub):
        row = row_box("PO-1", sub, TEAL, w=4.2).move_to([0, 1.2, 0])
        op = box("operator", BLUE, w=2.6, h=0.8, size=16).move_to([-4.6, -0.6, 0])
        pl = box("planner", PURPLE, w=2.6, h=0.8, size=16).move_to([4.6, -0.6, 0])
        return row, op, pl

    def story(self):
        self.part()
        row, op, pl = self.actors("Released")
        self.show(row, op, pl)
        s1 = label("saw: Released", 14, DIM).next_to(op, DOWN, buff=0.15)
        s2 = label("saw: Released", 14, DIM).next_to(pl, DOWN, buff=0.15)
        self.show(s1, s2)
        self.say("Two people open the same released order. Both see 'Released'.")
        w1 = label("Start", 15, GREEN).move_to([-2.6, 0.4, 0])
        self.show(w1)
        swap(self, row, row_box("PO-1", "Running", TEAL, w=4.2))
        self.say("The operator starts it. The machine begins to produce.")
        w2 = label("Cancel", 15, RED).move_to([2.6, 0.4, 0])
        self.show(w2)
        swap(self, row, row_box("PO-1", "Cancelled", RED, w=4.2))
        self.recolor(row, RED)
        self.warn("The planner, still looking at 'Released', cancels it. The later write simply wins.")
        self.warn("The machine is running an order that the system says is cancelled.")

        self.part()
        row, op, pl = self.actors("Released  ·  version 1")
        self.show(row, op, pl)
        s1 = label("read: version 1", 14, DIM).next_to(op, DOWN, buff=0.15)
        s2 = label("read: version 1", 14, DIM).next_to(pl, DOWN, buff=0.15)
        self.show(s1, s2)
        self.say("Give the row a version number that goes up with every change. Both read version 1.")
        w1 = label("Start, if still version 1", 14, GREEN).move_to([-3.3, 0.35, 0])
        self.show(w1)
        swap(self, row, row_box("PO-1", "Running  ·  version 2", TEAL, w=4.2))
        self.win("The operator's write says: only if it is still version 1. It is. Now it is version 2.")
        w2 = label("Cancel, if still version 1", 14, RED).move_to([3.3, 0.35, 0])
        self.show(w2)
        self.flash(row, RED)
        self.warn("The planner's write says the same. It is no longer version 1: no row changes.")
        self.say("Nothing was overwritten, and the planner's program KNOWS that it was too late.")

        self.part()
        row, op, pl = self.actors("Running  ·  version 2")
        self.show(row, pl)
        st = rows(["1. read again", "2. ask the table again", "3. write, if still version 2"], 16).move_to([-3.6, -0.6, 0])
        self.show(st[0])
        self.say("So it reads again. Everything it knew is out of date, not just the version.")
        self.show(st[1])
        v = label("Cancel a RUNNING order?  not allowed", 16, RED).move_to([0, -2.1, 0])
        self.show(v)
        self.warn("The order is running now. Cancelling a running order is not in the table.")
        self.win("The planner gets a clear answer instead of a silent overwrite.")
        self.show(st[2])
        self.say("Had the move still been allowed, it would write with the new version. A few tries, then give up.")

        self.recap([
            "Read and write are two moments. Things change in between.",
            "Write only if the version is the one you read.",
            "After a conflict read again AND decide again.",
            "Limit the attempts. A row that always changes is a problem to report.",
        ])


class M26E4(Deep):
    title = "26 · Exercise 4 · Remember how far you got"
    goal = "Four steps in four systems. The server restarts after the second one."
    parts = ["Progress in memory", "Checkpoints", "The step that runs twice", "Remember"]

    def steps(self, y=1.2):
        names = ["reserve material", "book machine", "print labels", "confirm to ERP"]
        return VGroup(*[box(n, BLUE, w=2.7, h=0.7, size=15) for n in names]).arrange(RIGHT, buff=0.35).move_to([0, y, 0])

    def story(self):
        self.part()
        st = self.steps()
        self.show(st)
        proc = row_box("process", "in memory: done 0", PURPLE, w=3.4).move_to([0, -0.9, 0])
        self.show(proc)
        self.say("A workflow: four steps, each in another system. A process runs them in a loop.")
        self.recolor(st[0], GREEN)
        swap(self, proc, row_box("process", "in memory: done 1", PURPLE, w=3.4))
        self.recolor(st[1], GREEN)
        swap(self, proc, row_box("process", "in memory: done 2", PURPLE, w=3.4))
        self.say("How far it has got is a variable in the process's memory.")
        self.hide(proc)
        self.warn("The server restarts. The process is gone, and the variable with it.")
        proc2 = row_box("new process", "in memory: done 0", PURPLE, w=3.4).move_to([0, -0.9, 0])
        self.show(proc2)
        self.flash(st[0], RED)
        self.warn("Start again from the top? Material is reserved twice. Do nothing? The order stays half started.")

        self.part()
        st = self.steps()
        row = row_box("Workflows table  ·  wf-1", "next step: 0", TEAL, w=5.0).move_to([0, -1.6, 0])
        proc = box("process", PURPLE, w=2.6, h=0.7, size=16).move_to([0, -0.2, 0])
        self.show(st, row, proc)
        self.say("Write the position into a database row. After EVERY step. That save is a checkpoint.")
        self.recolor(st[0], GREEN)
        swap(self, row, row_box("Workflows table  ·  wf-1", "next step: 1", TEAL, w=5.0))
        self.recolor(st[1], GREEN)
        swap(self, row, row_box("Workflows table  ·  wf-1", "next step: 2", TEAL, w=5.0))
        self.hide(proc)
        self.warn("The server restarts. The process is gone. The row is not.")
        proc2 = box("new process", PURPLE, w=2.6, h=0.7, size=16).move_to([0, -0.2, 0])
        self.show(proc2)
        self.flash(row, YELLOW)
        self.say("The new process reads the row first: next step is 2. It never looks at steps 0 and 1.")
        self.recolor(st[2], GREEN)
        swap(self, row, row_box("Workflows table  ·  wf-1", "next step: 3", TEAL, w=5.0))
        self.recolor(st[3], GREEN)
        swap(self, row, row_box("Workflows table  ·  wf-1", "Completed", GREEN, w=5.0))
        self.win("Finished, by a different process than the one that started. That is durable execution.")

        self.part()
        st = self.steps()
        for i in (0, 1):
            st[i].rect.set_stroke(GREEN).set_fill(GREEN, opacity=0.14)
        row = row_box("Workflows table  ·  wf-1", "next step: 2", TEAL, w=5.0).move_to([0, -1.6, 0])
        self.show(st, row)
        self.recolor(st[2], GREEN)
        self.say("One gap remains. 'print labels' finishes ...")
        self.flash(row, RED)
        self.warn("... and the process dies BEFORE the checkpoint is written. The row still says 2.")
        self.recolor(st[2], ORANGE)
        self.warn("After the restart, 'print labels' runs a second time. This cannot be prevented.")
        key = mono("key: wf-1:print labels   (the same both times)", 16, YELLOW).move_to([0, -0.2, 0])
        self.show(key)
        self.win("It can be made harmless. The step sends the same key both times, and the printer prints once.")

        self.recap([
            "Progress belongs in a table, not in a variable.",
            "Checkpoint after each step. Load before the first.",
            "Save after the step: a step may repeat, but is never skipped.",
            "So every step must be idempotent. Give it a stable key.",
        ])


class M26E5(Deep):
    title = "26 · Exercise 5 · Later is a time in a table"
    goal = "Wait 30 minutes. Try again in 10 seconds. How, if the process may restart at any moment?"
    parts = ["Do not sleep", "A timer is a time", "Retry later", "Giving up", "Remember"]

    def story(self):
        self.part()
        proc = row_box("process", "waiting 30 minutes in memory ...", PURPLE, w=5.2).move_to([0, 0.9, 0])
        self.show(proc)
        self.say("'Let the coating cure for 30 minutes, then inspect.' The obvious code just waits.")
        clock = mono("minute 12:  new version deployed", 16, RED).move_to([0, -0.6, 0])
        self.show(clock)
        self.hide(proc)
        self.warn("The wait lived inside the process. So did the fact that anything was waiting.")
        self.warn("Nobody inspects that part. Nothing reports an error either.")

        self.part()
        row = row_box("wf-1  ·  next step: inspect", "RunAt 10:30", TEAL, w=5.4).move_to([0, 1.1, 0])
        self.show(row)
        self.say("Store WHEN, not how long: 'do not touch this row before 10:30'. Then stop.")
        poll = box("poller", ORANGE, w=2.4, h=0.8, size=16, sub="anything due?").move_to([-4.2, -0.9, 0])
        self.show(poll)
        t1 = mono("10:12   no", 16, DIM).move_to([0.2, -0.5, 0])
        t2 = mono("10:29   no", 16, DIM).move_to([0.2, -0.95, 0])
        t3 = mono("10:30   yes: run 'inspect'", 16, GREEN).move_to([1.35, -1.4, 0])
        self.show(t1)
        self.say("A background job asks the table every few seconds what is due. Restarts do not matter.")
        self.show(t2)
        self.show(t3)
        self.flash(row, GREEN)
        self.win("A durable timer is one column and one question. No thread waits anywhere.")

        self.part()
        row = row_box("wf-1  ·  step: confirm to ERP", "Attempts 0  ·  RunAt 10:00:00", TEAL, w=6.0).move_to([0, 1.1, 0])
        self.show(row)
        self.say("The same column handles retries. The step fails: the ERP does not answer.")
        for n, at, wait in [(1, "10:00:10", "10 s"), (2, "10:00:30", "20 s"), (3, "10:01:10", "40 s")]:
            swap(self, row, row_box("wf-1  ·  step: confirm to ERP", "Attempts %d  ·  RunAt %s" % (n, at), ORANGE, w=6.0), t=0.35)
            l = mono("failure %d   wait %s   (backoff from module 24)" % (n, wait), 15, ORANGE).move_to([0, 0.1 - 0.45 * n, 0])
            self.show(l, t=0.3)
            self.wait(0.5)
        self.say("Each failure: count it, compute the next time, save, stop. The wait doubles.")
        self.win("Between attempts nothing runs. An outage of an hour costs a few rows a few updates.")

        self.part()
        row = row_box("wf-1  ·  step: confirm to ERP", "Attempts 3 of 4  ·  Status Running", ORANGE, w=6.4).move_to([0, 1.1, 0])
        self.show(row)
        self.say("Retries need a limit. This step has failed three times; four attempts are allowed.")
        swap(self, row, row_box("wf-1  ·  step: confirm to ERP", "Status Compensating  ·  Attempts 0", RED, w=6.4))
        self.recolor(row, RED)
        self.warn("The fourth attempt fails too. Give up: the status changes from Running to Compensating.")
        n = label("the step number stays: it marks where the undoing starts (exercise 6)", 15, DIM).move_to([0, -0.6, 0])
        self.show(n)
        self.say("From now on the same loop walks backwards and undoes the completed steps.")

        self.recap([
            "Never wait in memory. Write a time into the row and return.",
            "RunAt is the timer AND the retry schedule.",
            "One call runs one step and saves once.",
            "Success resets the attempt counter. The limit turns Running into Compensating.",
        ])


class M26E6(Deep):
    title = "26 · Exercise 6 · Undo that survives a restart"
    goal = "A step failed for good. Two earlier steps already changed other systems."
    parts = ["Where the saga lives", "One step back per tick", "When the undo fails", "Remember"]

    def steps(self):
        s = VGroup(
            box("0  reserve material", GREEN, w=3.3, h=0.7, size=15),
            box("1  book machine", GREEN, w=3.3, h=0.7, size=15),
            box("2  confirm to ERP", RED, w=3.3, h=0.7, size=15),
        ).arrange(RIGHT, buff=0.4).move_to([0, 1.2, 0])
        return s

    def story(self):
        self.part()
        st = self.steps()
        self.show(st)
        self.say("Steps 0 and 1 completed. Step 2 failed for good. Module 25 called this a saga.")
        row = row_box("wf-1  ·  Compensating", "StepIndex 2", TEAL, w=4.8).move_to([0, -0.9, 0])
        self.show(row)
        self.say("There, the list of completed steps was in memory. Here it is one number in the row.")
        n = label("StepIndex 2  =  steps 0 and 1 completed, step 2 did not", 16, YELLOW).move_to([0, -2.2, 0])
        self.show(n)
        self.win("That number is all a new process needs to know what must be undone.")

        self.part()
        st = self.steps()
        row = row_box("wf-1  ·  Compensating", "StepIndex 2", TEAL, w=4.8).move_to([0, -0.9, 0])
        self.show(st, row)
        self.flash(st[1], ORANGE)
        self.recolor(st[1], DIM)
        swap(self, row, row_box("wf-1  ·  Compensating", "StepIndex 1", TEAL, w=4.8))
        self.say("One call undoes ONE step, the newest completed one, and saves: StepIndex 1.")
        r = label("restart here? no problem", 15, DIM).move_to([0, 0.2, 0])
        self.show(r)
        self.flash(st[0], ORANGE)
        self.recolor(st[0], DIM)
        swap(self, row, row_box("wf-1  ·  Failed", "StepIndex 0  ·  everything undone", PURPLE, w=4.8))
        self.say("The next call undoes the one before. StepIndex 0: nothing is left.")
        self.win("Status 'Failed' means: it did not work, and nothing was left behind.")
        self.warn("The failed step 2 itself is never undone. It did not happen.")

        self.part()
        st = self.steps()
        row = row_box("wf-1  ·  Compensating", "StepIndex 1  ·  Attempts 0", TEAL, w=5.6).move_to([0, -0.9, 0])
        self.show(st, row)
        self.recolor(st[1], DIM)
        self.flash(st[0], RED)
        swap(self, row, row_box("wf-1  ·  Compensating", "StepIndex 1  ·  Attempts 1  ·  RunAt +10 s", ORANGE, w=5.6))
        self.say("An undo can fail too: the warehouse does not answer. Same answer as before: retry later.")
        swap(self, row, row_box("wf-1  ·  NeedsAttention", "StepIndex 1  ·  warehouse did not answer", RED, w=5.6))
        self.recolor(row, RED)
        self.warn("If it keeps failing, stop and call a person. The row says exactly what is not undone.")
        self.say("Material reserved for an order that will never run must not go unnoticed.")

        self.recap([
            "StepIndex is the saga's memory: steps below it completed.",
            "Undo one step per call, newest first, and save.",
            "The failed step is not undone.",
            "A failing undo is retried, then handed to a person. Never dropped.",
        ])


class M26E7(Deep):
    title = "26 · Exercise 7 · The heartbeat"
    goal = "Something has to look at the table and do the work. Maybe two somethings."
    parts = ["Which rows are due?", "Two workers", "A worker dies", "Remember"]

    def story(self):
        self.part()
        tbl = VGroup(
            box("wf-1   Running        RunAt 09:59", TEAL, w=6.2, h=0.6, size=15, font=MONO),
            box("wf-2   Compensating   RunAt 10:00", TEAL, w=6.2, h=0.6, size=15, font=MONO),
            box("wf-3   Running        RunAt 10:30", TEAL, w=6.2, h=0.6, size=15, font=MONO),
            box("wf-4   Completed", TEAL, w=6.2, h=0.6, size=15, font=MONO),
        ).arrange(DOWN, buff=0.12).move_to([2.6, 0.3, 0])
        poll = box("poller", ORANGE, w=2.6, h=1.0, size=17, sub="now: 10:00").move_to([-4.4, 0.3, 0])
        self.show(tbl, poll)
        self.say("Every few seconds the poller asks: which rows are still going, and due by now?")
        self.recolor(tbl[0], GREEN)
        self.recolor(tbl[1], GREEN)
        self.say("wf-1 and wf-2 are due. Each gets ONE step: forwards if Running, backwards if Compensating.")
        self.recolor(tbl[2], DIM)
        self.recolor(tbl[3], DIM)
        self.say("wf-3 is waiting on its timer. wf-4 is finished. Both are left alone.")
        self.win("That loop, the row, and your steps: that is the whole engine.")

        self.part()
        row = row_box("wf-1  ·  due", "claimed by: nobody", TEAL, w=4.6).move_to([0, 1.1, 0])
        A = box("worker A", BLUE, w=2.4, h=0.8, size=16).move_to([-4.4, -0.8, 0])
        B = box("worker B", PURPLE, w=2.4, h=0.8, size=16).move_to([4.4, -0.8, 0])
        self.show(row, A, B)
        self.say("For availability the service runs twice. Both workers find wf-1 at the same moment.")
        self.warn("Without a rule, both run the same step at once.")
        swap(self, row, row_box("wf-1  ·  due", "claimed by: A, until 10:02", BLUE, w=4.6))
        self.recolor(row, BLUE)
        self.win("So each first tries to CLAIM the row: write its name on it. Only one write succeeds.")
        x = label("claim refused: skip it", 15, DIM).next_to(B, DOWN, buff=0.15)
        self.show(x)
        self.say("B sees that it lost and moves on to the next row. A does the step and releases the claim.")

        self.part()
        row = row_box("wf-1", "claimed by: A, until 10:02", BLUE, w=4.6).move_to([0, 1.1, 0])
        A = box("worker A", BLUE, w=2.4, h=0.8, size=16).move_to([-4.4, -0.8, 0])
        B = box("worker B", PURPLE, w=2.4, h=0.8, size=16).move_to([4.4, -0.8, 0])
        self.show(row, A, B)
        self.hide(A)
        self.warn("Worker A dies in the middle of the step. It can no longer release anything.")
        c1 = mono("10:01   B: still claimed, skip", 15, DIM).move_to([0, -0.5, 0])
        c2 = mono("10:02   B: claim expired, take it", 15, GREEN).move_to([0.25, -1.0, 0])
        self.show(c1)
        self.say("The claim is a LEASE: it carries an end time. Nobody has to notice that A is gone.")
        self.show(c2)
        swap(self, row, row_box("wf-1", "claimed by: B, until 10:04", PURPLE, w=4.6))
        self.recolor(row, PURPLE)
        self.win("At 10:02 the lease has run out. B claims the row and repeats the step. Idempotent, as always.")

        self.recap([
            "Poll: still going, RunAt reached, not claimed.",
            "Claim before you work. Load after you claim.",
            "A lease expires by itself, so a dead worker blocks nothing for long.",
            "One step per instance per round keeps everyone moving.",
        ])
