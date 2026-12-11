from lib import *


class M09E1(Ex):
    title = "09 · Exercise 1 · MapTodos"
    goal = "Four endpoints. Each maps an HTTP verb + path to a result with a status code."

    def story(self):
        rows = [("GET", "/todos", "200 OK  + list", GREEN), ("GET", "/todos/7", "200 OK  or  404 Not Found", GREEN),
                ("POST", "/todos", "201 Created  or  400 Bad Request", YELLOW), ("DELETE", "/todos/7", "204 No Content  or  404", RED)]
        g = VGroup()
        for i, (verb, path, res, c) in enumerate(rows):
            y = 1.3 - i * 0.8
            v = box(verb, c, w=1.5, size=18, font=MONO).move_to([-5.0, y, 0])
            p = mono(path, 20).move_to([-2.6, y, 0])
            r = label(res, 18, FG).move_to([2.6, y, 0])
            g.add(VGroup(v, p, arrow([-1.3, y, 0], [-0.2, y, 0]), r))
        for r in g: self.show(r, t=0.45)
        self.say("The verb says what to do. The path says to what. The status code says how it went.")
        self.flash(g[2], YELLOW)
        self.say("POST with a blank title → 400 with a problem listing the bad field: \"title\".")
        self.say("POST that works → 201 plus a Location header pointing at the new todo.", color=ORANGE)
        self.win("MapGroup(\"/todos\") lets the four share the prefix.")


class M09E2(Deep):
    title = "09 · Exercise 2 · RequestIdMiddleware"
    goal = "Middleware wraps every request: code before the endpoint, and code after."
    parts = ["A pipeline of layers", "In, then back out", "The header problem", "Remember"]

    def story(self):
        self.part()
        client = box("client", BLUE, w=1.6, size=17).move_to([-5.8, 0.0, 0])
        layers = VGroup(*[box(n, c, w=2.0, h=2.2, size=15) for n, c in [("request id", YELLOW), ("errors", RED), ("auth", PURPLE)]]).arrange(RIGHT, buff=0.35).move_to([-0.6, 0.0, 0])
        ep = box("endpoint", GREEN, w=1.9, size=17, sub="your code").move_to([5.4, 0.0, 0])
        self.show(client, layers, ep)
        self.say("Every request passes through a row of small components before it reaches your code.")
        self.say("Each one does a single job for ALL endpoints: ids, error handling, authentication...")
        self.travel(token("GET /todos", YELLOW, 12), client, layers[0], layers[1], layers[2], ep, t=0.45)
        self.say("They are called middleware, and their order is the order you add them in.", color=YELLOW)

        self.part()
        client = box("client", BLUE, w=1.6, size=17).move_to([-5.8, 0.2, 0])
        mw = box("request id\nmiddleware", YELLOW, w=3.0, h=2.6, size=17).move_to([-1.2, 0.2, 0])
        rest = box("the rest of\nthe pipeline", GREEN, w=2.8, h=1.6, size=17).move_to([4.4, 0.2, 0])
        self.show(client, mw, rest)
        before = label("BEFORE: read or create the id", 14, FG).move_to([-1.2, 1.85, 0])
        after = label("AFTER: the response passes back through", 14, FG).move_to([-1.2, -1.45, 0])
        t = token("request", YELLOW, 12)
        self.travel(t, client.get_center() + UP * 0.6, mw.get_center() + UP * 0.8, t=0.5, fade=False)
        self.show(before, t=0.3)
        self.say("A middleware is handed the request AND a function called 'next': the rest of the pipeline.")
        self.play(t.animate.move_to(rest.get_center() + UP * 0.58), run_time=0.5)
        self.say("It does its work, then calls next and waits. It may also decide NOT to call next.")
        self.play(FadeOut(t), run_time=0.2)
        r = token("response", GREEN, 12)
        self.travel(r, rest.get_center() + DOWN * 0.58, mw.get_center() + DOWN * 0.8, t=0.5, fade=False)
        self.show(after, t=0.3)
        self.say("When next returns, the response is on its way back, and the middleware gets a second turn.")
        self.play(r.animate.move_to(client.get_center() + DOWN * 0.5), run_time=0.5)
        self.win("One component, two chances to act: on the way in and on the way out.")

        self.part()
        ln = Lanes(["middleware", "endpoint", "response"], total=10, x0=-3.2, x1=6.2, top=1.1, gap=0.95, size=16)
        self.show(ln)
        self.grow(ln.bar(0, 0.3, 2.0, "pick the id", YELLOW, 13), t=0.4)
        self.grow(ln.bar(1, 2.0, 6.0, "runs", GREEN, 13), t=0.4)
        hd = ln.bar(2, 4.0, 4.9, "headers", BLUE, 12)
        bd = ln.bar(2, 4.9, 6.0, "body", BLUE, 12)
        self.grow(hd, t=0.3)
        self.grow(bd, t=0.3)
        self.say("A response is sent in order: first the headers, then the body. Sent means gone.")
        late = ln.bar(0, 6.0, 8.0, "add header now?", RED, 13)
        self.grow(late, t=0.4)
        self.warn("After next returns, the headers may already have left. Adding one now is too late.")
        self.hide(late)
        hook = ln.mark(4.0, "callback: 'just before headers are sent'", GREEN, 14)
        self.show(hook, t=0.3)
        self.win("So, on the way IN, register a callback for that exact moment. It adds the header in time.")

        self.recap([
            "Middleware = one job, applied to every request, in a fixed order.",
            "Each middleware wraps everything that comes after it.",
            "Before 'next': inspect or change the request. After: the response.",
            "Not calling 'next' ends the request early (a short circuit).",
            "Response headers must be set before the first byte of the body is sent.",
        ])


