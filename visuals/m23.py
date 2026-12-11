from lib import *


def rows(lines, size=16, color=FG, buff=0.13):
    return VGroup(*[mono(l, size, color) for l in lines]).arrange(DOWN, buff=buff, aligned_edge=LEFT)


class M23E1(Ex):
    title = "23 · Exercise 1 · Read one thing"
    goal = "One question to an API has three kinds of answer. Your caller needs to tell them apart."

    def story(self):
        me = box("your code", BLUE, w=2.6, h=1.0, size=18).move_to([-4.8, 0.9, 0])
        api = box("orders API", PURPLE, w=2.6, h=1.0, size=18).move_to([4.8, 0.9, 0])
        self.show(me, api)
        req = arrow(me.get_right() + UP * 0.2, api.get_left() + UP * 0.2, YELLOW, "GET orders/7   + who I am   + answer in JSON", 15)
        self.show(req)
        self.say("A request: what you want, the address, and headers that say who is asking.")
        res = arrow(api.get_left() + DOWN * 0.25, me.get_right() + DOWN * 0.25, GREEN)
        rl = label("status code  +  body", 15, GREEN).next_to(res, DOWN, buff=0.12)
        self.show(res, rl)
        self.say("A response always starts with a status code. Read it before you read anything else.")
        outs = VGroup(
            box("200  here it is", GREEN, w=3.6, h=0.7, size=16, sub="hand the order to the caller"),
            box("404  no such order", YELLOW, w=3.6, h=0.7, size=16, sub="a normal answer: 'nothing'"),
            box("anything else", RED, w=3.6, h=0.7, size=16, sub="an error, with status and body"),
        ).arrange(RIGHT, buff=0.35).move_to([0, -1.6, 0])
        self.show(outs[0])
        self.say("200: the body holds the order as JSON text. Turn it into an object.")
        self.show(outs[1])
        self.say("404: there is no order 7. That is an answer, not a failure. Say 'nothing'.")
        self.show(outs[2])
        self.warn("The HTTP client does NOT throw for a 500. If you do not look, you parse an error page.")
        self.win("One class knows the urls, headers and JSON. Everyone else calls a normal method.")


