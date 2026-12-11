using System;
using System.Threading.Tasks;
using M24.Resilience.Support;

namespace M24.Resilience.Solutions
{
    /// <summary>
    /// The SERVER side of the Idempotency-Key header from module 23: makes any "create" or "do"
    /// operation safe to receive twice.
    /// </summary>
    public sealed class IdempotentEndpoint
    {
        private readonly IIdempotencyStore _store;

        public IdempotentEndpoint(IIdempotencyStore store)
        {
            _store = store;
        }

        // EXERCISE 5: `key` is the Idempotency-Key header, `body` the request body, `action` the
        //   real work (for example: create the order). Decide in this order:
        //   1. key is null or empty                   -> 400, body "Idempotency-Key is required"
        //                                                (nothing is stored, action does not run)
        //   2. _store.TryBegin(key, Fingerprint.Of(body)) returns a record: the key is known.
        //        a. its Fingerprint differs from ours -> 422, body "Idempotency-Key was used with a different request"
        //        b. its Response is null              -> 409, body "The first request with this key is still running"
        //        c. otherwise                         -> that stored Response, unchanged
        //      In all three cases action does NOT run.
        //   3. TryBegin returned null: the key is ours. Run action.
        //        - it returns a status below 500      -> _store.Complete(key, response), return it
        //        - it returns 500 or above            -> _store.Abandon(key), return it
        //        - it throws                          -> _store.Abandon(key), let the exception through
        //      (after Abandon, a retry with the same key runs the work again)
        public async Task<StoredResponse> HandleAsync(string key, string body, Func<Task<StoredResponse>> action)
        {
            if (string.IsNullOrEmpty(key)) return new StoredResponse(400, "Idempotency-Key is required");

            var fingerprint = Fingerprint.Of(body);
            var existing = _store.TryBegin(key, fingerprint);

            if (existing != null)
            {
                if (existing.Fingerprint != fingerprint) return new StoredResponse(422, "Idempotency-Key was used with a different request");
                if (existing.Response == null) return new StoredResponse(409, "The first request with this key is still running");
                return existing.Response;
            }

            StoredResponse response;
            try
            {
                response = await action().ConfigureAwait(false);
            }
            catch
            {
                _store.Abandon(key);
                throw;
            }

            if (response.StatusCode >= 500)
            {
                _store.Abandon(key);
            }
            else
            {
                _store.Complete(key, response);
            }

            return response;
        }
    }
}
