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


def levels(text, colors=None, size=16, w=1.9):
    """A topic or a filter drawn as one box per level."""
    parts = text.split("/")
    colors = colors or [BLUE] * len(parts)
    g = VGroup(*[box(p, c, w=w, h=0.62, size=size, font=MONO) for p, c in zip(parts, colors)]).arrange(RIGHT, buff=0.14)
    return g


def hexes(values, color=BLUE, size=20, w=1.05):
    return VGroup(*[box(v, color, w=w, h=0.78, size=size, font=MONO) for v in values]).arrange(RIGHT, buff=0.1)


class M28E1(Deep):
    title = "28 · Exercise 1 · Who gets this message"
    goal = "A device publishes on a topic. A subscriber gives a filter. Does the message go to them?"
    parts = ["Topics are paths", "One level: +", "The rest: #", "Remember"]

    def story(self):
        self.part()
        dev = box("press 7", BLUE, w=2.0, h=0.8, size=16).move_to([-5.2, 1.0, 0])
        br = box("broker", TEAL, w=2.0, h=0.8, size=16).move_to([0, 1.0, 0])
        s1 = box("dashboard", GREEN, w=2.2, h=0.7, size=15).move_to([5.0, 1.7, 0])
        s2 = box("alarm pager", GREEN, w=2.2, h=0.7, size=15).move_to([5.0, 0.3, 0])
        self.show(dev, br, s1, s2)
        t = mono("plant1/line3/press7/temperature", 16, YELLOW).move_to([0, -0.5, 0])
        self.travel(token("81.5", YELLOW, 13), dev.get_right(), br.get_left(), t=0.6)
        self.show(t)
        self.say("A device publishes a value under a name: the topic. It is written like a path, with slashes.")
        self.say("The device does not know who listens. The broker decides, by comparing the topic with each subscriber's filter.")
        self.win("Split both at the slashes, and compare them level by level.")

        self.part()
        fl = label("filter", 15, DIM).move_to([-6.0, 1.4, 0])
        tl = label("topic", 15, DIM).move_to([-6.0, 0.3, 0])
        f = levels("plant1/+/press7/temperature", [BLUE, YELLOW, BLUE, BLUE]).move_to([0.6, 1.4, 0])
        t = levels("plant1/line3/press7/temperature").move_to([0.6, 0.3, 0])
        self.show(fl, tl, f, t)
        self.say("A plus sign in the filter stands for exactly one level, whatever it says.")
        for i in range(4):
            self.flash(VGroup(f[i], t[i]), GREEN, t=0.25)
        self.win("Every level agrees, and both have four levels: a match. Line 3 or line 9, this subscriber gets both.")
        t2 = levels("plant1/line3/oven/press7/temperature", w=1.7).move_to([0.6, 0.3, 0])
        swap(self, t, t2)
        self.recolor(t[2], RED)
        self.warn("One level means one. Five levels against four is no match, plus sign or not.")

        self.part()
        fl = label("filter", 15, DIM).move_to([-6.0, 1.4, 0])
        tl = label("topic", 15, DIM).move_to([-6.0, 0.3, 0])
        f = levels("plant1/line3/#", [BLUE, BLUE, YELLOW]).move_to([-1.75, 1.4, 0])
        t = levels("plant1/line3/press7/temperature").move_to([0.3, 0.3, 0])
        f.align_to(t, LEFT)
        self.show(fl, tl, f, t)
        self.say("A hash sign stands for everything from here on, however many levels follow.")
        self.flash(VGroup(f[0], t[0]), GREEN, t=0.25)
        self.flash(VGroup(f[1], t[1]), GREEN, t=0.25)
        self.flash(VGroup(f[2], t[2], t[3]), GREEN, t=0.4)
        self.win("Everything of line 3: one filter for a whole dashboard.")
        self.hide(t[2], t[3])
        self.say("It also matches nothing at all: the hash includes the level above it.")
        self.warn("The hash is only allowed at the very end. And topics are case-sensitive: Line3 is not line3.")

        self.recap([
            "Split filter and topic at the slashes. Compare level by level.",
            "+ matches exactly one level.",
            "# matches all the rest, including none. Only as the last level.",
            "No wildcard left: the number of levels must be equal.",
        ])


