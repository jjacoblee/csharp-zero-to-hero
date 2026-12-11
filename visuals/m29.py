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


class M29E1(Deep):
    title = "29 · Exercise 1 · Do it again until told to stop"
    goal = "A service does one small job every few seconds, for months. What can end it?"
    parts = ["Work, wait, repeat", "One bad round", "Told to stop", "Two kinds of cancelled", "Remember"]

    def ring(self):
        w = box("work", BLUE, w=2.4, h=0.9, size=18).move_to([-2.6, 0.9, 0])
        p = box("wait 5 s", TEAL, w=2.4, h=0.9, size=18).move_to([2.6, 0.9, 0])
        a1 = arrow(w.get_top() + UP * 0.05, p.get_top() + UP * 0.05, path_arc=-1.0)
        a2 = arrow(p.get_bottom() + DOWN * 0.05, w.get_bottom() + DOWN * 0.05, path_arc=-1.0)
        return w, p, a1, a2

    def story(self):
        self.part()
        w, p, a1, a2 = self.ring()
        self.show(w, p, a1, a2)
        self.say("The whole service is a circle: do the work, wait a little, do it again.")
        for _ in range(2):
            self.flash(w, YELLOW, t=0.3)
            self.flash(p, YELLOW, t=0.3)
        self.say("The next round starts only when the last one has finished. Two rounds can never run at once.")
        self.win("It is ordinary code with no Windows in it. That is why it can be tested.")

        self.part()
        w, p, a1, a2 = self.ring()
        self.show(w, p, a1, a2)
        self.recolor(w, RED)
        e = mono("SqlException: the server is restarting", 16, RED).move_to([0, -0.9, 0])
        self.show(e)
        self.warn("At 03:10 the database restarts. This round fails. If the error escapes, the circle is broken.")
        self.say("The process is still there. Windows shows 'Running'. Nothing happens until somebody notices.")
        self.recolor(w, BLUE)
        self.flash(p, YELLOW)
        self.win("So catch the error of ONE round, report it, and still wait. At 03:11 the next round works.")
        self.warn("And do wait. Without the pause, a database that is down is asked a thousand times a second.")

        self.part()
        w, p, a1, a2 = self.ring()
        stop = box("stop", ORANGE, w=1.6, h=0.7, size=16).move_to([0, -1.0, 0])
        self.show(w, p, a1, a2)
        self.say("Windows installs updates and asks the service to stop. That request arrives as a token.")
        self.show(stop)
        self.flash(p, ORANGE)
        self.say("Most of the time the loop is in the wait. The wait ends at once when the token is cancelled.")
        self.hide(a1, a2)
        self.win("Then leave the circle and return normally. A stop is not an error, so no exception comes out.")

        self.part()
        a = row_box("stop was requested", "OperationCanceledException", ORANGE, w=5.4).move_to([-3.2, 0.9, 0])
        b = row_box("the ERP call timed out", "OperationCanceledException", RED, w=5.4).move_to([3.2, 0.9, 0])
        self.show(a, b)
        self.warn("A trap: a timeout inside the work throws the very same exception type as a stop.")
        ra = label("leave the loop", 17, GREEN).next_to(a, DOWN, buff=0.3)
        rb = label("an error: report it, go on", 17, GREEN).next_to(b, DOWN, buff=0.3)
        self.show(ra, rb)
        self.win("Tell them apart by asking the token: was a stop really requested? Only then leave.")

        self.recap([
            "Loop while no stop is requested: work, then wait.",
            "The work failed: report it, keep going, and still wait.",
            "Cancelled AND stop requested: leave the loop.",
            "The method ends normally. A stop is never an exception.",
        ])


