# When you are stuck

This course is built to be used alone. Everything you need to get unstuck is in the repository:
the test output, the hints in each README, the examples, and the reference solutions. This page
is the procedure.

```mermaid
flowchart TB
    S["A test is red, or the code will not build"] --> Q1{"Does it build?<br/>(no lines saying 'error CS...')"}
    Q1 -- no --> C["Fix the FIRST compile error.<br/>See 'Reading a compile error'"]
    C --> S
    Q1 -- yes --> Q2{"What does the failing test say?"}
    Q2 -- "NotImplementedException: TODO" --> T["You have not replaced the TODO yet,<br/>or the test calls another method that still has one"]
    Q2 -- "Expected ... Actual ..." --> A["Your code ran but gave a different answer.<br/>See 'Reading a failed test'"]
    Q2 -- "another exception" --> X["Your code crashed.<br/>See 'Reading a crash'"]
    Q2 -- "it never finishes" --> D["An endless loop or a deadlock.<br/>See 'The test hangs'"]
    A --> L["Still stuck? Climb the hint ladder"]
    X --> L
    T --> L
    D --> L
```

## The hint ladder

Climb one rung at a time, and try again after each.

1. **Read the exercise comment again, slowly.** Half of all failures are a rule that was skimmed
   ("case-insensitive", "at least", "in order").
2. **Read the failing test.** Open the file in `Tests/`. A test is the precise specification: it
   shows the exact input and the exact expected output.
3. **Watch the animation and read the plan** for that exercise in the module README.
4. **Open one hint** (the small triangles in the README). Then the next.
5. **Read "Common mistakes"** under the exercise. Your bug is probably listed.
6. **Find the matching example** in `Examples/`. Every exercise uses a technique that an example
   demonstrates.
7. **Use the debugger** (below) to watch your code run line by line.
8. **Watch the solution explained.** `Solutions/README.md` in the module walks through every
   solution line by line, with an animation that shows the values while the code runs and the
   reasons it is written that way. This is not cheating; it is the last rung. Watch it, close it,
   wait a few minutes, then write it yourself from memory.

## Reading a compile error

A compile error means the compiler could not understand your code, so nothing ran at all.

```text
modules/01-syntax-refresh/Exercises/Basics.cs(10,16): error CS0029: Cannot implicitly convert type 'int' to 'string'
└──────────────── which file ────────────────┘ └line,column┘ └ code ┘ └──────────── what is wrong ────────────┘
```

- **Fix the first error first.** Later errors are often only consequences of the first one.
- The numbers in brackets are line and column. Go there. If the line looks fine, look at the line
  **above**: a missing `;` or `}` is reported where the compiler noticed it, not where it is missing.
- The code (`CS0029`) can be looked up: search for "CS0029" at <https://learn.microsoft.com>.

| Message | Usual cause |
| --- | --- |
| `CS1002: ; expected` | a missing semicolon, usually on the line above |
| `CS1513: } expected` | a missing closing brace: count your `{` and `}` |
| `CS0103: The name 'x' does not exist in the current context` | a typo, or the variable was declared inside another `{ }` block |
| `CS0029: Cannot implicitly convert type 'A' to 'B'` | you have an A where a B is needed: convert it (`.ToString()`, `int.Parse`, a cast) |
| `CS0161: not all code paths return a value` | some branch of your method ends without `return` |
| `CS0165: Use of unassigned local variable` | the variable has no value yet on some path |
| `CS0246: The type or namespace name 'X' could not be found` | a typo in a type name, or a missing `using` line at the top of the file |
| `CS1061: 'A' does not contain a definition for 'B'` | that method or property does not exist on that type: check the spelling and the type |
| `CS8600` to `CS8625` (nullable warnings) | you are treating something that may be `null` as if it never is. Module 02 explains |
| `CS4033: The 'await' operator can only be used within an async method` | add `async` to the method and return `Task` |

## Reading a failed test

The code ran, but the answer differs from what the test expects.

```text
failed M01.SyntaxRefresh.Tests.BasicsTests.Ex1_FizzBuzz(n: 5, expected: "Buzz") (0ms)
  Assert.Equal() Failure: Strings differ
             ↓ (pos 0)
  Expected: "Buzz"
  Actual:   "5"
             ↑ (pos 0)
    at M01.SyntaxRefresh.Tests.BasicsTests.Ex1_FizzBuzz(Int32 n, String expected) in .../Tests/BasicsTests.cs:12
```

Read it in this order:

1. **Line 1: which test, with which input.** Here: `FizzBuzz` was called with `n: 5`. The name
   starts with `Ex1`, so it belongs to exercise 1.
2. **Expected:** what the correct answer is. **Actual:** what your code returned. The arrows mark
   the first position where the two differ.
3. **The `at ...` lines** say where it happened. The last part, `BasicsTests.cs:12`, is the file
   and line of the check that failed. Open it to see exactly what was called.