class M28E2(Deep):
    title = "28 · Exercise 2 · Eight bytes on a serial line"
    goal = "Ask a device for the value of register 100. In its language, that is eight bytes."
    parts = ["No names, only numbers", "Two bytes per number", "The checksum", "Remember"]

    def story(self):
        self.part()
        pc = box("edge PC", BLUE, w=2.2, h=0.8, size=16).move_to([-4.6, 1.0, 0])
        dev = row_box("device 1", "register 100 = ?", TEAL, w=3.6).move_to([3.8, 1.0, 0])
        wire = Line(pc.get_right(), dev.get_left(), color=DIM)
        self.show(pc, dev, wire)
        self.say("A Modbus device is a list of numbered 16-bit values, called registers. No names, no units.")
        self.say("The manual says: register 100 is the oil temperature. To read it, you send a request.")
        q = mono("who?  what?  from where?  how many?  + checksum", 16, YELLOW).move_to([0, -0.6, 0])
        self.show(q)
        self.win("The request answers four questions, and ends with a checksum.")

        self.part()
        names = ["unit", "function", "start", "count", "CRC"]
        frame = hexes(["01", "03", "00", "64", "00", "02", "??", "??"]).move_to([0, 0.9, 0])
        self.show(frame)
        l1 = label("unit 1", 14, DIM).next_to(frame[0], UP, buff=0.2)
        l2 = label("read", 14, DIM).next_to(frame[1], UP, buff=0.2)
        l3 = label("from 100", 14, DIM).next_to(VGroup(frame[2], frame[3]), UP, buff=0.2)
        l4 = label("count 2", 14, DIM).next_to(VGroup(frame[4], frame[5]), UP, buff=0.2)
        self.show(l1, l2, l3, l4)
        self.say("Device 1. Function 3 means: read holding registers. Then the start address and the count.")
        n = mono("100  =  0x0064  =  high byte 00, low byte 64", 16, YELLOW).move_to([0, -0.5, 0])
        self.show(n)
        self.flash(VGroup(frame[2], frame[3]), YELLOW)
        self.say("A number up to 65,535 needs two bytes. Modbus sends the high byte first.")
        self.warn("Your PC stores numbers the other way round, low byte first. So you place each byte by hand.")

        self.part()
        frame = hexes(["01", "03", "00", "64", "00", "02", "??", "??"]).move_to([0, 1.1, 0])
        self.show(frame)
        self.say("A serial line in a factory picks up noise. A bit can flip on the way.")
        brace = Line(frame[0].get_corner(DL) + DOWN * 0.15, frame[5].get_corner(DR) + DOWN * 0.15, color=YELLOW)
        bl = label("the CRC is calculated from these six bytes", 15, YELLOW).next_to(brace, DOWN, buff=0.15)
        self.show(brace, bl)
        self.say("So the sender runs the six bytes through a fixed recipe of shifts and XORs. Out comes a 16-bit number.")
        swap(self, frame[6], box("85", GREEN, w=1.05, h=0.78, size=20, font=MONO), t=0.3)
        swap(self, frame[7], box("D4", GREEN, w=1.05, h=0.78, size=20, font=MONO), t=0.3)
        self.say("The device does the same recipe on what it received. A different result: it ignores the frame.")
        self.warn("The one exception to the byte order: the CRC goes on the wire LOW byte first.")
        self.win("A wrong checksum gets no error message. The device just stays silent.")

        self.recap([
            "Unit, function 3, start address, count, CRC: eight bytes.",
            "Addresses and counts: high byte first.",
            "The CRC covers the first six bytes, and is sent low byte first.",
            "Build every byte with shifts and masks. Trust no default byte order.",
        ])


