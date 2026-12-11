from lib import *


class S02E1(Sol):
    title = "02 · Solution 1 · Money"
    goal = 'Traced with  new Money(5, "EUR") + new Money(7, "EUR")'
    module, anchor = "02", "record Money("
    steps = [
        (0, "One line declares the whole type: two properties, a constructor, value equality and a readable ToString.", 'left  = Money(5, "EUR")\nright = Money(7, "EUR")'),
        ((2, 5), "A static factory: Money.Zero(\"EUR\") reads better than new Money(0m, \"EUR\").", 'Money.Zero("EUR") = Money(0, "EUR")'),
        ((14, 17), "The + operator simply forwards to Add, so both spellings behave identically.", "left + right\n= left.Add(right)"),
        ((9, 10), "Adding euros to dollars is a bug in the caller, so refuse loudly.", 'other.Currency = "EUR"\nCurrency = "EUR"\nsame: carry on'),
        (11, "'with' copies this record and changes only Amount. The original is untouched.", 'this   = Money(5, "EUR")\nresult = Money(12, "EUR")'),
    ]
    why = [
        "A record is **immutable**: `Add` returns a new `Money` instead of changing the existing one. Two parts of the program can therefore share a `Money` without surprising each other.",
        "Records compare by **value**: `new Money(5, \"EUR\") == new Money(5, \"EUR\")` is true. With a class it would be false, because classes compare by identity.",
        "Throwing on a currency mismatch is better than silently returning a wrong sum. Wrong money amounts are the most expensive kind of bug.",
    ]


class S02E2(Sol):
    title = "02 · Solution 2 · Geometry.Area"
    goal = "Traced with  new Rectangle(3, 4)  and  new Circle(1)"
    module, anchor = "02", "static double Area("
    steps = [
        (2, "switch looks at the RUNTIME type of the shape and picks the first arm that fits.", "shape = Rectangle(3, 4)"),
        (4, "Is it a Circle? No. Try the next arm.", "shape = Rectangle(3, 4)\nCircle?  no"),
        (5, "Is it a Rectangle? Yes. The pattern also takes it apart: w and h are filled from its two values.", "w = 3\nh = 4\nresult = 12"),
        (4, "With a Circle the first arm matches. 'Circle c' gives the shape a new name with the right type.", "shape = Circle(1)\nc.Radius = 1\nresult = 3.14159..."),
        (6, "Triangle: half of base times height.", "shape = Triangle(6, 2)\nresult = 6"),
        (7, "Anything else is a shape this method does not know. Fail clearly instead of returning 0.", "unknown shape: throws ArgumentException"),
    ]
    why = [
        "All the area formulas sit side by side in one place. Adding a new operation (say, `Perimeter`) is one new method; none of the shape types change.",
        "`Rectangle(var w, var h)` is a **positional pattern**: records can be taken apart in the same order they were declared.",
        "The `_` arm that throws is deliberate. A new shape type added next year will fail loudly here instead of producing a silent wrong number.",
    ]


class S02E3(Sol):
    title = "02 · Solution 3 · Describe"
    goal = 'Traced with  -3,  "hey"  and  [4, 5, 6]'
    module, anchor = "02", "Describe(object?"
    steps = [
        (4, "null is checked first. After this arm the compiler knows value is not null.", "value = -3\nnull?  no"),
        (5, "'int and > 0' combines two tests: the type, and a condition on the value.", "value = -3\nint? yes   > 0? no"),
        (6, "A plain 'int' catches the ints that were not positive. Order matters: this arm must come second.", 'result = "non-positive int"'),
        (7, "A property pattern: a string whose Length property is 0.", 'value = "hey"\nLength = 3: no match'),
        (8, "'string s' matches any other string and names it s, so the arm can use s.Length.", 'value = "hey"\nresult = "string(3)"'),
        ((9, 10), "List patterns look at the SHAPE of an array: [] is empty, [var x] has exactly one item.", "value = [4, 5, 6]\n3 items: no match"),
        (11, "[var first, .., var last]: two or more items. The .. swallows everything in between.", 'first = 4\nlast = 6\nresult = "list:4..6"'),
        (12, "The fallback keeps the switch complete for every possible object.", 'value = 3.5\nresult = "unknown"'),
    ]
    why = [
        "Arms are tested top to bottom, so **specific before general**: `int and > 0` before `int`, the empty string before any string.",
        "Each pattern does three jobs at once: tests the type, tests a condition, and declares a correctly typed variable. No casts are needed.",
        "If you put a general arm above a specific one, the compiler reports the lower arm as unreachable. Read that error as a hint about ordering.",
    ]


