using System;
using UnityEngine;

namespace CustomLogger
{
    public class LogEntry
    {
        public string    Timestamp;        // Formatted display time  "HH:mm:ss.fff"
        public string    Message;          // Log text
        public string    StackTrace;       // Full stack trace (can be null)
        public LogType   NativeType;       // Unity's original LogType
        public CustomLevel CustomLevel;    // Resolved severity
        public string    SourceTag;        // e.g. "[UI]", "[UNITY]"
        public Color     SourceColor;      // Tint from matching SourceRule
        public int       CollapseCount;    // Aggregation repeat counter
        public string    FilePath;         // Normalized path (empty = unknown)
        public int       LineNumber;       // 0 = unknown
        public bool      IsExpanded;       // UI expand/collapse state
        public bool      SemanticSortEnabled = true;
        public int       AggregationHash;  // Hash of Message + cleaned StackTrace
        public long      SequenceId;       // Monotonic insertion order
        public DateTime  RawTimestamp;     // For sorting
        public string    CustomTag;        //Тэг сообщения для мягкой фильтрации (например, "Init")
    }
}
