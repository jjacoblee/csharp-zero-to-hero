#!/usr/bin/env python3
"""Write modules/NN-*/Solutions/README.md from the walkthrough scenes in visuals/sNN.py.

    python visuals/solutions_readme.py        (run with the Python that has manim installed)
"""
import glob, importlib, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import lib  # noqa: E402

for path in sorted(glob.glob(os.path.join(HERE, "s[0-9][0-9].py"))):
    nn = os.path.basename(path)[1:3]
    mod = importlib.import_module(os.path.basename(path)[:-3])
    scenes = sorted((c for n, c in vars(mod).items() if re.fullmatch(rf"S{nn}E\d+[a-z]?", n)),
                    key=lambda c: (int(re.search(r"E(\d+)", c.__name__).group(1)), c.__name__))
    sol = lib.solution_dir(nn)
    module_dir = glob.glob(os.path.join(lib.ROOT, "modules", f"{nn}-*"))[0]
    media = os.path.relpath(os.path.join(module_dir, "media"), sol).replace(os.sep, "/")
    up = os.path.relpath(module_dir, sol).replace(os.sep, "/")
    name = open(os.path.join(module_dir, "README.md"), encoding="utf-8").readline().lstrip("# ").strip()
    out = [f"# Solutions explained · {name}", "",
           "Come here **after** you have tried the exercise. Each solution is walked through line by line: the",
           "animation highlights one line at a time and shows the values while it runs, with a concrete example",
           "input. Below it you find the same steps as text, and the reasons the solution is written this way.",
           "",
           f"The concepts are explained in the [module README]({up}/README.md). The code is in this folder.", ""]
    last = None
    for c in scenes:
        key = c.__name__[4:]
        num = re.match(r"\d+", key).group(0)
        if num != last:
            out += [f"## Exercise {num}", ""]
            last = num
        title = c.title.split("·")[-1].strip()
        out += [f"### {title}", "", f"*{c.goal}*", "", f"![Line-by-line walkthrough of {title}]({media}/sol{key}.gif)", "",
                f"<sub>[Open as a video]({media}/sol{key}.mp4) to pause on any step.</sub>", "", "```csharp"]
        rows = c.source()
        out += rows + ["```", "", "| Lines | What happens | Values at that moment |", "| --- | --- | --- |"]
        for (i, j), text, values in c.located():
            span = f"{i + 1}" if i == j else f"{i + 1}–{j + 1}"
            vals = "<br>".join(f"`{v}`" for v in values.split("\n") if v)
            out.append(f"| {span} | {text.replace('|', '&#124;')} | {vals.replace('|', '&#124;')} |")
        out.append("")
        if c.why:
            out += ["**Why it is written this way**", ""] + [f"- {w}" for w in c.why] + [""]
    open(os.path.join(sol, "README.md"), "w", encoding="utf-8").write("\n".join(out))
    print("wrote", os.path.relpath(os.path.join(sol, "README.md"), lib.ROOT), len(scenes), "walkthroughs")