class M28E3(Deep):
    title = "28 · Exercise 3 · What the device answered"
    goal = "Bytes come back. Are they an answer, a refusal, or garbage? And which number do they mean?"
    parts = ["A normal answer", "The device says no", "Two registers, one number", "Remember"]

    def story(self):
        self.part()
        frame = hexes(["03", "04", "42", "A3", "00", "00"]).move_to([0, 1.1, 0])
        self.show(frame)
        l1 = label("code", 14, DIM).next_to(frame[0], UP, buff=0.2)
        l2 = label("4 bytes", 14, DIM).next_to(frame[1], UP, buff=0.2)
        l3 = label("register 1", 14, DIM).next_to(VGroup(frame[2], frame[3]), UP, buff=0.2)
        l4 = label("register 2", 14, DIM).next_to(VGroup(frame[4], frame[5]), UP, buff=0.2)
        self.show(l1, l2, l3, l4)
        self.say("A normal answer repeats the function code, says how many data bytes follow, and then carries them.")
        n = mono("42 A3  ->  0x42A3  =  17059        00 00  ->  0", 16, YELLOW).move_to([0, -0.4, 0])
        self.show(n)
        self.say("Each register is two bytes, high byte first: shift the first one up, put the second beside it.")
        self.warn("Check before you read: is the size what you asked for? A frame cut off on the wire must not crash your code.")

        self.part()
        frame = hexes(["83", "02"], RED).move_to([0, 1.1, 0])
        self.show(frame)
        l1 = label("function 3 with the top bit set", 14, DIM).next_to(frame, UP, buff=0.2)
        self.show(l1)
        n = mono("0x03 + 0x80 = 0x83        code 2 = illegal data address", 16, YELLOW).move_to([0, -0.2, 0])
        self.show(n)
        self.say("A device can refuse. It answers with the function code plus 0x80, and one byte that says why.")
        self.warn("Code 2: there is no such register. Your register list is wrong. Asking again will never help.")
        self.win("So there are two different failures: the device said no, or the bytes make no sense. Keep them apart.")

        self.part()
        a = box("42A3", BLUE, w=1.6, h=0.7, size=18, font=MONO).move_to([-3.2, 1.2, 0])
        b = box("0000", BLUE, w=1.6, h=0.7, size=18, font=MONO).move_to([-1.4, 1.2, 0])
        self.show(a, b)
        self.say("A register holds 16 bits. A temperature with decimals needs 32. So it is spread over two registers.")
        r1 = mono("42A3 0000   read as a float  =  81.5", 17, GREEN).move_to([1.4, 0.1, 0])
        self.show(r1)
        self.say("Put the two together into 32 bits, and read those bits as a floating point number.")
        r2 = mono("0000 42A3   read as a float  =  0.0000000000...024", 17, RED).move_to([1.9, -0.6, 0])
        self.show(r2)
        self.warn("Which register comes first? Vendors disagree. The wrong order gives no error, only a wrong number.")
        self.win("Take the order from the manual, and check it once against a value you can see on the machine.")

        self.recap([
            "Too short, wrong function, wrong size: not an answer. Refuse it.",
            "Function + 0x80: the device refused. The next byte says why.",
            "A register: high byte shifted up, OR low byte.",
            "A float: two registers, in the vendor's order, bits reinterpreted.",
        ])


