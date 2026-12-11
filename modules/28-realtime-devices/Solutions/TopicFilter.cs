namespace M28.Devices.Solutions
{
    /// <summary>
    /// MQTT topics are paths like "plant1/line3/press7/temperature". A subscriber gives a FILTER,
    /// which may contain wildcards, and receives every message whose topic matches it.
    /// </summary>
    public static class TopicFilter
    {
        // EXERCISE 1: Does the topic match the filter? Split both at '/' into levels and compare
        // level by level.
        //   - An ordinary filter level must equal the topic level exactly (upper and lower case matter).
        //   - "+" matches exactly ONE level, whatever it is.
        //   - "#" matches everything from here on, including nothing: "a/#" matches "a", "a/b"
        //     and "a/b/c". It is only valid as the LAST level; anywhere else nothing matches.
        //   - Without "#" the number of levels must be the same.
        //   - A topic that starts with "$" (the broker's own topics, like "$SYS/uptime") is not
        //     matched by a filter whose FIRST level is "+" or "#".
        public static bool Matches(string filter, string topic)
        {
            var filterLevels = filter.Split('/');
            var topicLevels = topic.Split('/');

            if (topic.StartsWith("$") && (filterLevels[0] == "+" || filterLevels[0] == "#")) return false;

            for (var i = 0; i < filterLevels.Length; i++)
            {
                if (filterLevels[i] == "#") return i == filterLevels.Length - 1;
                if (i >= topicLevels.Length) return false;
                if (filterLevels[i] != "+" && filterLevels[i] != topicLevels[i]) return false;
            }

            return filterLevels.Length == topicLevels.Length;
        }
    }
}
