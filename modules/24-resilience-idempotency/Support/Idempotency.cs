using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace M24.Resilience.Support
{
    /// <summary>What an endpoint answered: enough to give the same answer again later.</summary>
    public sealed class StoredResponse
    {
        public StoredResponse(int statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }

        public int StatusCode { get; }

        public string Body { get; }
    }

    /// <summary>What the store knows about one idempotency key.</summary>
    public sealed class IdempotencyRecord
    {
        public IdempotencyRecord(string fingerprint, StoredResponse response)
        {
            Fingerprint = fingerprint;
            Response = response;
        }

        /// <summary>A hash of the request that first used this key.</summary>
        public string Fingerprint { get; }

        /// <summary>The finished answer, or null while the first request is still being processed.</summary>
        public StoredResponse Response { get; }
    }

    /// <summary>
    /// Remembers idempotency keys. In production this is a table with a UNIQUE key on the
    /// idempotency key, so that TryBegin is one atomic INSERT (see the module README).
    /// </summary>
    public interface IIdempotencyStore
    {
        /// <summary>
        /// Atomically claims the key. Returns null when the key was unknown: it is now recorded
        /// as "in progress" with this fingerprint, and the caller must later call Complete or
        /// Abandon. Returns the existing record when the key was already there.
        /// </summary>
        IdempotencyRecord TryBegin(string key, string fingerprint);

        /// <summary>Stores the answer for a key that this caller claimed.</summary>
        void Complete(string key, StoredResponse response);

        /// <summary>Forgets a key that this caller claimed, so that a retry can run the work again.</summary>
        void Abandon(string key);
    }

    public sealed class InMemoryIdempotencyStore : IIdempotencyStore
    {
        private readonly Dictionary<string, IdempotencyRecord> _records = new Dictionary<string, IdempotencyRecord>();

        public int Count
        {
            get { lock (_records) return _records.Count; }
        }

        public IdempotencyRecord TryBegin(string key, string fingerprint)
        {
            lock (_records)
            {
                if (_records.TryGetValue(key, out var existing)) return existing;
                _records[key] = new IdempotencyRecord(fingerprint, null);
                return null;
            }
        }

        public void Complete(string key, StoredResponse response)
        {
            lock (_records)
            {
                _records[key] = new IdempotencyRecord(_records[key].Fingerprint, response);
            }
        }

        public void Abandon(string key)
        {
            lock (_records) _records.Remove(key);
        }
    }

    public static class Fingerprint
    {
        /// <summary>A SHA-256 hash of the text, as hex. Same text, same fingerprint.</summary>
        public static string Of(string text)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