class M28E4(Deep):
    title = "28 · Exercise 4 · Only say it when it changed"
    goal = "A sensor is read ten times a second. Almost every reading says what the last one said."
    parts = ["A flood of the same", "The deadband", "Slow drift", "Still alive?", "Remember"]

    def plot(self, values, reported, ref=None, y0=-0.2, x0=-5.2, dx=0.85, scale=0.9, base=80.0):
        dots = VGroup()
        for i, v in enumerate(values):
            c = GREEN if i in reported else DIM
            d = Dot([x0 + dx * i, y0 + (v - base) * scale, 0], radius=0.12 if i in reported else 0.08, color=c)
            dots.add(d)
        return dots

    def story(self):
        self.part()
        vals = [80.0, 80.1, 80.0, 80.1, 80.0, 80.1, 80.0, 80.1, 80.0, 80.1, 80.0, 80.1, 80.0]
        dots = self.plot(vals, set(range(13)), y0=0.6)
        self.show(dots)
        n = mono("80.0  80.1  80.0  80.1  80.0  80.1 ...   36,000 readings an hour", 16, RED).move_to([0, -0.6, 0])
        self.show(n)
        self.warn("Every reading is sent and stored. Nearly all of them carry no news.")

        self.part()
        vals = [80.0, 80.1, 80.0, 80.2, 80.1, 80.0, 81.4, 81.5, 81.4, 81.5, 81.4, 81.5, 81.4]
        band = Rectangle(width=11.0, height=0.9, stroke_width=0, fill_color=YELLOW, fill_opacity=0.10).move_to([0, -0.7, 0])
        bl = label("deadband: 0.5 either way of the last report", 14, YELLOW).next_to(band, UP, buff=0.1)
        dots = self.plot(vals, {0, 6}, y0=-0.7)
        self.show(band, bl)
        self.show(dots[0])
        self.say("Report the first value. Then draw a band around it: the deadband.")
        self.show(*dots[1:6], t=0.6)
        self.say("Readings inside the band are noise. Say nothing.")
        self.show(dots[6])
        self.play(band.animate.shift(UP * 1.4 * 0.9), bl.animate.shift(UP * 1.4 * 0.9), run_time=0.5)
        self.win("A reading outside the band is news. Report it, and move the band to the new value.")
        self.show(*dots[7:], t=0.6)

        self.part()
        vals = [80.0, 80.2, 80.4, 80.6, 80.8, 81.0, 81.2, 81.4, 81.6, 81.8, 82.0, 82.2, 82.4]
        dots = self.plot(vals, {0}, y0=-0.6)
        self.show(dots)
        self.warn("A trap: compare each reading with the one before it. Each step is 0.2. Nothing is ever reported.")
        self.say("The value climbs for ever, and the server still believes 80.0.")
        dots2 = self.plot(vals, {0, 3, 6, 9, 12}, y0=-0.6)
        swap(self, dots, dots2)
        self.win("Compare with the last REPORTED value. Then drift adds up, and crosses the band.")

        self.part()
        vals = [80.0] * 13
        dots = self.plot(vals, {0}, y0=0.4)
        self.show(dots)
        q = mono("constant value?     or     dead sensor?", 17, ORANGE).move_to([0, -0.5, 0])
        self.show(q)
        self.warn("A value that truly does not change sends nothing. From the server, that looks exactly like a dead sensor.")
        dots2 = self.plot(vals, {0, 6, 12}, y0=0.4)
        swap(self, dots, dots2)
        self.win("So set a maximum silence. After a minute without a report, send the value anyway.")

        self.recap([
            "Report the first value.",
            "Report when it is the deadband or more away from the last REPORT.",
            "Report when the last report is too long ago.",
            "Remember value and time only when you report.",
        ])


