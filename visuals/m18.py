from lib import *


class M18E1(Ex):
    title = "18 · Exercise 1 · WorkItem"
    goal = "An object that refuses to get into an invalid state, and notes what happened."

    def story(self):
        wi = box("WorkItem", BLUE, w=4.2, h=1.5, size=20, sub="only its own methods change it").move_to([-3.6, 0.7, 0])
        self.show(wi)
        ev = label("Events", 15, DIM).move_to([3.6, 1.75, 0])
        self.show(ev)
        c1 = token('AssignTo("ada")', GREEN, 14).move_to([-3.6, -0.9, 0])
        self.play(FadeIn(c1, shift=UP * 0.3), run_time=0.3)
        e1 = box("WorkItemAssigned", GREEN, w=3.4, h=0.6, size=15).move_to([3.6, 1.15, 0])
        self.play(FadeIn(e1, shift=RIGHT * 0.3), FadeOut(c1), run_time=0.4)
        self.say("A valid change updates the state AND records a domain event.")
        c2 = token('AssignTo("ada") again', YELLOW, 14).move_to([-3.6, -0.9, 0])
        self.play(FadeIn(c2, shift=UP * 0.3), run_time=0.3)
        self.say("Same assignee: nothing changes, so no event.", wait=1.0)
        self.play(FadeOut(c2), run_time=0.2)
        c3 = token("Complete(now)", GREEN, 14).move_to([-3.6, -0.9, 0])
        self.play(FadeIn(c3, shift=UP * 0.3), run_time=0.3)
        e2 = box("WorkItemCompleted", GREEN, w=3.4, h=0.6, size=15).move_to([3.6, 0.4, 0])
        self.play(FadeIn(e2, shift=RIGHT * 0.3), FadeOut(c3), run_time=0.4)
        c4 = token('AssignTo("bob") after completion', RED, 14).move_to([-3.6, -0.9, 0])
        self.play(FadeIn(c4, shift=UP * 0.3), run_time=0.3)
        self.flash(wi, RED)
        self.warn("Against the rules: throw DomainException. The object stays valid.", wait=1.3)
        self.play(FadeOut(c4), run_time=0.2)
        self.win("Rules live inside the object, so no caller can forget them.")


