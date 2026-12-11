from lib import *


class M17E1(Deep):
    title = "17 · Exercise · EnumNamesGenerator"
    goal = "Write code that runs inside the compiler and writes more code."
    parts = ["Run time or build time?", "A plug-in for the compiler", "Why 'incremental'", "Remember"]

    def story(self):
        self.part()
        q = mono("Color.Red  →  \"Red\"", 24, FG).move_to([0, 1.2, 0])
        self.show(q)
        self.say("A tiny question: what is the NAME of this enum value, as text?")
        slow = box("at run time", RED, w=4.6, h=1.5, size=18, sub="look the name up by reflection\nevery single call").move_to([-3.4, -0.9, 0])
        fast = box("at build time", GREEN, w=4.6, h=1.5, size=18, sub="write the answers down once\nas ordinary code").move_to([3.4, -0.9, 0])
        self.show(slow)
        self.say("The built-in way inspects the type while the program runs. Flexible, but slow, and it allocates.")
        self.show(fast)
        self.say("The names are all known when the program is compiled. So the lookup could be done THEN.")
        self.say("Somebody would have to write that boring code for every enum. Or something.", color=YELLOW)

        self.part()
        srcs = box("your source files", BLUE, w=3.2, size=17, sub="[EnumNames] enum Color").move_to([-5.0, 0.9, 0])
        comp = box("the compiler", PURPLE, w=3.0, h=2.6, size=18).move_to([0, 0.0, 0])
        gen = box("your generator", YELLOW, w=2.4, h=0.8, size=15).move_to([0, -0.7, 0])
        out = box("your program", GREEN, w=2.8, size=17).move_to([5.0, 0.0, 0])
        extra = box("generated file", YELLOW, w=3.2, size=17, sub="ColorExtensions").move_to([-5.0, -1.3, 0])
        self.show(srcs, comp, out, arrow(srcs.get_right(), comp.get_left() + UP * 0.6), arrow(comp, out))
        self.say("Normally the compiler turns your source files into a program.")
        self.show(gen)
        self.say("A source generator is a plug-in that runs INSIDE the compiler while it works.")
        self.travel(token("enum Color { Red, Green }", BLUE, 11), comp.get_center() + UP * 0.7, gen, t=0.5)
        self.say("It is shown your code (here: every enum carrying a marker attribute)...")
        self.play(FadeIn(extra), FadeIn(arrow(gen.get_left(), extra.get_right(), YELLOW)), run_time=0.4)
        self.say("...and answers with additional source text, which is compiled along with the rest.")
        self.win("The result is ordinary, fast code. No reflection, nothing to look up at run time.")

        self.part()
        key = label("the generator runs on (nearly) every keystroke in the editor", 17, ORANGE).move_to([0, 1.55, 0])
        self.show(key)
        steps, arrows = chain(["find marked enums", "extract a small model", "write the text"], color=[BLUE, PURPLE, GREEN], w=3.4, buff=0.7, size=16,
                              subs=["compiler does the search", "namespace, name, members", "only if the model changed"])
        VGroup(steps, arrows).move_to([0, 0.1, 0])
        self.show(steps, arrows)
        self.say("If it redid everything on each keystroke, the editor would crawl. So the work is a pipeline.")
        same = mono('model: ("App", "Color", "Red,Green")   same as before', 16, YELLOW).move_to([0, -1.5, 0])
        self.show(same, t=0.3)
        self.say("You type in some OTHER file. The model for Color comes out equal to last time...")
        self.play(steps[2].rect.animate.set_stroke(BORDER).set_fill(BORDER, opacity=0.1), run_time=0.3)
        self.win("...so the last step is skipped and the cached output is reused.")
        self.say("For that comparison to work, the model must be plain values that compare by content.", color=YELLOW)

        self.recap([
            "Work that depends only on the code itself can move from run time to build time.",
            "A source generator reads your code and ADDS code. It cannot change what you wrote.",
            "Generated code is fast, checked by the compiler, and visible in the IDE.",
            "Incremental: a pipeline whose steps re-run only when their input changed.",
            "Keep the model between steps small and comparable by value.",
        ])