class M28E5(Deep):
    title = "28 · Exercise 5 · Measure now, deliver later"
    goal = "The network between the line and the server is down for the night. Nothing may be lost."
    parts = ["Straight to the server", "Local first", "Remove after the yes", "A full buffer", "Remember"]

    def stage(self, sub, link=GREEN):
        m = box("machine", BLUE, w=2.0, h=0.8, size=16).move_to([-5.4, 0.9, 0])
        st = row_box("local store", sub, YELLOW, w=3.4).move_to([-1.2, 0.9, 0])
        sv = box("server", TEAL, w=2.0, h=0.8, size=16).move_to([5.0, 0.9, 0])
        ln = Line(st.get_right(), sv.get_left(), color=link, stroke_width=3)
        return m, st, sv, ln

    def story(self):
        self.part()
        m = box("machine", BLUE, w=2.0, h=0.8, size=16).move_to([-4.6, 0.9, 0])
        sv = box("server", TEAL, w=2.0, h=0.8, size=16).move_to([4.6, 0.9, 0])
        ln = Line(m.get_right(), sv.get_left(), color=GREEN, stroke_width=3)
        self.show(m, sv, ln)
        self.travel(token("", YELLOW), m.get_right(), sv.get_left(), t=0.4)
        self.say("The simple way: each sample is sent to the server the moment it is measured.")
        self.play(ln.animate.set_color(RED), run_time=0.3)
        x = label("link down", 15, RED).next_to(ln, UP, buff=0.15)
        self.show(x)
        for _ in range(3):
            self.travel(token("", RED), m.get_right(), ln.get_center(), t=0.3)
        self.warn("Somebody unplugs a switch. Every sample of the night falls on the floor.")

        self.part()
        m, st, sv, ln = self.stage("0 waiting", RED)
        self.show(m, st, sv, ln)
        self.say("Instead: every sample goes into a store on the edge PC's own disk. Always. Link or no link.")
        for i in range(1, 5):
            self.travel(token("", YELLOW), m.get_right(), st.get_left(), t=0.25)
            swap(self, st, row_box("local store", "%d waiting" % i, YELLOW, w=3.4), t=0.15)
        self.win("Measuring never waits for the network, and never fails because of it.")
        self.play(ln.animate.set_color(GREEN), run_time=0.3)
        self.say("A second job, on a timer, sends what is waiting: the oldest first, a batch at a time.")
        self.travel(token("1 2 3 4", GREEN, 13), st.get_right(), sv.get_left(), t=0.7)
        swap(self, st, row_box("local store", "0 waiting", YELLOW, w=3.4), t=0.2)
        self.win("In the morning the link is back, and the whole night arrives, in order.")

        self.part()
        m, st, sv, ln = self.stage("4 waiting")
        self.show(m, st, sv, ln)
        steps = rows(["1  look at the oldest batch (leave it in the store)", "2  send it", "3  the server says yes", "4  NOW remove it"], 16).move_to([0, -0.75, 0])
        self.show(steps[0])
        self.show(steps[1])
        self.travel(token("1 2", YELLOW, 13), st.get_right(), sv.get_left(), t=0.6, fade=False)
        self.show(steps[2])
        self.travel(token("yes", GREEN, 13), sv.get_left(), st.get_right(), t=0.5)
        self.show(steps[3])
        swap(self, st, row_box("local store", "2 waiting", YELLOW, w=3.4), t=0.2)
        self.win("The order matters. A power cut at any point loses nothing: the batch is still in the store.")
        self.warn("If the 'yes' gets lost, the batch is sent twice. So the server must cope with duplicates.")

        self.part()
        m, st, sv, ln = self.stage("capacity 10,000", RED)
        self.show(m, st, sv, ln)
        self.say("A disk is not endless. A link that is down for a week fills any buffer.")
        swap(self, st, row_box("local store", "10,000 of 10,000", RED, w=3.4), t=0.3)
        self.travel(token("new", YELLOW, 13), m.get_right(), st.get_left(), t=0.35)
        self.travel(token("oldest", RED, 13), st.get_bottom(), st.get_bottom() + DOWN * 1.2, t=0.5)
        d = mono("dropped: 1", 16, RED).move_to([-1.2, -0.9, 0])
        self.show(d)
        self.warn("So decide what gives when it is full. Here: the oldest sample goes, and the loss is counted.")
        self.win("A loss you count is a known gap. A loss nobody counts is a wrong report next month.")

        self.recap([
            "Record: write to the local store. Never talk to the server.",
            "Flush: look at the oldest batch, send it, and remove it only after the yes.",
            "Link down: stop and leave everything. The next run continues there.",
            "Full: drop the oldest, and count it.",
        ])


