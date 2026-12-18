using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using M34.LegacyCode.Support;

namespace M34.LegacyCode.Solutions
{
    /// <summary>
    /// A parallel run (GitHub calls theirs "Scientist"): every real request goes through the old code
    /// AND the new one. The old answer is the one used. The new answer is only compared, and every
    /// difference is kept, so after a week of real traffic you know whether the new code is right.
    /// Only for code without side effects: never print, book or send twice.
    /// </summary>
    public sealed class ParallelRun<TIn, TOut>
    {
        private readonly Func<TIn, TOut> _legacy;
        private readonly Func<TIn, TOut> _candidate;
        private readonly Func<TOut, TOut, bool> _same;
        private readonly int _maxSamples;
        private readonly List<Mismatch<TIn>> _mismatches = new List<Mismatch<TIn>>();

        public ParallelRun(Func<TIn, TOut> legacy, Func<TIn, TOut> candidate, Func<TOut, TOut, bool> same = null, int maxSamples = 100)
        {
            _legacy = legacy;
            _candidate = candidate;
            _same = same ?? ((x, y) => EqualityComparer<TOut>.Default.Equals(x, y));
            _maxSamples = maxSamples;
        }

        public int Runs { get; private set; }

        public int Matches { get; private set; }

        /// <summary>All differences seen (the first maxSamples of them are kept in Mismatches).</summary>
        public int MismatchCount { get; private set; }

        public IReadOnlyList<Mismatch<TIn>> Mismatches
        {
            get { return _mismatches; }
        }

        public double MatchRate
        {
            get { return Runs == 0 ? 0 : (double)Matches / Runs; }
        }

        // EXERCISE 6: Run both, return the old result, keep score.
        //   1. Run the old code and remember its result OR its exception.
        //   2. Run the new code the same way. Its exceptions are caught and NEVER reach the caller.
        //   3. They match when both returned results that _same says are equal, or both threw the
        //      same exception type. Count Runs and Matches.
        //   4. No match: count it; keep a Mismatch (input, Describe of each side) while fewer than
        //      maxSamples are kept.
        //   5. Return the old result. Or, if the old code threw, rethrow ITS exception unchanged
        //      (ExceptionDispatchInfo.Capture(error).Throw() keeps the original stack trace).
        public TOut Run(TIn input)
        {
            TOut legacyResult = default(TOut), candidateResult = default(TOut);
            Exception legacyError = null, candidateError = null;

            try { legacyResult = _legacy(input); }
            catch (Exception error) { legacyError = error; }

            try { candidateResult = _candidate(input); }
            catch (Exception error) { candidateError = error; }

            bool match;
            if (legacyError != null || candidateError != null)
            {
                match = legacyError != null && candidateError != null
                    && legacyError.GetType() == candidateError.GetType();
            }
            else
            {
                match = _same(legacyResult, candidateResult);
            }

            Runs++;
            if (match) Matches++;
            else
            {
                MismatchCount++;
                if (_mismatches.Count < _maxSamples)
                {
                    var legacy = Describe(legacyResult, legacyError);
                    var candidate = Describe(candidateResult, candidateError);
                    _mismatches.Add(new Mismatch<TIn>(input, legacy, candidate));
                }
            }

            if (legacyError != null) ExceptionDispatchInfo.Capture(legacyError).Throw();
            return legacyResult;
        }

        /// <summary>"threw InvalidOperationException", the value's text, or "null".</summary>
        public static string Describe(TOut result, Exception error)
        {
            if (error != null) return "threw " + error.GetType().Name;
            return result == null ? "null" : result.ToString();
        }
    }
}