class M29E2(Deep):
    title = "29 · Exercise 2 · Start fast, stop clean"
    goal = "Windows says 'start' and expects an answer in seconds. The work runs for months."
    parts = ["Start must return", "Hand the work off", "Stop, with a limit", "Remember"]

    def story(self):
        self.part()
        win = box("Windows", BLUE, w=2.4, h=0.9, size=17).move_to([-4.4, 0.9, 0])
        svc = row_box("OnStart", "runs the loop itself", RED, w=4.2).move_to([2.6, 0.9, 0])
        self.show(win, svc)
        self.travel(token("start", YELLOW, 13), win.get_right(), svc.get_left(), t=0.5)
        clock = mono("waiting ...  10 s ...  20 s ...  30 s", 17, ORANGE).move_to([0, -0.6, 0])
        self.show(clock)
        self.warn("The loop never returns. Windows waits about 30 seconds, then reports: the service did not respond.")

        self.part()
        win = box("Windows", BLUE, w=2.4, h=0.9, size=17).move_to([-4.8, 0.9, 0])
        svc = box("OnStart", TEAL, w=2.2, h=0.9, size=17).move_to([-0.6, 0.9, 0])
        bg = row_box("background task", "work, wait, work ...", GREEN, w=4.0).move_to([4.2, 0.9, 0])
        self.show(win, svc)
        self.travel(token("start", YELLOW, 13), win.get_right(), svc.get_left(), t=0.4)
        self.show(bg)
        self.travel(token("go", GREEN, 13), svc.get_right(), bg.get_left(), t=0.4)
        self.travel(token("started", GREEN, 13), svc.get_left(), win.get_right(), t=0.4)
        self.win("Start hands the loop to a background task and returns at once.")
        keep = mono("kept: the task (to wait for it later)   and   a way to cancel it", 16, YELLOW).move_to([0, -0.7, 0])
        self.show(keep)
        self.say("It keeps two things for later: the running task, and the switch that cancels it.")

        self.part()
        svc = box("OnStop", TEAL, w=2.2, h=0.9, size=17).move_to([-3.8, 0.9, 0])
        bg = row_box("background task", "finishing the current row", GREEN, w=4.4).move_to([2.8, 0.9, 0])
        self.show(svc, bg)
        self.travel(token("cancel", ORANGE, 13), svc.get_right(), bg.get_left(), t=0.4)
        self.say("Stop flips the switch. Then it WAITS: the work needs a moment to finish what it is doing.")
        self.warn("Return without waiting, and the process is gone in the middle of a write.")
        swap(self, bg, row_box("background task", "done", GREEN, w=4.4), t=0.3)
        self.win("The work ended in time: a clean stop.")
        swap(self, bg, row_box("background task", "stuck in a network call", RED, w=4.4), t=0.3)
        lim = mono("limit: 20 s", 17, ORANGE).move_to([0, -0.6, 0])
        self.show(lim)
        self.warn("But do not wait for ever. After the limit, give up, say so in the log, and let Windows end it.")

        self.recap([
            "Start: begin the work in the background, return immediately.",
            "Keep the task and the cancel switch.",
            "Stop: cancel, then wait for the task OR a time limit, whichever is first.",
            "Report whether the stop was clean.",
        ])