class M23E2(Deep):
    title = "23 · Exercise 2 · Create something safely"
    goal = "A request that creates something can get lost on the way back. Then what?"
    parts = ["Sending data", "The lost answer", "The idempotency key", "When the data is wrong", "Remember"]

    def actors(self):
        me = box("your code", BLUE, w=2.6, h=0.9, size=17).move_to([-4.6, 1.2, 0])
        api = box("orders API", PURPLE, w=2.6, h=0.9, size=17).move_to([4.6, 1.2, 0])
        return me, api

    def story(self):
        self.part()
        me, api = self.actors()
        self.show(me, api)
        a = arrow(me.get_right(), api.get_left(), YELLOW, "POST orders", 15)
        body = rows(['{ "product": "Valve",', '  "quantity": 3 }'], 15, YELLOW).move_to([0, -0.2, 0])
        self.show(a, body)
        self.say("To create something you POST. The data travels in the body, as JSON text.")
        ct = mono("Content-Type: application/json", 15, TEAL).move_to([0, -1.3, 0])
        self.show(ct)
        self.say("A header tells the server how to read the body. Without it, many servers refuse.")
        back = label("201 Created  +  the new order, with its id", 16, GREEN).move_to([0, -2.1, 0])
        self.show(back)
        self.win("The answer for 'created' is 201, and the body is the order as the server stored it.")

        self.part()
        me, api = self.actors()
        self.show(me, api)
        a1 = arrow(me.get_right() + UP * 0.2, api.get_left() + UP * 0.2, YELLOW, "POST orders", 15)
        self.show(a1)
        o1 = box("order 12", GREEN, w=1.8, h=0.6, size=15).next_to(api, DOWN, buff=0.3)
        self.show(o1)
        self.say("The server creates order 12 and sends its answer.")
        lost = arrow(api.get_left() + DOWN * 0.25, np.array([0.3, 0.95, 0]), RED)
        x = label("X  lost: timeout", 16, RED).next_to(lost, LEFT, buff=0.2)
        self.show(lost, x)
        self.warn("The answer never arrives. You cannot know: was the order created, or not?")
        a2 = arrow(me.get_right() + DOWN * 1.2, api.get_left() + DOWN * 1.2, YELLOW, "POST orders   (try again)", 15)
        o2 = box("order 13", RED, w=1.8, h=0.6, size=15).next_to(o1, DOWN, buff=0.15)
        self.show(a2, o2)
        self.warn("Try again, and the customer gets two orders. Do not try again, and maybe none.")

        self.part()
        me, api = self.actors()
        self.show(me, api)
        key = token("key 7f3a", ORANGE, 13).next_to(me, DOWN, buff=0.25)
        self.show(key)
        self.say("Before the first attempt, the caller invents a unique key for THIS order.")
        a1 = arrow(me.get_right() + UP * 0.2, api.get_left() + UP * 0.2, YELLOW, "POST orders   key 7f3a", 15)
        self.show(a1)
        book = box("7f3a = order 12", GREEN, w=3.0, h=0.6, size=15).next_to(api, DOWN, buff=0.3)
        self.show(book)
        self.say("The server creates order 12 and notes: key 7f3a belongs to order 12.")
        a2 = arrow(me.get_right() + DOWN * 0.7, api.get_left() + DOWN * 0.7, YELLOW, "POST orders   key 7f3a   (again)", 15)
        self.show(a2)
        self.flash(book, GREEN)
        self.say("The retry carries the SAME key. The server knows it and creates nothing new.")
        back = label("201  order 12   (the same answer as the first time)", 16, GREEN).move_to([0, -2.2, 0])
        self.show(back)
        self.win("Sending twice now has the same effect as sending once. That is 'idempotent'.")
        self.say("A new key per attempt would defeat it. The key belongs to the order, not to the attempt.", color=ORANGE)

        self.part()
        bad = rows(['{ "product": "",', '  "quantity": 0 }'], 15, RED).move_to([-4.2, 0.6, 0])
        ans = rows(['400', '{ "errors": {', '    "quantity": ["must be greater than 0"],', '    "product":  ["is required"] } }'], 14, YELLOW).move_to([2.2, 0.5, 0])
        self.show(bad)
        self.say("A different failure: the server answers, and says your data is not acceptable.")
        self.show(ans)
        self.say("A good API says WHICH field is wrong and why, in a fixed shape.")
        ex = box("validation error", ORANGE, w=4.2, h=0.9, size=17, sub="field -> messages").move_to([0, -1.8, 0])
        self.show(ex)
        self.win("Hand that to your caller as its own kind of error, so a screen can show it per field.")
        self.warn("And never retry it unchanged. The same wrong data gets the same answer.")

        self.recap([
            "POST sends JSON in the body, with a header that names the format.",
            "A timeout tells you nothing: maybe it happened, maybe not.",
            "An idempotency key makes a repeated POST safe. Same operation, same key.",
            "4xx: your request is wrong, fix it. 5xx: their problem, try again later.",
            "Validation errors are a separate, more specific kind of error.",
        ])


