using System;
using System.Collections.Generic;
using System.Globalization;
using M29.Operations.Support;

namespace M29.Operations.Solutions
{
    /// <summary>
    /// The same program runs on a developer PC, a test server and three plants. What differs is
    /// configuration, and it comes in layers: defaults in code, a file, environment variables,
    /// the command line. A later layer overrides an earlier one, key by key.
    /// </summary>
    public sealed class LayeredSettings
    {
        private readonly List<Dictionary<string, string>> _layers = new List<Dictionary<string, string>>();

        /// <summary>Given: the layers from the WEAKEST (defaults) to the STRONGEST (command line).</summary>
        public LayeredSettings(params IDictionary<string, string>[] layers)
        {
            foreach (var layer in layers)
            {
                _layers.Add(new Dictionary<string, string>(layer, StringComparer.OrdinalIgnoreCase));
            }
        }

        // EXERCISE 3a: Find the value of a key. Look through _layers from the LAST to the first;
        // the first layer that contains the key wins. Found -> true. In no layer -> value = null, false.
        public bool TryGet(string key, out string value)
        {
            for (var i = _layers.Count - 1; i >= 0; i--)
            {
                if (_layers[i].TryGetValue(key, out value)) return true;
            }

            value = null;
            return false;
        }

        // EXERCISE 3b: A setting the program cannot run without. Missing, or only white space ->
        // ConfigurationException whose message contains the key. Otherwise return the value.
        public string GetRequired(string key)
        {
            string value;
            if (!TryGet(key, out value) || string.IsNullOrWhiteSpace(value))
            {
                throw new ConfigurationException("The required setting '" + key + "' is missing.");
            }

            return value;
        }

        // EXERCISE 3c: A whole number with a default.
        //   - The key is in no layer -> return defaultValue.
        //   - int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number) works -> return number.
        //   - Otherwise -> ConfigurationException whose message contains the key AND the bad value.
        public int GetInt(string key, int defaultValue)
        {
            string value;
            if (!TryGet(key, out value)) return defaultValue;

            int number;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number)) return number;

            throw new ConfigurationException("The setting '" + key + "' must be a whole number, but is '" + value + "'.");
        }
    }
}
