using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace M23.ApisWebhooks.Exercises
{
    /// <summary>
    /// Proves who sent a webhook. Sender and receiver share a secret. The sender computes an
    /// HMAC-SHA256 over the timestamp and the body and puts it in a header:
    ///
    ///     X-Signature: t=1767225600,v1=5f2c...9a        (v1 = 64 lower-case hex characters)
    ///
    /// The signed bytes are: the timestamp as text, a dot, then the body bytes exactly as sent.
    /// </summary>
    public static class WebhookSignature
    {
        // EXERCISE 4a: Build the header value "t=<timestamp>,v1=<hex>" for a body.
        //   timestamp = seconds since 1970 (Unix time). The HMAC key is the secret as UTF-8 bytes.
        public static string Sign(byte[] body, string secret, long timestamp)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 4b: Check a received header. Return true only if ALL of this holds:
        //   - the header has the form t=<whole number>,v1=<text>   (anything else, or null: false)
        //   - the timestamp is at most `tolerance` away from `now`, in either direction
        //     (an old message that somebody recorded and sends again must be refused)
        //   - v1 equals the signature you compute yourself from body, secret and that timestamp,
        //     compared in a way that takes the same time whether the first or the last character
        //     differs (see FixedTimeEquals)
        public static bool IsValid(byte[] body, string header, string secret, DateTimeOffset now, TimeSpan tolerance)
        {
            throw new NotImplementedException("TODO");
        }

        // The HMAC itself: hash "<timestamp>." + body with the secret as key, as lower-case hex.
        private static string ComputeHex(byte[] body, string secret, long timestamp)
        {
            throw new NotImplementedException("TODO");
        }

        // Compares without stopping at the first difference, so that the time it takes tells an
        // attacker nothing about how many leading characters were right.
        private static bool FixedTimeEquals(string expected, string received)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
