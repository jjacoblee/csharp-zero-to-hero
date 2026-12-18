using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using M32.FailSafe.Support;

namespace M32.FailSafe.Solutions
{
    /// <summary>
    /// Who changed what, when, from what to what, and why. Append only. Each entry includes the
    /// hash of the one before it, so changing or deleting an old entry breaks every hash after it:
    /// the trail cannot be edited quietly. Regulated plants (food, pharma: FDA 21 CFR Part 11) must
    /// keep exactly this kind of record.
    /// </summary>
    public sealed class AuditTrail
    {
        private readonly IAuditStore _store;
        private readonly IWallClock _clock;
        private readonly object _gate = new object();

        public AuditTrail(IAuditStore store, IWallClock clock)
        {
            _store = store;
            _clock = clock;
        }

        /// <summary>SHA-256 over all fields and the previous hash, as lowercase hex. Written for you.</summary>
        public static string HashOf(long number, DateTimeOffset atUtc, string user, string tag, string oldValue, string newValue, string reason, string previousHash)
        {
            var text = string.Join("\n", number.ToString(CultureInfo.InvariantCulture), atUtc.ToString("o", CultureInfo.InvariantCulture), user, tag, oldValue, newValue, reason, previousHash);
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var hex = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }

        // EXERCISE 6a: Record one change.
        //   - user or reason null or blank: ArgumentException. Every change has a who and a why.
        //   - number = entries so far + 1; previous = the last entry's Hash, or "" for the first.
        //   - at = the wall clock's UtcNow; hash = HashOf(...all of it...).
        //   - Add the new AuditEntry to the store and return it. Hold the lock throughout, so two
        //     changes at once cannot both become number 7.
        public AuditEntry Append(string user, string tag, string oldValue, string newValue, string reason)
        {
            if (string.IsNullOrWhiteSpace(user)) throw new ArgumentException("A change needs a user.");
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("A change needs a reason.");

            lock (_gate)
            {
                var all = _store.All();
                var number = all.Count + 1;
                var previous = all.Count == 0 ? "" : all[all.Count - 1].Hash;
                var at = _clock.UtcNow;
                var hash = HashOf(number, at, user, tag, oldValue, newValue, reason, previous);

                var entry = new AuditEntry(number, at, user, tag, oldValue, newValue, reason, previous, hash);
                _store.Add(entry);
                return entry;
            }
        }

        // EXERCISE 6b: Check the whole chain. Return the index (0-based) of the first bad entry, or -1.
        //   Walk the entries in order, with expected = "" at the start. Entry i is bad when:
        //     - its Number is not i + 1 (one was removed or inserted), or
        //     - its PreviousHash is not 'expected', or
        //     - its Hash is not HashOf(its own fields and PreviousHash) (it was edited).
        //   Then expected = its Hash.
        public int Verify()
        {
            var all = _store.All();
            var expected = "";
            for (var i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e.Number != i + 1) return i;
                if (e.PreviousHash != expected) return i;
                var recomputed = HashOf(e.Number, e.AtUtc, e.User, e.Tag, e.OldValue, e.NewValue, e.Reason, e.PreviousHash);
                if (e.Hash != recomputed) return i;
                expected = e.Hash;
            }

            return -1;
        }
    }
}