class M18E2(Deep):
    title = "18 · Exercise 2 · Dispatcher.Send"
    goal = "Send a request object; the dispatcher finds its handler and wraps it in behaviors."
    parts = ["Before: everything knows everything", "The idea: a post office", "Behaviors: layers around the handler", "Building the layers", "Remember"]

    def story(self):
        self.part()
        eps = VGroup(*[box(n, BLUE, w=2.6, h=0.6, size=14) for n in ["POST /items", "PUT /items/7", "GET /reports"]]).arrange(DOWN, buff=0.3).move_to([-4.6, 0.0, 0])
        svcs = VGroup(*[box(n, ORANGE, w=2.8, h=0.6, size=14) for n in ["ItemService", "Validator", "Logger", "ReportService"]]).arrange(DOWN, buff=0.22).move_to([4.2, 0.0, 0])
        self.show(eps, svcs)
        pairs = [(0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2), (2, 3), (2, 2)]
        self.play(LaggedStart(*[FadeIn(arrow(eps[a].get_right(), svcs[b].get_left(), DIM)) for a, b in pairs], lag_ratio=0.1), run_time=1.4)
        self.say("Each endpoint calls the classes it needs directly, and repeats the same chores around them.")
        self.warn("Validate, log, call, handle errors... copied into every endpoint. One will forget a step.")

        self.part()
        ep = box("endpoint", BLUE, w=2.2, size=17).move_to([-5.2, 0.3, 0])
        disp = box("dispatcher", PURPLE, w=2.6, h=1.6, size=18, sub="the post office").move_to([0, 0.3, 0])
        hs = VGroup(*[box(n, GREEN, w=3.2, h=0.6, size=13) for n in ["handles CreateItem", "handles RenameItem", "handles GetReport"]]).arrange(DOWN, buff=0.22).move_to([4.8, 0.3, 0])
        self.show(ep, disp, hs)
        self.say("Instead: describe WHAT should happen as a small message object, a request.")
        t = token("CreateItem", YELLOW, 12)
        self.travel(t, ep, disp, t=0.5, fade=False)
        self.say("The endpoint hands it to a dispatcher. It does not know who will deal with it.")
        self.play(t.animate.move_to(hs[0]), run_time=0.5)
        self.flash(hs[0], GREEN)
        self.play(FadeOut(t), run_time=0.2)
        self.say("The dispatcher looks at the TYPE of the message and finds the one handler registered for it.")
        self.win("Sender and handler are decoupled. Each use case lives in its own small class.")

        self.part()
        rings = [("logging", YELLOW, 9.4, 3.3), ("validation", ORANGE, 6.6, 2.3), ("handler", GREEN, 3.6, 1.3)]
        shapes = VGroup()
        for name, col, w, h in rings:
            r = RoundedRectangle(corner_radius=0.16, width=w, height=h, stroke_color=col, stroke_width=2.5, fill_color=col, fill_opacity=0.08).move_to([0, -0.4, 0])
            l = label(name, 15, col).move_to([-w / 2 + 0.25 + 0.11 * len(name), -0.4 + h / 2 - 0.25, 0]) if name != "handler" else label(name, 17, col).move_to([0, -0.4, 0])
            shapes.add(VGroup(r, l))
        self.show(shapes[2])
        self.say("The chores go around the handler as layers, called behaviors.")
        self.show(shapes[1])
        self.show(shapes[0])
        t = token("request", YELLOW, 12)
        self.travel(t, [-6.2, -0.4, 0], [-4.0, -0.4, 0], [-2.55, -0.4, 0], [-1.0, -0.4, 0], t=0.5, fade=False)
        self.say("A request passes inward through every layer. Each may inspect it, or stop it.")
        self.play(FadeOut(t), run_time=0.2)
        self.travel(token("response", GREEN, 12), [1.0, -0.4, 0], [2.55, -0.4, 0], [4.0, -0.4, 0], [6.2, -0.4, 0], t=0.5)
        self.win("The response passes back out the same way. Written once, applied to every request.")

        self.part()
        core = box("handler", GREEN, w=2.2, size=17).move_to([0, 0.4, 0])
        self.show(core)
        self.say("How are the layers built? Start with the innermost thing: 'call the handler'.")
        v = RoundedRectangle(corner_radius=0.16, width=4.6, height=1.7, stroke_color=ORANGE, stroke_width=2.5).move_to(core)
        vl = label("validation(  …  )", 15, ORANGE).next_to(v, DOWN, buff=0.1)
        self.show(v, vl, t=0.4)
        self.say("Wrap it: 'run validation, and inside it, the previous step'.")
        g = RoundedRectangle(corner_radius=0.16, width=7.2, height=2.5, stroke_color=YELLOW, stroke_width=2.5).move_to(core)
        gl = label("logging(  …  )", 15, YELLOW).next_to(g, DOWN, buff=0.1)
        self.play(FadeOut(vl), FadeIn(g), FadeIn(gl), run_time=0.4)
        self.say("Wrap again. Going through the behaviors BACKWARDS makes the first one end up outermost.")
        self.win("The result is one function. Calling it runs logging, then validation, then the handler.")

        self.recap([
            "A request object says what should happen. A handler says how.",
            "The dispatcher connects them by type, so senders do not know handlers.",
            "Behaviors wrap every handler: validation, logging, transactions.",
            "It is the middleware idea again, for application logic instead of HTTP.",
            "Worth it when there are many use cases. For three endpoints it is overkill.",
        ])