class M29E3(Deep):
    title = "29 · Exercise 3 · Same program, different plant"
    goal = "One build runs on a developer PC, a test server and three plants. Only the settings differ."
    parts = ["Layers", "The strongest wins", "Fail with a name", "Remember"]

    def stack(self, x=-3.0):
        names = [("command line", "(nothing)", DIM), ("environment", "Poll:Seconds = 30", GREEN), ("file", "Erp:Url = https://erp.plant1", TEAL), ("defaults in code", "Poll:Seconds = 5   Erp:Url = localhost", BLUE)]
        g = VGroup(*[row_box(n, s, c, w=6.2).scale(0.68) for n, s, c in names]).arrange(DOWN, buff=0.08).move_to([x, 0.1, 0])
        return g

    def story(self):
        self.part()
        g = self.stack(0)
        self.show(g[3])
        self.say("Start with defaults in the code: values that work on a developer's machine.")
        self.show(g[2])
        self.say("A file next to the program overrides what this plant needs different.")
        self.show(g[1], g[0])
        self.win("Environment variables on the server override the file. The command line overrides everything.")

        self.part()
        g = self.stack(-3.2)
        self.show(g)
        q = mono("Poll:Seconds ?", 18, YELLOW).move_to([4.0, 1.4, 0])
        self.show(q)
        self.say("To find a value, look from the TOP layer down. The first layer that has the key answers.")
        self.flash(g[0], RED, t=0.3)
        self.flash(g[1], GREEN, t=0.5)
        a = mono("= 30", 18, GREEN).next_to(q, DOWN, buff=0.25)
        self.show(a)
        q2 = mono("Erp:Url ?", 18, YELLOW).move_to([4.0, -0.2, 0])
        self.show(q2)
        self.flash(g[0], RED, t=0.25)
        self.flash(g[1], RED, t=0.25)
        self.flash(g[2], GREEN, t=0.5)
        a2 = mono("= https://erp.plant1", 16, GREEN).next_to(q2, DOWN, buff=0.25)
        self.show(a2)
        self.win("Layers are merged key by key. Each key comes from the strongest layer that mentions it.")

        self.part()
        bad = row_box("environment", "Poll:Seconds = 3O", RED, w=5.0).move_to([0, 1.2, 0])
        self.show(bad)
        self.warn("Somebody types the letter O instead of a zero. What should the program do?")
        w1 = mono("quietly use the default 5        ->  a day lost wondering why the change does nothing", 14, RED).move_to([0, 0.0, 0])
        w2 = mono("stop:  'Poll:Seconds' must be a whole number, but is '3O'   ->  fixed in a minute", 14, GREEN).move_to([0, -0.6, 0])
        self.show(w1)
        self.show(w2)
        self.win("A wrong setting is an error. Say which key, and show the value that was found.")
        self.say("The same for a setting that must be there and is not: stop at start-up, and name it.")

        self.recap([
            "Layers from weakest to strongest. Look from the strongest down.",
            "Missing and optional: use the default.",
            "Missing and required: fail, naming the key.",
            "Present but unusable: fail, naming the key and the value.",
        ])


class M29E4(Deep):
    title = "29 · Exercise 4 · No passwords in files or logs"
    goal = "A password in a settings file ends up in Git, in backups and in emails. Where does it go instead?"
    parts = ["Where files travel", "A reference, not the value", "The log is a file too", "Remember"]

    def story(self):
        self.part()
        f = row_box("settings file", "Password=Tr0ub4dor&3", RED, w=4.6).move_to([-3.6, 0.9, 0])
        places = [box(t, DIM, w=2.6, h=0.6, size=15).move_to([3.8, 1.55 - 0.72 * i, 0]) for i, t in enumerate(["source control", "backups", "a support ticket", "a colleague's laptop"])]
        self.show(f)
        self.say("A settings file is copied all the time. That is its job.")
        for p in places:
            self.show(p, t=0.25)
            self.travel(token("", RED), f.get_right(), p.get_left(), t=0.3)
        self.warn("Wherever the file goes, the password goes. And nobody can list all those places afterwards.")

        self.part()
        f = row_box("settings file", "Password=secret:SqlPassword", GREEN, w=5.4).move_to([-3.4, 1.2, 0])
        st = row_box("secret store on the server", "SqlPassword -> Tr0ub4dor&3", YELLOW, w=5.4).move_to([3.4, 1.2, 0])
        self.show(f)
        self.say("Instead the file holds a reference: the NAME of the secret, marked with a prefix.")
        self.show(st)
        self.say("The value lives in a protected store on the server: encrypted by Windows, or in a vault.")
        mem = row_box("in memory, at run time", "Password=Tr0ub4dor&3", TEAL, w=5.0).move_to([0, -0.6, 0])
        self.travel(token("SqlPassword ?", YELLOW, 13), f.get_bottom(), st.get_bottom() + DOWN * 0.3, t=0.6)
        self.show(mem)
        self.win("The program swaps the reference for the value when it starts. Only its memory ever holds both.")
        self.say("Best of all is no password: a service account that Windows itself authenticates.")

        self.part()
        a = rows(["ERROR  Cannot connect with", "       Server=sql01;User Id=svc;Password=Tr0ub4dor&3"], 16, RED).move_to([0, 1.3, 0])
        self.show(a)
        self.warn("Then the connection fails, and a helpful error message writes the whole thing into the log.")
        self.say("Logs are read by more people than settings are, and kept for years.")
        b = rows(["ERROR  Cannot connect with", "       Server=sql01;User Id=svc;Password=***"], 16, GREEN).move_to([0, -0.2, 0])
        self.show(b)
        self.win("Clean every such text before it is written: keep the keys, mask the values that give access.")

        self.recap([
            "Settings hold a reference such as secret:SqlPassword.",
            "Resolve it from a protected store at run time. Unknown name: fail, naming it.",
            "Before logging: mask the value of every sensitive key.",
            "The secret itself never appears in a file, a log or an error message.",
        ])


