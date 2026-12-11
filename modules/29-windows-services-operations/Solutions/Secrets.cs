using System;
using System.Collections.Generic;
using M29.Operations.Support;

namespace M29.Operations.Solutions
{
    /// <summary>
    /// Two rules for passwords and keys: they are not in the configuration file, and they are
    /// not in the log. The file holds a REFERENCE ("secret:ErpPassword"); the value comes from
    /// a protected store at run time. And anything that may contain a secret is cleaned before
    /// it is written anywhere.
    /// </summary>
    public static class Secrets
    {
        private const string Prefix = "secret:";

        private static readonly HashSet<string> SensitiveKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Password", "Pwd", "AccountKey", "SharedAccessKey", "ApiKey",
        };

        // EXERCISE 4a: Turn a configured value into the real one.
        //   - null, or not starting with "secret:" (exactly so, StringComparison.Ordinal) -> return it unchanged.
        //   - Otherwise the rest after the prefix is the secret's name. Ask the store.
        //     Found -> return the secret. Not found -> SecretNotFoundException(name).
        public static string Resolve(string configured, ISecretStore store)
        {
            if (configured == null || !configured.StartsWith(Prefix, StringComparison.Ordinal)) return configured;

            var name = configured.Substring(Prefix.Length);

            string secret;
            if (!store.TryGet(name, out secret)) throw new SecretNotFoundException(name);

            return secret;
        }

        // EXERCISE 4b: Make a connection string safe to log. It is a list of key=value parts
        // separated by ';'. For every part whose key (the text before the first '=', trimmed) is
        // in SensitiveKeys, replace the value with "***". Leave everything else exactly as it is,
        // including parts without '='. Join the parts with ';' again. null -> null.
        public static string Redact(string connectionString)
        {
            if (connectionString == null) return null;

            var parts = connectionString.Split(';');

            for (var i = 0; i < parts.Length; i++)
            {
                var equals = parts[i].IndexOf('=');
                if (equals < 0) continue;

                var key = parts[i].Substring(0, equals);
                if (SensitiveKeys.Contains(key.Trim())) parts[i] = key + "=***";
            }

            return string.Join(";", parts);
        }
    }
}