class M18E3(Ex):
    title = "18 · Exercise 3 · ValidationBehavior"
    goal = "Check every request in one place, before any handler runs."

    def story(self):
        boxes, arrs = chain(["request", "ValidationBehavior", "handler"], [YELLOW, PURPLE, GREEN], w=3.0, buff=0.8, size=16)
        VGroup(boxes, arrs).move_to([0, 1.1, 0])
        self.show(boxes, arrs)
        v = VGroup(box("validator 1", BORDER, w=2.2, h=0.55, size=14), box("validator 2", BORDER, w=2.2, h=0.55, size=14)).arrange(RIGHT, buff=0.3).next_to(boxes[1], DOWN, buff=0.5)
        self.show(v)
        self.say("Run ALL validators for this request type and collect every error message.")
        ok = token("no errors", GREEN, 14).move_to(boxes[1])
        self.play(FadeIn(ok), run_time=0.2); self.play(ok.animate.move_to(boxes[2]), run_time=0.5); self.play(FadeOut(ok), run_time=0.2)
        self.say("No errors: call next(), which continues to the handler.", wait=1.1)
        errs = mono('["Title is required."]', 16, RED).move_to([0, -1.5, 0])
        self.show(errs)
        self.flash(boxes[1], RED)
        self.play(boxes[2].animate.set_opacity(0.25), arrs[1].animate.set_opacity(0.2), run_time=0.3)
        self.warn("Any error: throw ValidationException with all of them. next() is never called.", wait=1.4)
        self.win("Handlers can now assume their input is valid. One rule, enforced everywhere.")


class M18E4(Ex):
    title = "18 · Exercise 4 · CreateWorkItem"
    goal = "Keep everything for one feature together: the request, its rules, its code."

    def story(self):
        outer = RoundedRectangle(corner_radius=0.2, width=9.6, height=2.5, stroke_color=BLUE, stroke_width=2.5, fill_color=BLUE, fill_opacity=0.05).move_to([0, 0.5, 0])
        ot = mono("static class CreateWorkItem", 16, BLUE).move_to(outer.get_top() + DOWN * 0.28)
        c = box("Command", YELLOW, w=2.7, h=1.2, size=17, sub="Title, Assignee?").move_to([-3.2, 0.25, 0])
        v = box("Validator", PURPLE, w=2.7, h=1.2, size=17, sub="required, max 100").move_to([0, 0.25, 0])
        h = box("Handler", GREEN, w=2.7, h=1.2, size=17, sub="create, assign, save").move_to([3.2, 0.25, 0])
        self.show(outer, ot)
        self.play(LaggedStart(FadeIn(c), FadeIn(v), FadeIn(h), lag_ratio=0.4), run_time=1.0)
        self.say("A vertical slice: one use case, top to bottom, in one place.")
        self.flash(c, YELLOW); self.say("Command: a record with the data needed. It is an IRequest<Guid>.", wait=1.0)
        self.flash(v, PURPLE); self.say("Validator: yields \"Title is required.\" or \"Title is too long.\"", wait=1.0)
        self.flash(h, GREEN)
        self.say("Handler: new WorkItem, AssignTo if an assignee was given, repository.Add, return the id.")
        self.win("To change this feature you open one file. To delete it you delete one file.")


class M18E5(Ex):
    title = "18 · Exercise 5 · AddWorkItems"
    goal = "One method that registers every piece, checked when the app starts."

    def story(self):
        code = CodeBlock("""
services.AddSingleton<IWorkItemRepository, InMemoryWorkItemRepository>();
services.AddScoped<Dispatcher>();
services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
services.AddScoped<IRequestHandler<CreateWorkItem.Command, Guid>, CreateWorkItem.Handler>();
services.AddScoped<IValidator<CreateWorkItem.Command>, CreateWorkItem.Validator>();""", size=12).move_to([0, 0.9, 0])
        self.show(code)
        self.say("The composition root: the ONE place that knows which class implements which interface.")
        self.focus(code, 2)
        self.say("Open generic: IPipelineBehavior<,> with empty brackets covers every request type at once.", color=ORANGE)
        self.focus(code, 3, 4, color=GREEN)
        self.say("Handler and validator are registered behind their interfaces, so the dispatcher can find them.")
        chk = mono("ValidateOnBuild = true", 20, YELLOW).move_to([0, -1.2, 0])
        self.show(chk)
        self.win("A missing registration then fails at startup, not at 3 a.m. on the first request.")