class M28E6(Deep):
    title = "28 · Exercise 6 · Tell the screens"
    goal = "Twenty screens show line 3. When a value changes, they should change, without asking."
    parts = ["Asking all the time", "Groups", "All at once", "One dead screen", "Remember"]

    def screens(self, names, x=4.8, top=1.8, color=GREEN, gap=0.85):
        return [box(n, color, w=2.2, h=0.62, size=15).move_to([x, top - gap * i, 0]) for i, n in enumerate(names)]

    def story(self):
        self.part()
        sv = box("server", TEAL, w=2.2, h=0.9, size=16).move_to([-3.6, 0.9, 0])
        sc = self.screens(["screen 1", "screen 2", "screen 3"])
        self.show(sv, *sc)
        for _ in range(2):
            for s in sc:
                self.travel(token("new?", DIM, 12), s.get_left(), sv.get_right(), t=0.22)
        self.warn("Every screen asks every second: anything new? Almost always the answer is no.")
        self.say("Hundreds of screens, thousands of pointless requests, and the news still arrives up to a second late.")
        self.win("Turn it around. The screen connects once and stays connected. The server speaks when there is news.")

        self.part()
        hub = box("hub", TEAL, w=1.8, h=0.9, size=16).move_to([-5.2, 0.9, 0])
        g3 = row_box("group line-3", "A   B", BLUE, w=3.2).move_to([-1.2, 1.5, 0])
        g4 = row_box("group line-4", "C", BLUE, w=3.2).move_to([-1.2, 0.1, 0])
        sc = self.screens(["screen A", "screen B", "screen C"])
        self.show(hub, g3, g4, *sc)
        self.say("A screen says which line it shows. The hub notes that: the connection joins a group.")
        self.say("A group is just a name with a list of connections. One connection can be in several.")
        self.flash(g3, YELLOW)
        self.travel(token("81.5", YELLOW, 13), g3.get_right(), sc[0].get_left(), t=0.4)
        self.travel(token("81.5", YELLOW, 13), g3.get_right(), sc[1].get_left(), t=0.4)
        self.win("News for line 3 goes to the members of that group, and to nobody else.")

        self.part()
        hub = box("hub", TEAL, w=1.8, h=0.9, size=16).move_to([-4.6, 0.9, 0])
        sc = self.screens(["screen A", "slow screen B", "screen C"])
        self.show(hub, *sc)
        self.recolor(sc[1], ORANGE)
        self.travel(token("", YELLOW), hub.get_right(), sc[0].get_left(), t=0.3)
        self.travel(token("", ORANGE), hub.get_right(), sc[1].get_left(), t=1.6)
        self.travel(token("", YELLOW), hub.get_right(), sc[2].get_left(), t=0.3)
        self.warn("One after the other: screen C waits for slow screen B, on a bad wifi link at the far end of the hall.")
        toks = [token("", YELLOW), token("", ORANGE), token("", YELLOW)]
        self.play(*[t.move_to(hub.get_right()).animate.move_to(s.get_left()) for t, s in zip([toks[0], toks[2]], [sc[0], sc[2]])], run_time=0.35)
        self.play(toks[1].move_to(hub.get_right()).animate.move_to(sc[1].get_left()), run_time=1.0)
        self.play(*[FadeOut(t) for t in toks], run_time=0.2)
        self.win("Start all sends at once and wait for them together. The fast screens have it immediately.")
        self.warn("And never hold the lock on the group list while sending. Copy the list, let go, then send.")

        self.part()
        hub = box("hub", TEAL, w=1.8, h=0.9, size=16).move_to([-4.6, 0.9, 0])
        sc = self.screens(["screen A", "closed tab B", "screen C"])
        self.show(hub, *sc)
        self.recolor(sc[1], RED)
        self.say("Somebody closes a browser tab. The hub still has that connection in its lists.")
        self.travel(token("", YELLOW), hub.get_right(), sc[0].get_left(), t=0.3)
        self.travel(token("", RED), hub.get_right(), sc[1].get_left(), t=0.3)
        self.warn("Sending to it throws. If that error escapes, screens A and C get nothing either.")
        self.hide(sc[1])
        self.win("Catch it per connection, and take the dead one out of every group. The others never notice.")

        self.recap([
            "Groups: a name, and the connections that joined it.",
            "Publish: copy the members under the lock, send outside it.",
            "All sends at once, awaited together.",
            "A send that fails: remove that connection everywhere, carry on.",
        ])