class M23E3(Ex):
    title = "23 · Exercise 3 · Read everything"
    goal = "A long list arrives in pages. A bookmark from the server tells you where to continue."

    def story(self):
        me = box("your code", BLUE, w=2.4, h=0.9, size=17).move_to([-5.0, 1.1, 0])
        api = box("80,000 orders", PURPLE, w=2.8, h=0.9, size=17).move_to([4.8, 1.1, 0])
        self.show(me, api)
        self.say("No API hands you 80,000 orders in one answer. You get the first 100.")
        pages = VGroup(*[box(t, c, w=3.2, h=0.75, size=15, sub=s) for t, c, s in [
            ("page 1", TEAL, "bookmark: abc"), ("page 2", TEAL, "bookmark: k&9"), ("page 3", GREEN, "bookmark: none")]]).arrange(RIGHT, buff=0.4).move_to([0, -0.6, 0])
        bag = label("collected: 0", 18, YELLOW).move_to([0, -2.0, 0])
        self.show(pages[0], bag)
        self.say("Each page carries its items and a bookmark, called a cursor, for the next page.")
        for i, n in enumerate([100, 200, 250]):
            if i:
                self.show(pages[i])
            nb = label("collected: %d" % n, 18, YELLOW).move_to(bag)
            self.play(Transform(bag, nb), run_time=0.3)
            if i == 0:
                self.say("Ask again, and send the bookmark back exactly as you received it.")
            if i == 1:
                self.warn("A bookmark is arbitrary text. Characters like & must be escaped inside a url.")
        self.flash(pages[2], GREEN)
        self.win("No bookmark means: that was the last page. Only then do you stop.")
        self.warn("A short or empty page is NOT the signal. The missing bookmark is.")


class M23E4(Deep):
    title = "23 · Exercise 4 · Prove who sent it"
    goal = "Your webhook address is reachable by anyone. How do you know a message is genuine?"
    parts = ["Anyone can call you", "A fingerprint with a secret", "The replay", "Comparing safely", "Remember"]

    def story(self):
        self.part()
        erp = box("the real sender", GREEN, w=3.0, h=0.9, size=17).move_to([-4.6, 1.2, 0])
        evil = box("anybody else", RED, w=3.0, h=0.9, size=17).move_to([-4.6, -1.0, 0])
        you = box("your webhook url", BLUE, w=3.2, h=0.9, size=17).move_to([4.2, 0.1, 0])
        self.show(erp, you)
        self.show(arrow(erp, you, GREEN, '"order 7 is paid"', 15))
        self.say("A webhook is an HTTP POST from another system to an address of yours.")
        self.show(evil)
        self.show(arrow(evil, you, RED, '"order 7 is paid"', 15))
        self.warn("The same bytes from a stranger look exactly the same. An address is not a secret.")

        self.part()
        secret = token("shared secret", ORANGE, 13).move_to([0, 1.6, 0])
        self.show(secret)
        self.say("You and the real sender agree on a secret once. It never travels with a message.")
        msg = box("time + body", YELLOW, w=2.8, h=0.8, size=16).move_to([-4.6, 0.2, 0])
        mix = box("HMAC", PURPLE, w=2.0, h=0.8, size=17, sub="one-way mixer").move_to([-0.6, 0.2, 0])
        fp = box("945dff32...", TEAL, w=2.8, h=0.8, size=16, sub="fingerprint").move_to([3.8, 0.2, 0])
        self.show(msg, mix)
        self.show(arrow(msg, mix), arrow(secret, mix, ORANGE))
        self.show(arrow(mix, fp), fp)
        self.say("The sender mixes message and secret into a fingerprint, and sends it in a header.")
        self.say("You do the same mixing with what you received. Same fingerprint: genuine.")
        t = rows(["one changed byte in the body  ->  a totally different fingerprint", "no secret  ->  no way to produce the right fingerprint"], 15, FG).move_to([0, -1.7, 0])
        self.show(t)
        self.win("It proves two things at once: who sent it, and that nothing was changed on the way.")
        self.warn("Mix the bytes exactly as they arrived. Re-formatted JSON has different bytes.")

        self.part()
        rec = box("recorded at 09:00", RED, w=3.4, h=0.9, size=16, sub="genuine message + fingerprint").move_to([-4.0, 0.9, 0])
        you = box("you, at 15:00", BLUE, w=2.8, h=0.9, size=16).move_to([4.2, 0.9, 0])
        self.show(rec, you)
        self.show(arrow(rec, you, RED, "sent again, unchanged", 15))
        self.warn("An eavesdropper needs no secret to send a genuine message a second time.")
        inside = rows(["signed:   09:00 . { body }", "check 1:  is 09:00 within 5 minutes of now?   no  ->  refuse", "check 2:  change the time to 15:00?   the fingerprint no longer fits"], 15, FG).move_to([0, -1.2, 0])
        self.show(inside)
        self.say("So the time is part of what is signed, and you refuse messages that are too old.")
        self.win("Old messages are refused. And the time cannot be faked without the secret.")

        self.part()
        a = rows(["expected  9 4 5 d f f 3 2", "received  9 4 5 a . . . ."], 18, FG).move_to([0, 0.8, 0])
        self.show(a)
        self.say("A normal comparison stops at the first wrong character.")
        self.warn("More correct leading characters = a slightly later answer. That can be measured.")
        b = rows(["look at EVERY position, always", "collect the differences, decide at the end"], 16, GREEN).move_to([0, -1.2, 0])
        self.show(b)
        self.win("A comparison that always takes the same time gives a guesser nothing to measure.")

        self.recap([
            "A webhook address is public. Trust comes from a signature, not from the address.",
            "Fingerprint = HMAC of (time + raw body) with a shared secret.",
            "Recompute it yourself over the bytes exactly as received.",
            "Refuse messages whose time is more than a few minutes off.",
            "Compare in constant time. Bad input means 'no', never an exception.",
        ])


