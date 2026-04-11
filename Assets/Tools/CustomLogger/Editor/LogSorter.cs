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
            return x.RawTimestamp.CompareTo(y.RawTimestamp);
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

            if (!xSemantic && !ySemantic)
                return x.RawTimestamp.CompareTo(y.RawTimestamp);

            if (xSemantic && !ySemantic)
            {
                int timeCompare = x.RawTimestamp.CompareTo(y.RawTimestamp);
                return timeCompare != 0 ? timeCompare : -1;
            }

            if (!xSemantic && ySemantic)
            {
                int timeCompare = x.RawTimestamp.CompareTo(y.RawTimestamp);
                return timeCompare != 0 ? timeCompare : 1;
            }

            int levelCompare = y.CustomLevel.CompareTo(x.CustomLevel);
            if (levelCompare != 0)
                return levelCompare;

            return x.RawTimestamp.CompareTo(y.RawTimestamp);
        }
    }
}
