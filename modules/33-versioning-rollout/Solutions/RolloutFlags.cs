using System;
using System.Collections.Generic;
using M33.RunningPlant.Support;

namespace M33.RunningPlant.Solutions
{
    /// <summary>
    /// Turns a new feature on for one line, then one plant, then everyone, without a release: the
    /// code is already installed everywhere, switched off. And off again in seconds if it misbehaves.
    /// </summary>
    public sealed class RolloutFlags
    {
        private readonly Dictionary<string, FlagRule> _rules = new Dictionary<string, FlagRule>(StringComparer.OrdinalIgnoreCase);

        public void Define(string feature, FlagRule rule)
        {
            _rules[feature] = rule;
        }

        public bool IsOn(string feature, string plant, string line)
        {
            return Decide(feature, plant, line).On;
        }

        // EXERCISE 4: Is the feature on for this line of this plant, and why? The first rule that applies wins:
        //   1. Unknown feature: off (UnknownFeature). A typo in a flag name must not switch anything on.
        //   2. Kill switch: off (KillSwitch), whatever the overrides say.
        //   3. An override for this exact line: that (LineOverride).
        //   4. An override for this plant: that (PlantOverride).
        //   5. The global default (GlobalDefault).
        public FlagDecision Decide(string feature, string plant, string line)
        {
            FlagRule rule;
            if (!_rules.TryGetValue(feature, out rule)) return new FlagDecision(false, FlagReason.UnknownFeature);
            if (rule.Killed) return new FlagDecision(false, FlagReason.KillSwitch);

            bool on;
            if (rule.TryGetLine(plant, line, out on)) return new FlagDecision(on, FlagReason.LineOverride);
            if (rule.TryGetPlant(plant, out on)) return new FlagDecision(on, FlagReason.PlantOverride);
            return new FlagDecision(rule.GlobalDefault, FlagReason.GlobalDefault);
        }
    }
}
