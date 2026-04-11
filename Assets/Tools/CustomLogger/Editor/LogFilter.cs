using System;
using System.Collections.Generic;

namespace CustomLogger.Editor
{
    /// <summary>
    /// Holds active filter criteria and evaluates individual log entries.
    /// The filter never allocates during Match(); all mutation is explicit.
    /// </summary>
    public sealed class LogFilter
    {
        /// <summary>When empty, all source tags pass.</summary>
        public HashSet<string>      ActiveSourceTags { get; } = new HashSet<string>();

        /// <summary>When empty, all levels pass.</summary>
        public HashSet<CustomLevel> ActiveLevels     { get; } = new HashSet<CustomLevel>();

        /// <summary>Case-insensitive substring search. Empty = no text filter.</summary>
        public string SearchText { get; set; } = string.Empty;

        /// <summary>
        /// Returns true if <paramref name="entry"/> passes all active filter criteria.
        /// </summary>
        public bool Match(LogEntry entry)
        {
            if (ActiveSourceTags.Count > 0 && !ActiveSourceTags.Contains(entry.SourceTag))
                return false;

            if (ActiveLevels.Count > 0 && !ActiveLevels.Contains(entry.CustomLevel))
                return false;

            if (!string.IsNullOrEmpty(SearchText))
            {
                // IndexOf avoids .NET Standard 2.1 String.Contains(string, StringComparison) dependency.
                bool inMessage = entry.Message != null &&
                                 entry.Message.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;
                bool inTag     = entry.SourceTag != null &&
                                 entry.SourceTag.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

                if (!inMessage && !inTag)
                    return false;
            }

            return true;
        }
    }
}