class M23E5(Deep):
    title = "23 · Exercise 5 · Receive a webhook"
    goal = "Four gates, in a fixed order. Each one exists because of something that goes wrong."
    parts = ["Gate 1: who is it?", "Gate 2: does it make sense?", "Gate 3: seen before?", "Gate 4: answer fast", "Remember"]

    def gates(self, upto):
        names = [("signature", "401"), ("shape", "400"), ("duplicate", "200"), ("queue", "202")]
        g = VGroup(*[box(n, BLUE if i < upto else DIM, w=2.5, h=0.9, size=16, sub="fails: " + c if i < 3 else "answer: " + c) for i, (n, c) in enumerate(names)]).arrange(RIGHT, buff=0.5).move_to([0, 1.2, 0])
        return g

    def story(self):
        self.part()
        g = self.gates(1)
        self.show(g)
        self.say("A message arrives. Until proven otherwise, it was written by a stranger.")
        self.flash(g[0], YELLOW)
        self.say("First gate: check the signature. Before reading, parsing or storing anything.")
        self.warn("No signature, a wrong one, or too old: 401. The body is never even looked at.")

        self.part()
        g = self.gates(2)
        self.show(g)
        ok = rows(['{ "id": "evt_1", "type": "order.created", ... }'], 15, GREEN).move_to([0, -0.4, 0])
        bad = rows(['not json        [1,2,3]        { "type": "x" }  (no id)'], 15, RED).move_to([0, -1.3, 0])
        self.show(ok)
        self.say("Second gate: is it an event at all? It needs an id and a type.")
        self.show(bad)
        self.warn("Signed correctly but malformed: 400. The sender has a bug; retrying will not help.")

        self.part()
        g = self.gates(3)
        self.show(g)
        self.say("Senders deliver 'at least once'. If your answer gets lost, the event comes again.")
        log = box("seen ids", TEAL, w=2.6, h=1.3, size=16, sub="evt_1").move_to([0, -1.0, 0])
        self.show(log)
        e = token("evt_1", YELLOW, 13).move_to([-5.0, -1.0, 0])
        self.show(e)
        self.play(e.animate.next_to(log, LEFT, buff=0.2), run_time=0.5)
        self.flash(log, ORANGE)
        self.say("Third gate: is this id already in my book? Then the work is done or under way.")
        self.win("Answer 200 and do nothing. For the sender that is a success, so it stops retrying.")
        self.warn("An error answer for a duplicate makes the sender retry the duplicate for hours.")

        self.part()
        g = self.gates(4)
        self.show(g)
        lane = Lanes(["sender waits", "your worker"], 10, x0=-3.0, x1=6.0, top=-0.3, gap=0.9)
        self.show(lane)
        b1 = lane.bar(0, 0, 1.2, "202", GREEN); self.grow(b1)
        self.say("Fourth gate: put the event in a queue and answer 'accepted' within milliseconds.")
        b2 = lane.bar(1, 1.2, 9.0, "the real work, later, at its own pace", PURPLE); self.grow(b2)
        self.say("A worker takes it from the queue and does the slow part: database, other systems.")
        self.warn("Work first, answer later? The sender gives up waiting and sends the event again.")

        self.recap([
            "Verify the signature first. Nothing is trusted, parsed or stored before that.",
            "Malformed is 400. Forged is 401. They are different problems.",
            "Duplicates are normal. Recognise them by event id and answer with success.",
            "Queue the event, answer 202, work afterwards.",
            "An id is recorded only after the checks pass.",
        ])


