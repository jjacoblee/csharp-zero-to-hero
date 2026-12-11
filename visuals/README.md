# Visuals

The animations in this course are made with [Manim Community](https://www.manim.community/), the
open-source animation engine. There are two kinds, and they have different jobs:

| Kind | Where you see it | What it shows |
| --- | --- | --- |
| **Concept clip** (`media/exN`) | the module `README.md`, above each exercise | the idea behind the exercise, with pictures and no solution code. The harder exercises have longer clips in several parts (the problem, the idea, a run-through, what to remember) |
| **Solution walkthrough** (`media/solN`) | `Solutions/README.md` in each module | the reference solution, one highlighted line at a time, with the values at that moment and a sentence about what happens |

Every clip exists twice: as a `.gif` that the README embeds and as an `.mp4` video you can pause
and scrub.

| File | What it is |
| --- | --- |
| `lib.py` | a small toolkit: the dark frame, captions, code blocks, boxes, arrows, timelines; `Ex` (a short concept clip), `Deep` (a longer one in parts) and `Sol` (a solution walkthrough) |
| `mNN.py` | the concept clips of module NN, one class per exercise (`M07E3` = module 07, exercise 3) |
| `sNN.py` | the solution walkthroughs of module NN (`S07E3a`, `S07E3b` = exercise 3, parts a and b). Each one names a member of the reference solution; the code is read from the `Solutions/` folder, so it cannot drift from the real code |
| `solutions_readme.py` | writes every `Solutions/README.md` from the `sNN.py` files (code, step table, reasons) |
| `render.sh` | renders scenes and writes `modules/NN-*/media/*.gif` and `*.mp4` |
| `trailer.py`, `render_trailer.sh` | the banner and the trailer at the top of the repository README; `visuals/render_trailer.sh` writes `docs/media/banner.png`, `trailer.gif` and `trailer.mp4` |
| `out/` | Manim's original `.mp4` renders, created when you render (not committed) |

## Render them yourself

```bash
python -m venv .venv && source .venv/bin/activate      # Windows: .venv\Scripts\activate
pip install manim                                      # needs Python 3.10+, cairo, pango and ffmpeg
# also install gifsicle (brew install gifsicle / apt install gifsicle / scoop install gifsicle)

visuals/render.sh                      # everything (about an hour)
visuals/render.sh 07                   # one module, both kinds
visuals/render.sh 07 M07E3             # one clip
FILES=s07.py visuals/render.sh 07      # only the solution walkthroughs of one module
python visuals/solutions_readme.py     # rewrite the Solutions READMEs after editing an sNN.py
```

If you change a reference solution, render its walkthrough again and re-run
`solutions_readme.py`: a step refers to a line by a piece of its text, and the script stops with a
clear message when that text no longer exists.

Manim's own installation guide covers the system packages for each operating system:
https://docs.manim.community/en/stable/installation.html

You do not need any of this to take the course. It is here so the pictures can be fixed or
extended like any other code.
