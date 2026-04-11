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
}