Now you have a concrete question, "why does my code return `"5"` for 5?", which is far easier to
answer than "why does it not work?". Trace your code by hand with that one input.

Other messages you will meet:

| Message | Meaning |
| --- | --- |
| `Assert.True() Failure` | a condition that should be true was false. Open the test line to see which |
| `Assert.Throws() Failure: No exception was thrown` | the test expected your code to **refuse** this input by throwing, and it did not |
| `Assert.Equal() Failure: Collections differ` | lists differ. The arrow points at the first differing item. Often an ordering problem |
| `Assert.Null() Failure` / `Assert.NotNull() Failure` | you returned something where nothing was expected, or the other way round |

## Reading a crash

An **exception** is the runtime saying "I cannot continue". The text after it is a **stack
trace**: the chain of method calls that led there, most recent first.

```text
System.NullReferenceException : Object reference not set to an instance of an object.
    at M01.SyntaxRefresh.Exercises.Basics.WordFrequency(String text) in .../Exercises/Basics.cs:21
    at M01.SyntaxRefresh.Tests.BasicsTests.Ex2_WordFrequency_counts_case_insensitively() in .../Tests/BasicsTests.cs:17
```

Read from the top and stop at the **first line that points into `Exercises/`**: that is your code,
and the number after the colon is the line. Lines mentioning `System.` or `Xunit.` are library
code; ignore them.

| Exception | Meaning | Look for |
| --- | --- | --- |
| `NotImplementedException: TODO` | a stub was called | the exercise is not written yet |
| `NullReferenceException` | you used `.something` on a variable that is `null` | which variable on that line can be `null`? |
| `IndexOutOfRangeException` / `ArgumentOutOfRangeException` | position does not exist | off-by-one: valid indexes are `0` to `Length - 1` |
| `KeyNotFoundException` | dictionary has no such key | use `TryGetValue` or check `ContainsKey` first |
| `InvalidCastException` | a value is not of the type you cast it to | check the real type with `is` |
| `FormatException` | text could not be converted, e.g. `int.Parse("abc")` | use `int.TryParse` |
| `InvalidOperationException: Sequence contains no elements` | `First()`, `Single()`, `Max()` on an empty list | use `FirstOrDefault()` or check `Any()` |
| `ObjectDisposedException` | used after it was closed | something left its `using` block too early |
| `InvalidOperationException: Unable to resolve service for type ...` | dependency injection cannot build something | a registration is missing (module 07) |
| `StackOverflowException` | a method calls itself forever | a recursion without a stopping condition, or a property that returns itself |

## The test hangs

If a test runs for more than a few seconds, stop it with `Ctrl+C`. Typical causes:

- a `while` loop whose condition never becomes false
- `.Result` or `.Wait()` on a task (module 04): use `await`
- waiting for a lock you already hold, or two locks taken in opposite orders (module 16)
- reading from a channel that nobody completes (modules 14 and 16)

## Using the debugger

A debugger pauses your program on a line you choose and lets you look inside. It replaces
guessing with seeing.

In Visual Studio Code with the C# Dev Kit:

1. Open the exercise file and click just left of a line number. A red dot appears: a **breakpoint**.
2. Open the **Testing** panel (the flask icon in the side bar). Find the failing test.
3. Right-click it and choose **Debug Test**. The program runs and stops at your red dot.
4. Hover over any variable to see its value. The **Variables** panel shows all of them.
5. Step through: **F10** runs the current line, **F11** steps into a method call, **F5** continues.

No debugger at hand? Print values instead. In a test project, use the test output helper, or
simply throw the value at yourself for a moment:

```csharp
throw new Exception($"count={count}, word='{word}'");   // temporary: shows up in the test output
```

## The tools do not work

| Symptom | Fix |
| --- | --- |
| `dotnet` is not recognized | install the .NET 10 SDK, then open a **new** terminal |
| "A compatible .NET SDK was not found" | the version in `global.json` is newer than the one installed. Install that SDK, or lower the version in `global.json` |
| `make` is not recognized (Windows) | use `.\course` instead, for example `.\course test 01` |
| `.\course` says scripts are disabled | run it through `course.cmd` (type `course test 01` in cmd), which bypasses the policy for this one script |
| Restore fails with network errors | the first build downloads packages and needs internet access. Behind a company proxy, ask for the NuGet proxy settings |
| Everything is red after pulling changes | `make rebuild` (Windows: `.\course rebuild`) clears old build output |
| The editor shows errors but `dotnet build` succeeds | restart the editor's language server: in VS Code, run "Developer: Reload Window" |
| A generator change has no effect (module 17) | rebuild, then reload the editor window |
| Tests pass alone but fail together | they share state. Look for `static` fields or a shared file or database |

## Asking a person later

When you do get to ask a colleague, a good question has four parts: what you are trying to do,
what you did, what you expected, and what happened instead (with the exact message). Writing those
four down often answers the question before you send it.