class M23E6(Deep):
    title = "23 · Exercise 6 · Send a webhook"
    goal = "Now you are the sender. One attempt, and a decision about what happens next."
    parts = ["One attempt", "Four endings", "Later and later", "Remember"]

    def story(self):
        self.part()
        you = box("your system", BLUE, w=2.8, h=0.9, size=17).move_to([-4.6, 1.1, 0])
        sub = box("subscriber's url", PURPLE, w=3.0, h=0.9, size=17).move_to([4.4, 1.1, 0])
        self.show(you, sub)
        self.show(arrow(you, sub, YELLOW, "POST  batch B-17 is complete", 15))
        self.say("Something happened in your system. A subscriber asked to be told at their address.")
        hd = rows(["event id      evt_9        the same on every attempt", "event type    batch.completed", "signature     time + fingerprint, made with THEIR secret"], 15, FG).move_to([0, -1.0, 0])
        self.show(hd)
        self.say("Each delivery carries the event's id, its type, and a signature they can verify.")
        self.warn("Sign exactly the bytes you send. And never invent a new id for a retry.")

        self.part()
        outs = VGroup(
            box("any 2xx", GREEN, w=2.7, h=0.9, size=16, sub="delivered. done"),
            box("410 Gone", YELLOW, w=2.7, h=0.9, size=16, sub="switch them off"),
            box("other status", ORANGE, w=2.7, h=0.9, size=16, sub="try again later"),
            box("no answer", RED, w=2.7, h=0.9, size=16, sub="try again later"),
        ).arrange(RIGHT, buff=0.3).move_to([0, 0.8, 0])
        self.show(outs[0])
        self.say("Any answer between 200 and 299 means they have it. You are done.")
        self.show(outs[1])
        self.say("410 means: this address is closed on purpose. Stop sending to it for good.")
        self.show(outs[2], outs[3])
        self.say("An error status, no connection, or a timeout all mean the same: not delivered yet.")
        self.warn("A timeout looks like a cancellation in .NET. Only YOUR OWN stop request may pass through.")

        self.part()
        line = Lanes(["attempts"], 10, x0=-3.6, x1=6.0, top=0.8, gap=0.9)
        self.show(line)
        marks = [(0, "1"), (0.8, "2"), (2.2, "3"), (4.6, "4"), (8.6, "5")]
        for x, n in marks:
            b = line.bar(0, x, x + 0.5, n, RED)
            self.grow(b)
        waits = VGroup(*[label(t, 13, TEAL).move_to([line.x((marks[i][0] + 0.5 + marks[i + 1][0]) / 2), 0.25, 0])
                         for i, t in enumerate(["1 min", "5 min", "30 min", "2 hours"])])
        self.show(waits)
        self.say("After a failure, wait before the next attempt. And wait longer each time.")
        self.say("A subscriber that is down for an hour is not hammered, and still gets the event.")
        stop = label("after attempt 5: give up, and record it where a person can see it", 16, ORANGE).move_to([0, -1.6, 0])
        self.show(stop)
        self.warn("Never retry forever. And the waiting list must survive a restart of your service.")

        self.recap([
            "One method call is ONE attempt. Scheduling the next one is somebody else's job.",
            "Same event, same id, on every attempt.",
            "2xx delivered. 410 unsubscribe. Everything else: retry later.",
            "Growing delays, a fixed number of attempts, then give up visibly.",
            "A stop request from your own service is not a delivery failure.",
        ])
