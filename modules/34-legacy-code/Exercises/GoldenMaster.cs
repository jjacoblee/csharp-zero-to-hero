using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using M34.LegacyCode.Support;

namespace M34.LegacyCode.Exercises
{
    /// <summary>
    /// A golden master (also called a characterization or approval test): run the old code over many
    /// inputs, save everything it produced, and compare every later run with that saved copy. It does
    /// not say what the code SHOULD do. It says what it DOES, so you notice the moment that changes.
    /// </summary>
    public static class GoldenMaster
    {
        // EXERCISE 1a: Record what the code does for every input, as text.
        //   - One block per input: "== " + describe(input), then the output's lines.
        //   - Outputs may contain "\n": every line goes in as it is, so a diff can point at it.
        //   - The code throws: the block holds "threw <ExceptionType>: <message>". An exception is
        //     behaviour too, and the golden master must record it.
        //   - Lines end with "\n", also the last one.
        public static string Record<T>(IEnumerable<T> inputs, Func<T, string> run, Func<T, string> describe)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 1b: Compare an approved snapshot with a new one, input by input.
        //   Blocks (below) splits a snapshot into one block per input: its heading (without "== ")
        //   and its output lines. Compare the blocks with the same heading, so one extra line in one
        //   label does not make every later line look different. Equal snapshots: an empty list.
        //   - A heading in approved but not in received:  "<heading>: missing"
        //   - A heading only in received:                 "<heading>: new input"
        //   - Same heading, compare the lines in order, numbered from 1 within the block:
        //       "<heading>, line 3: expected 'W: 2.0 KG' but got 'W: 2 KG'"
        //       "<heading>, line 5: expected 'SVC: INTL' but it is missing"
        //       "<heading>, line 5: unexpected 'SSCC: 040123450000010022'"
        //   Report in the approved snapshot's order, then the new inputs.
        public static IReadOnlyList<string> Compare(string approved, string received)
        {
            throw new NotImplementedException("TODO");
        }

        /// <summary>One block per "== " heading: the heading without "== ", and the lines below it.</summary>
        public static List<SnapshotBlock> Blocks(string snapshot)
        {
            var blocks = new List<SnapshotBlock>();
            foreach (var line in Lines(snapshot))
            {
                if (line.StartsWith("== ")) blocks.Add(new SnapshotBlock(line.Substring(3)));
                else if (blocks.Count == 0) blocks.Add(new SnapshotBlock("") { Lines = { line } });
                else blocks[blocks.Count - 1].Lines.Add(line);
            }

            return blocks;
        }

        /// <summary>The lines of a snapshot. The "\n" after the last line does not make an extra empty one.</summary>
        public static string[] Lines(string snapshot)
        {
            var lines = snapshot.Split('\n');
            return snapshot.EndsWith("\n") ? lines.Take(lines.Length - 1).ToArray() : lines;
        }
    }
}