class M28E7(Deep):
    title = "28 · Exercise 7 · Is it still alive?"
    goal = "The screen shows 81.5 degrees. Is that from now, or from an hour ago when the cable came out?"
    parts = ["A value without an age", "Status from silence", "Say it once", "Remember"]

    def story(self):
        self.part()
        scr = row_box("press 7", "81.5 °C", GREEN, w=3.4).move_to([0, 1.0, 0])
        self.show(scr)
        self.say("A calm green number. Everybody trusts it.")
        c = mono("sensor unplugged 62 minutes ago", 16, RED).move_to([0, -0.4, 0])
        self.show(c)
        self.warn("The last value stays on the screen for ever. Nothing happens when a device goes quiet. That is the problem.")
        self.win("So write down WHEN each device was last heard from, and work out its status from that.")

        self.part()
        axis = Line([-5.5, 0.4, 0], [5.5, 0.4, 0], color=DIM)
        seen = Dot([-5.5, 0.4, 0], color=GREEN, radius=0.09)
        sl = label("last seen", 14, GREEN).next_to(seen, UP, buff=0.15)
        m1 = Line([-2.0, 0.2, 0], [-2.0, 0.6, 0], color=YELLOW)
        m2 = Line([2.4, 0.2, 0], [2.4, 0.6, 0], color=RED)
        t1 = label("30 s", 14, YELLOW).next_to(m1, UP, buff=0.1)
        t2 = label("120 s", 14, RED).next_to(m2, UP, buff=0.1)
        z1 = label("Online", 17, GREEN).move_to([-3.75, -0.2, 0])
        z2 = label("Stale", 17, YELLOW).move_to([0.2, -0.2, 0])
        z3 = label("Offline", 17, RED).move_to([4.0, -0.2, 0])
        self.show(axis, seen, sl)
        self.say("Every message from a device, data or heartbeat, sets its 'last seen' to now.")
        self.show(m1, t1, m2, t2, z1, z2, z3)
        now = Triangle(color=FG, fill_opacity=1).scale(0.12).rotate(PI).move_to([-5.0, 0.75, 0])
        self.show(now)
        self.play(now.animate.move_to([4.2, 0.75, 0]), run_time=2.2)
        self.win("The status is not stored. It is calculated: how long is the silence, right now?")
        self.say("A new message moves 'last seen' forward, and the device is Online again.")

        self.part()
        tick = rows(["timer tick 1    press7 is Offline", "timer tick 2    press7 is Offline", "timer tick 3    press7 is Offline"], 16, RED).move_to([0, 0.9, 0])
        self.show(tick)
        self.warn("A timer checks every few seconds. Announce the status each time, and the screens drown in repeats.")
        good = rows(["timer tick 1    press7: Stale -> Offline", "timer tick 2    (nothing)", "timer tick 3    (nothing)"], 16, GREEN).move_to([0, 0.9, 0])
        swap(self, tick, good)
        self.say("Keep a second note per device: the status you last ANNOUNCED.")
        self.win("Compare the status now with the announced one. Different: say it, and update the note. Same: stay silent.")

        self.recap([
            "Seen: store the time of the last message per device.",
            "Status: Unknown, or by the length of the silence.",
            "Changes: status now against status last announced.",
            "Each change is reported once, with where it came from and where it went.",
        ])