class M29E5(Deep):
    title = "29 · Exercise 5 · One id for the whole journey"
    goal = "An order passed through three programs and got lost. Each has its own log. Which lines belong together?"
    parts = ["Three logs, no thread", "Trace and span", "The header", "Remember"]

    def progs(self):
        return [box(t, BLUE, w=2.8, h=0.9, size=16).move_to([x, 1.2, 0]) for t, x in (("web API", -4.4), ("MES service", 0), ("ERP adapter", 4.4))]

    def story(self):
        self.part()
        ps = self.progs()
        self.show(*ps)
        logs = [mono(t, 13, DIM).next_to(p, DOWN, buff=0.3) for p, t in zip(ps, ["10:15:02 POST /finish", "10:15:02 order finished", "10:15:03 booked 500"])]
        self.show(*logs)
        self.warn("Three log files on three servers, thousands of lines a minute. Matching by time is guesswork.")
        self.win("Give the request an id where it enters, and make every program write it on every line.")

        self.part()
        ps = self.progs()
        self.show(*ps)
        tr = mono("trace id  4bf9...4736     the same everywhere", 16, YELLOW).move_to([0, -1.1, 0])
        self.show(tr)
        sp = [mono("span " + s, 15, GREEN).next_to(p, DOWN, buff=0.25) for p, s in zip(ps, ["1111", "2222", "3333"])]
        self.show(sp[0])
        self.say("The trace id names the whole journey. It is created once and never changes.")
        self.travel(token("4bf9 / 1111", YELLOW, 12), ps[0].get_right(), ps[1].get_left(), t=0.6)
        self.show(sp[1])
        self.say("Each program adds a span id of its own: the name of ITS step. It sends that on with the call.")
        self.travel(token("4bf9 / 2222", YELLOW, 12), ps[1].get_right(), ps[2].get_left(), t=0.6)
        self.show(sp[2])
        par = mono("parent 1111                    parent 2222", 14, DIM).move_to([2.2, -0.45, 0])
        self.show(par)
        self.win("Same trace, new span, and the caller's span as the parent. Now the steps form a chain.")

        self.part()
        h = mono("00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01", 17, FG).move_to([0, 1.3, 0])
        self.show(h)
        names = mono("version       trace id: 32 hex digits        span id: 16      flags", 14, YELLOW).move_to([0, 0.7, 0])
        self.show(names)
        self.say("The id travels in a header with a fixed, agreed format, so that programs of any language understand it.")
        self.warn("The header comes from outside. Check it strictly, and never crash on a bad one: just say no.")
        bad = rows(["too short            ->  no", "UPPER CASE           ->  no", "all zeros            ->  no"], 15, RED).move_to([0, -0.6, 0])
        self.show(bad)
        self.win("A program that passes rubbish on breaks the trace for everybody after it.")

        self.recap([
            "Read: four parts, exact lengths, lower-case hex, not all zero. Otherwise false.",
            "Child: same trace id, a new span id, my span as its parent.",
            "Write: version, trace id, MY span id, flags.",
            "Never forward the incoming header unchanged.",
        ])


