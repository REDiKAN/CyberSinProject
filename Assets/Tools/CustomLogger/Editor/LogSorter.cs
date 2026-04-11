using System.Collections.Generic;

namespace CustomLogger.Editor
{
    /// <summary>
    /// Sorts log entries by timestamp ascending (oldest first — standard console convention).
    /// Applied once after RebuildViewLogs(); never called every frame.
    /// </summary>
    public sealed class LogSorter : IComparer<LogEntry>
    {
        public static readonly LogSorter Default = new LogSorter();

        public int Compare(LogEntry x, LogEntry y)
        {
            if (x == null && y == null) return  0;
            if (x == null)              return  1;
            if (y == null)              return -1;

            int timeCompare = x.RawTimestamp.CompareTo(y.RawTimestamp);
            if (timeCompare != 0)
                return timeCompare;

            return x.SequenceId.CompareTo(y.SequenceId);
        }
    }

    public sealed class SemanticLogSorter : IComparer<LogEntry>
    {
        public static readonly SemanticLogSorter Default = new SemanticLogSorter();

        public int Compare(LogEntry x, LogEntry y)
        {
            if (x == null && y == null) return  0;
            if (x == null)              return  1;
            if (y == null)              return -1;

            bool xSemantic = x.SemanticSortEnabled;
            bool ySemantic = y.SemanticSortEnabled;

            if (xSemantic && ySemantic)
            {
                int levelCompare = y.CustomLevel.CompareTo(x.CustomLevel);
                if (levelCompare != 0)
                    return levelCompare;

                int timeCompare = x.RawTimestamp.CompareTo(y.RawTimestamp);
                if (timeCompare != 0)
                    return timeCompare;

                return x.SequenceId.CompareTo(y.SequenceId);
            }

            int timeCompareFallback = x.RawTimestamp.CompareTo(y.RawTimestamp);
            if (timeCompareFallback != 0)
                return timeCompareFallback;

            return x.SequenceId.CompareTo(y.SequenceId);
        }
    }
}