class S02E4(Sol):
    title = "02 · Solution 4 · CityOf"
    goal = "Traced with a person whose Address is null"
    module, anchor = "02", "CityOf("
    steps = [
        (0, "The ? in 'Person?' is a promise to the compiler and the reader: this may be null.", "person = Person(Address: null)"),
        (2, "person?.Address : person is not null, so read Address. It is null.", "person?.Address = null"),
        (2, "?.City : the left side is null, so the chain stops here and the whole expression is null. No crash.", "person?.Address?.City = null"),
        (2, "?? supplies a fallback whenever the left side is null.", 'null ?? "Unknown"\nresult = "Unknown"'),
        (2, "With a full address every step succeeds and ?? is not used.", 'City = "Oslo"\nresult = "Oslo"'),
    ]
    why = [
        "Without `?.` this is three nested `if (x != null)` checks. The operators say the same thing in one line.",
        "The return type is `string`, not `string?`. The `??` at the end is what lets the method make that promise.",
    ]


class S02E5(Sol):
    title = "02 · Solution 5 · NameLengths"
    goal = 'Traced with  ["Ada", null, "  ", "Bo"]'
    module, anchor = "02", "NameLengths("
    steps = [
        (0, "IEnumerable<string?>: a sequence whose items may each be null.", 'names = ["Ada", null, "  ", "Bo"]'),
        (2, "Start with an empty result list.", "result = [ ]"),
        (5, "\"Ada\" is a real name: add its length.", 'name = "Ada"\nresult = [3]'),
        (5, "null fails the check, so name.Length is never reached. That is why there is no warning here.", "name = null\nskipped\nresult = [3]"),
        (5, "Whitespace only is skipped as well.", 'name = "  "\nskipped\nresult = [3]'),
        (5, "\"Bo\" is added.", 'name = "Bo"\nresult = [3, 2]'),
        (7, "Return the list.", "result = [3, 2]"),
    ]
    why = [
        "The compiler follows the logic: after `!string.IsNullOrWhiteSpace(name)` it knows `name` is not null inside that branch. This is called **flow analysis**, and it is why no `!` or cast is needed.",
        "Removing the check produces warning CS8602 (possible null dereference). Treat nullable warnings as errors waiting to happen.",
    ]


class S02E6(Sol):
    title = "02 · Solution 6 · Promote"
    goal = 'Traced with  Employee("Ada", Level: 2, Salary: 1000)'
    module, anchor = "02", "Promote("
    steps = [
        (0, "The method takes an employee and returns an employee. It does not modify the one it was given.", 'employee = ("Ada", Level 2, Salary 1000)'),
        (2, "'with' makes a copy of the record...", 'copy = ("Ada", Level 2, Salary 1000)'),
        (2, "...and the braces list the properties that differ in the copy. 1.10m is a decimal literal.", 'result = ("Ada", Level 3, Salary 1100)'),
        (2, "The original is unchanged. Anyone still holding it sees the old values.", 'employee = ("Ada", Level 2, Salary 1000)\nresult   = ("Ada", Level 3, Salary 1100)'),
    ]
    why = [
        "This is called **non-destructive mutation**. Code that still holds the old object (a cache, another thread, an undo list) is never surprised by a change.",
        "`1.10m` uses `decimal`, the type for money. With `double`, `1000 * 1.1` is `1100.0000000000002`.",
        "Properties that are not mentioned, such as the name, are copied as they are.",
    ]


class S02E7a(Sol):
    title = "02 · Solution 7a · HasAll"
    goal = "Traced with granted = Read | Write, required = Read | Delete"
    module, anchor = "02", "HasAll("
    steps = [
        (0, "A [Flags] enum uses one BIT per permission: Read = 1, Write = 2, Delete = 4, Admin = 8.", "Read   = 0001\nWrite  = 0010\nDelete = 0100\nAdmin  = 1000"),
        (2, "Each value is a set of switches. | turned on Read and Write in one, Read and Delete in the other.", "granted  = 0011\nrequired = 0101"),
        (2, "& keeps only the bits that are 1 in BOTH.", "granted & required\n  0011\n& 0101\n= 0001"),
        (2, "If nothing was lost, every required bit was granted. Here Delete is missing.", "0001 == 0101 ?\nfalse"),
    ]
    why = [
        "`(granted & required) != 0` would answer a different question: \"has **any** of them\". Comparing with `required` asks for **all**.",
        "`granted.HasFlag(required)` does the same thing. Writing it by hand once shows what it means.",
    ]


class S02E7b(Sol):
    title = "02 · Solution 7b · Revoke"
    goal = "Traced with current = Read | Write | Delete, toRevoke = Write"
    module, anchor = "02", "Revoke("
    steps = [
        (2, "Start with the bits.", "current  = 0111\ntoRevoke = 0010"),
        (2, "~ flips every bit: a mask that is 1 everywhere EXCEPT the permission to remove.", "~toRevoke = 1101"),
        (2, "& with that mask keeps everything else and forces the revoked bit to 0.", "  0111\n& 1101\n= 0101\n= Read | Delete"),
    ]
    why = [
        "`current ^ toRevoke` (XOR) looks similar but **toggles**: it would switch the permission *on* if it was off. `& ~` can only ever switch off.",
        "Revoking something that was not granted changes nothing, which is exactly what you want.",
    ]