class M29E6(Deep):
    title = "29 · Exercise 6 · The id is always at hand"
    goal = "The log line is written twenty calls deep. How does it know which request it belongs to?"
    parts = ["Pass it everywhere?", "One shared variable?", "A value that follows the work", "Scopes", "Remember"]

    def story(self):
        self.part()
        chain_ = rows(["Handle(order, trace)", "  Validate(order, trace)", "    LoadRecipe(id, trace)", "      Query(sql, trace)", "        Log(text, trace)"], 16).move_to([0, 0.5, 0])
        self.show(chain_)
        self.warn("One way: add a 'trace' parameter to every method on the way down. Every single one.")
        self.say("It works, and it fills the whole code base with a parameter that most methods only pass along.")

        self.part()
        v = row_box("static variable", "current trace = ?", RED, w=4.4).move_to([0, 0.2, 0])
        a = box("request A", BLUE, w=2.4, h=0.8, size=16).move_to([-4.6, 1.5, 0])
        b = box("request B", GREEN, w=2.4, h=0.8, size=16).move_to([4.6, 1.5, 0])
        self.show(v, a, b)
        self.travel(token("A", BLUE, 13), a.get_bottom(), v.get_left(), t=0.4)
        swap(self, v, row_box("static variable", "current trace = A", RED, w=4.4), t=0.2)
        self.travel(token("B", GREEN, 13), b.get_bottom(), v.get_right(), t=0.4)
        swap(self, v, row_box("static variable", "current trace = B", RED, w=4.4), t=0.2)
        self.warn("Another way: one shared variable. But a server handles many requests at once. B overwrites A.")
        self.say("Request A now writes its log lines with B's id. Worse than no id at all.")

        self.part()
        a = box("request A", BLUE, w=2.4, h=0.8, size=16).move_to([-5.0, 1.3, 0])
        b = box("request B", GREEN, w=2.4, h=0.8, size=16).move_to([-5.0, -0.1, 0])
        fa = [box(t, BLUE, w=2.2, h=0.7, size=14).move_to([-1.6 + 2.8 * i, 1.3, 0]) for i, t in enumerate(["before await", "after await", "another thread"])]
        fb = [box(t, GREEN, w=2.2, h=0.7, size=14).move_to([-1.6 + 2.8 * i, -0.1, 0]) for i, t in enumerate(["before await", "after await", "another thread"])]
        self.show(a, b)
        self.say("What is needed is a variable with one value PER request, that travels with the request's work.")
        for x, y in zip(fa, fb):
            self.show(x, y, t=0.3)
        la = mono("sees A", 14, BLUE).next_to(fa[2], RIGHT, buff=0.2)
        lb = mono("sees B", 14, GREEN).next_to(fb[2], RIGHT, buff=0.2)
        self.show(la, lb)
        self.win("That exists. The value follows the work across every await, onto whatever thread continues it.")
        self.say("Each request sees only its own. Code twenty calls deep just reads it.")

        self.part()
        o = RoundedRectangle(corner_radius=0.15, width=9.0, height=2.6, stroke_color=BLUE).move_to([0, 0.5, 0])
        ol = mono("scope: trace A", 15, BLUE).next_to(o.get_corner(UL), DR, buff=0.15)
        i = RoundedRectangle(corner_radius=0.15, width=5.0, height=1.1, stroke_color=GREEN).move_to([0, 0.3, 0])
        il = mono("scope: child span", 15, GREEN).move_to(i)
        self.show(o, ol)
        self.say("Setting the value opens a scope. Whatever runs inside sees it.")
        self.show(i, il)
        self.say("A scope can open inside another, for a step of its own.")
        self.hide(i, il)
        back = mono("current = trace A again", 16, YELLOW).move_to([0, 0.3, 0])
        self.show(back)
        self.win("When a scope ends, it puts back what was there BEFORE. Not 'nothing': the previous value.")

        self.recap([
            "Use a value that belongs to the flow of async work, not a shared variable.",
            "Begin: remember the old value, set the new one.",
            "End: put the old value back.",
            "A log line reads the current value and writes the ids in front.",
        ])


