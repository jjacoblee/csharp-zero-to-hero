using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace M23.ApisWebhooks.Solutions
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
            return "t=" + timestamp.ToString(CultureInfo.InvariantCulture) + ",v1=" + ComputeHex(body, secret, timestamp);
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
            if (header == null) return false;

            string timestampText = null;
            string received = null;
            foreach (var part in header.Split(','))
            {
                var pair = part.Split(new[] { '=' }, 2);
                if (pair.Length != 2) return false;
                if (pair[0] == "t") timestampText = pair[1];
                if (pair[0] == "v1") received = pair[1];
            }

            if (timestampText == null || received == null) return false;
            if (!long.TryParse(timestampText, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)) return false;

            var age = now.ToUnixTimeSeconds() - timestamp;
            if (Math.Abs(age) > tolerance.TotalSeconds) return false;

            var expected = ComputeHex(body, secret, timestamp);
            return FixedTimeEquals(expected, received);
        }

        // The HMAC itself: hash "<timestamp>." + body with the secret as key, as lower-case hex.
        private static string ComputeHex(byte[] body, string secret, long timestamp)
        {
            var prefix = Encoding.UTF8.GetBytes(timestamp.ToString(CultureInfo.InvariantCulture) + ".");
            var signed = new byte[prefix.Length + body.Length];
            Buffer.BlockCopy(prefix, 0, signed, 0, prefix.Length);
            Buffer.BlockCopy(body, 0, signed, prefix.Length, body.Length);

            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                var hash = hmac.ComputeHash(signed);
                var hex = new StringBuilder(hash.Length * 2);
                foreach (var b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }

        // Compares without stopping at the first difference, so that the time it takes tells an
        // attacker nothing about how many leading characters were right.
        private static bool FixedTimeEquals(string expected, string received)
        {
            if (expected.Length != received.Length) return false;

            var difference = 0;
            for (var i = 0; i < expected.Length; i++)
            {
                difference |= expected[i] ^ received[i];
            }

            return difference == 0;
        }
    }
}