class M09E3(Ex):
    title = "09 · Exercise 3 · ApiKeyFilter"
    goal = "An endpoint filter guards a group of endpoints, like a doorman."

    def story(self):
        f = box("ApiKeyFilter", YELLOW, w=3.9, size=20, sub="X-Api-Key == Admin:ApiKey ?").move_to([-0.6, 0.6, 0])
        e = box("GET /admin/stats", GREEN, w=3.2, size=18, font=MONO).move_to([4.2, 0.6, 0])
        self.show(f, e, arrow(f, e), arrow([-5.6, 0.6, 0], f.get_left()))
        self.travel(token("key: wrong", RED), [-5.6, 0.6, 0], f, t=0.6)
        no = label("401 Unauthorized", 20, RED).next_to(f, DOWN, buff=0.3)
        self.show(no)
        self.say("Wrong or missing key: answer 401 and never call the endpoint.")
        self.hide(no)
        self.travel(token("key: s3cret", GREEN), [-5.6, 0.6, 0], f, e, t=0.6)
        ok = label('200 OK  { "count": 3 }', 20, GREEN).next_to(e, DOWN, buff=0.3)
        self.show(ok)
        self.say("Right key: call next(context) and return whatever the endpoint returns.")
        self.win("No key configured at all? That must also be 401, never \"open to everyone\".")


class M09E4(Ex):
    title = "09 · Exercise 4 · DuplicateTitleHandler"
    goal = "Turn one known exception into a helpful HTTP answer, in one place."

    def story(self):
        ex1 = box("DuplicateTitleException", ORANGE, w=4.4, size=18).move_to([-3.8, 1.0, 0])
        ex2 = box("any other exception", RED, w=4.4, size=18).move_to([-3.8, -0.5, 0])
        h = box("DuplicateTitleHandler", BLUE, w=3.8, size=18, sub="TryHandleAsync").move_to([1.2, 0.25, 0])
        self.show(ex1, ex2, h, arrow(ex1.get_right(), h.get_left()), arrow(ex2.get_right(), h.get_left()))
        r1 = VGroup(label("409 Conflict", 20, ORANGE), label('title: "Duplicate title"', 16), label("detail: the exception message", 16), label("return true  (handled)", 16, GREEN)).arrange(DOWN, buff=0.1, aligned_edge=LEFT).move_to([5.0, 1.1, 0])
        r2 = VGroup(label("return false", 18, RED), label("→ default handler: 500", 16, DIM)).arrange(DOWN, buff=0.1, aligned_edge=LEFT).move_to([5.0, -0.9, 0])
        self.flash(ex1, ORANGE); self.show(r1)
        self.say("A duplicate is the caller's mistake, so answer 409 with a clear problem document.")
        self.flash(ex2, RED); self.show(r2)
        self.say("Anything else is not yours to handle here: return false and let it become a 500.")
        self.win("Endpoints stay clean. They just throw; the mapping to HTTP lives in the handler.")


class M09E5(Ex):
    title = "09 · Exercise 5 · TodoApp"
    goal = "Compose the app: register services, then build the pipeline in the right order."

    def story(self):
        code = CodeBlock("""
// services
services.AddSingleton<ITodoStore, InMemoryTodoStore>();
services.AddProblemDetails();
services.AddExceptionHandler<DuplicateTitleHandler>();

// pipeline: order is behaviour
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.MapTodos();
app.MapAdmin();""", size=15).move_to([-2.6, -0.4, 0])
        self.show(code)
        self.focus(code, 1, 3)
        self.say("First tell the container what exists.")
        layers = ["RequestId", "ExceptionHandler", "endpoints"]
        cols = [YELLOW, BLUE, GREEN]
        rings = VGroup()
        for i, (n, c) in enumerate(zip(layers, cols)):
            r = RoundedRectangle(corner_radius=0.2, width=3.9 - i * 1.0, height=2.7 - i * 0.8, stroke_color=c, stroke_width=2.5, fill_color=c, fill_opacity=0.07).move_to([4.5, -0.3, 0])
            t = label(n, 14, c).move_to(r.get_top() + DOWN * 0.2)
            rings.add(VGroup(r, t))
        self.focus(code, 6, 9)
        for r in rings: self.show(r, t=0.4)
        self.say("Each Use... wraps everything registered after it, like layers of an onion.")
        self.win("RequestId is outermost, so even error responses pass back through it.")