class M29E7(Deep):
    title = "29 · Exercise 7 · Running is not working"
    goal = "Windows shows the service as 'Running'. It has not delivered an order for six hours."
    parts = ["What Windows knows", "Ask every dependency", "Three states", "Remember"]

    def deps(self, colors=(GREEN, GREEN, GREEN), subs=("ok", "ok", "ok"), y=0.5):
        names = ["SQL Server", "buffer", "ERP"]
        return [row_box(n, s, c, w=3.2).move_to([-4.2 + 4.2 * i, y, 0]) for i, (n, s, c) in enumerate(zip(names, subs, colors))]

    def story(self):
        self.part()
        s = row_box("PlantWorker", "Status: Running", GREEN, w=4.4).move_to([0, 1.2, 0])
        self.show(s)
        self.say("Windows knows one thing about a service: the process exists.")
        e = mono("every 5 s:  ERROR  cannot reach erp.plant1.example", 16, RED).move_to([0, -0.3, 0])
        self.show(e)
        self.warn("Inside, every round fails. The loop survives, as it should. And so nobody is told.")
        self.win("The service must be able to answer a better question: can you do your job right now?")

        self.part()
        svc = box("health check", TEAL, w=3.0, h=0.8, size=17).move_to([0, 1.45, 0])
        d = self.deps(y=-0.4)
        self.show(svc, *d)
        for x in d:
            self.travel(token("ok?", YELLOW, 12), svc.get_bottom(), x.get_top(), t=0.25, fade=True)
        self.say("It asks each thing it depends on. All of them at the same time, so the slowest sets the duration.")
        d2 = self.deps((GREEN, GREEN, RED), ("ok", "ok", "throws: timeout"), y=-0.4)
        swap(self, d[2], d2[2], t=0.3)
        self.warn("A check that throws is not a failure of the health check. It IS an answer: unhealthy.")
        self.win("So every check is wrapped: whatever happens inside, one entry comes out, and the others still run.")

        self.part()
        d = self.deps((GREEN, YELLOW, GREEN), ("Healthy", "Degraded: 8,120 waiting", "Healthy"))
        self.show(*d)
        self.say("Between fine and broken there is a third state: working, but look at me. Degraded.")
        o = mono("overall: Degraded     ->  HTTP 200, and a warning", 16, YELLOW).move_to([0, -0.8, 0])
        self.show(o)
        self.say("The overall status is the worst single answer.")
        d2 = self.deps((GREEN, YELLOW, RED), ("Healthy", "Degraded: 8,120 waiting", "Unhealthy: timeout"))
        swap(self, d[2], d2[2], t=0.3)
        o2 = mono("overall: Unhealthy    ->  HTTP 503, and an alarm", 16, RED).move_to([0, -0.8, 0])
        swap(self, o, o2, t=0.3)
        self.win("Monitoring reads one status code. A person reads the list and knows where to look.")

        self.recap([
            "One check: its result, or Unhealthy with the error message. Never an exception.",
            "All checks at once. Entries in the order of the checks.",
            "Overall: the worst of them. Nothing to check: Healthy.",
            "Unhealthy answers 503. Healthy and Degraded answer 200.",
        ])
