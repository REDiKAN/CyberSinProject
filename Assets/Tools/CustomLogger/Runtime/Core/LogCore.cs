using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace CustomLogger
{
    /// <summary>
    /// Thread-safe log pipeline.
    ///
    /// Flow:
    ///   Application.logMessageReceivedThreaded (any thread)
    ///     → ConcurrentQueue
    ///     → ProcessQueue() called on the main thread (by EditorBridge or RuntimeBridge)
    ///     → RawLogs  →  RebuildViewLogs()  →  ViewLogs
    ///     → OnLogsUpdated event → UI refresh
    /// </summary>
    public static class LogCore
    {
        // ------------------------------------------------------------------ //
        // Public data
        // ------------------------------------------------------------------ //

        public static List<LogEntry> RawLogs  { get; } = new List<LogEntry>();
        public static List<LogEntry> ViewLogs { get; } = new List<LogEntry>();

        // ------------------------------------------------------------------ //
        // Events
        // ------------------------------------------------------------------ //

        public static event Action OnLogsUpdated;
        public static event Action OnErrorReceived;

        // ------------------------------------------------------------------ //
        // Private state
        // ------------------------------------------------------------------ //

        // Written from any thread, read on main thread only.
        private static ConcurrentQueue<LogEntry> _queue = new ConcurrentQueue<LogEntry>();

        // Aggregation cache: AggregationHash -> first LogEntry with that hash.
        private static readonly Dictionary<int, LogEntry> _aggregationCache = new Dictionary<int, LogEntry>();

        // Cached config reference; populated on main thread in Initialize().
        // Reading from background thread is safe for reference reads on x86/x64.
        private static LogConfig _configCache;

        // Monotonic insertion id to preserve order between log entries.
        private static long _nextSequenceId;

        // Regex compiled once at class load time — safe for multi-threaded use.
        private static readonly Regex _fileLineParser = new Regex(
            @"in (.+\.cs):(\d+)",
            RegexOptions.Compiled | RegexOptions.Multiline);

        private static readonly Regex _unityStyleFileLineParser = new Regex(
            @"\((Assets/.+\.cs):(\d+)\)",
            RegexOptions.Compiled | RegexOptions.Multiline);

        private static readonly Regex _messageFileLineParser = new Regex(
            @"(Assets/.+\.cs):(\d+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex _messageFilePathParser = new Regex(
            @"(Assets/.+\.cs)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex _lineNumberStripper = new Regex(
            @":\d+",
            RegexOptions.Compiled);

        // ------------------------------------------------------------------ //
        // Initialization
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Subscribes to Unity's log event and resets all state.
        /// Called automatically on main thread at subsystem registration (Editor + Dev builds).
        /// Safe to call multiple times — unsubscribes before re-subscribing.
        /// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Initialize()
        {
            // Unsubscribe first to avoid duplicate registration on domain-reload-less Enter Play Mode.
            Application.logMessageReceivedThreaded -= OnLogMessageReceived;

            // Reset queues and storage.
            _queue = new ConcurrentQueue<LogEntry>();
            RawLogs.Clear();
            ViewLogs.Clear();
            _aggregationCache.Clear();
            _nextSequenceId = 0;

            // Cache config on the main thread so the background callback never calls Resources.Load.
            _configCache = LogConfig.Instance;
            _configCache?.CompileRules();

            Application.logMessageReceivedThreaded += OnLogMessageReceived;
        }
#endif

        // ------------------------------------------------------------------ //
        // Background-thread log handler
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Direct log injection for cases where we have explicit file/line info.
        /// Called from CUL methods to bypass Application.logMessageReceivedThreaded.
        /// Note: Supports CUL-style messages with prefixes ([SUCCESS], [SLOG], etc).
        /// </summary>
        public static void LogDirect(string message, string stackTrace, UnityEngine.Object context = null)
        {
            LogDirect(message, stackTrace, LogType.Log, context);
        }

        /// <summary>
        /// Direct log injection with explicit LogType.
        /// </summary>
        public static void LogDirect(string message, string stackTrace, LogType nativeType, UnityEngine.Object context = null)
        {
            var config = _configCache;
            if (config == null) return;

            // Determine CustomLevel by LogType and message analysis
            CustomLevel customLevel = ResolveLevelFromDirect(message, nativeType);
            
            // MinLogLevel guard
            if (customLevel < config.MinLogLevel) return;

            var now = DateTime.Now;

            var entry = new LogEntry
            {
                Message        = message,
                StackTrace     = stackTrace,
                NativeType     = nativeType,
                CustomLevel    = customLevel,
                RawTimestamp   = now,
                Timestamp      = now.ToString("HH:mm:ss.fff"),
                CollapseCount  = 1,
                SequenceId     = Interlocked.Increment(ref _nextSequenceId),
            };

            EnqueueEntry(entry, message, stackTrace, config);
        }

        private static CustomLevel ResolveLevelFromDirect(string message, LogType nativeType)
        {
            // First check LogType
            switch (nativeType)
            {
                case LogType.Error:
                case LogType.Exception:
                case LogType.Assert:
                    return CustomLevel.Error;

                case LogType.Warning:
                    return CustomLevel.Warn;

                default:
                    // For Log type, check message prefix
                    if (!string.IsNullOrEmpty(message))
                    {
                        if (message.StartsWith("[SUCCESS]")) return CustomLevel.Success;
                        if (message.StartsWith("[SLOG]"))    return CustomLevel.SLog;
                    }
                    return CustomLevel.Log;
            }
        }

        private static CustomLevel DetermineLevel(string message)
        {
            if (string.IsNullOrEmpty(message)) return CustomLevel.Log;
            
            if (message.StartsWith("[SUCCESS]")) return CustomLevel.Success;
            if (message.StartsWith("[SLOG]"))    return CustomLevel.SLog;
            return CustomLevel.Log;
        }

        private static void OnLogMessageReceived(string message, string stackTrace, LogType nativeType)
        {
            var config = _configCache;
            if (config == null) return;

            var customLevel = ResolveLevel(message, nativeType, config);

            // MinLogLevel guard (higher enum value = more severe; filter drops entries below threshold).
            if (customLevel < config.MinLogLevel) return;

            var now = DateTime.Now;

            var entry = new LogEntry
            {
                Message        = message,
                StackTrace     = stackTrace,
                NativeType     = nativeType,
                CustomLevel    = customLevel,
                RawTimestamp   = now,
                Timestamp      = now.ToString("HH:mm:ss.fff"),
                CollapseCount  = 1,
                SequenceId     = Interlocked.Increment(ref _nextSequenceId),
            };

            EnqueueEntry(entry, message, stackTrace, config);
        }

        public static void ImportExistingLog(string message, string stackTrace, LogType nativeType)
        {
            var config = _configCache;
            if (config == null) return;

            var customLevel = ResolveLevel(message, nativeType, config);
            if (customLevel < config.MinLogLevel) return;

            var now = DateTime.Now;
            var entry = new LogEntry
            {
                Message        = message,
                StackTrace     = stackTrace,
                NativeType     = nativeType,
                CustomLevel    = customLevel,
                RawTimestamp   = now,
                Timestamp      = now.ToString("HH:mm:ss.fff"),
                CollapseCount  = 1,
                SequenceId     = Interlocked.Increment(ref _nextSequenceId),
            };

            EnqueueEntry(entry, message, stackTrace, config);
        }

        private static void EnqueueEntry(LogEntry entry, string message, string stackTrace, LogConfig config)
        {
            var sourceInfo = ResolveSource(stackTrace, config);
            if (sourceInfo.ignore)
                return;

            entry.SourceTag            = sourceInfo.tag;
            entry.SourceColor          = sourceInfo.color;
            entry.SemanticSortEnabled  = sourceInfo.semanticSortEnabled;
            (entry.FilePath, entry.LineNumber) = ParseFileLine(stackTrace, message);
            entry.AggregationHash = ComputeHash(message, stackTrace);

            _queue.Enqueue(entry);
        }

        // ------------------------------------------------------------------ //
        // Level & source resolution
        // ------------------------------------------------------------------ //

        private static CustomLevel ResolveLevel(string message, LogType nativeType, LogConfig config)
        {
            switch (nativeType)
            {
                case LogType.Error:
                case LogType.Exception:
                case LogType.Assert:
                    return CustomLevel.Error;

                case LogType.Warning:
                    return CustomLevel.Warn;

                default: // LogType.Log
                    foreach (var rule in config.LevelRules)
                    {
                        if (rule.IsMatch(message))
                            return rule.LevelType;
                    }
                    return CustomLevel.Log;
            }
        }

        private static (string tag, Color color, bool ignore, bool semanticSortEnabled) ResolveSource(string stackTrace, LogConfig config)
        {
            SourceRule best = null;

            foreach (var rule in config.SourceRules)
            {
                if (rule.IsMatch(stackTrace) && (best == null || rule.Priority > best.Priority))
                    best = rule;
            }

            if (best != null)
                return (best.TagName, best.Color, best.IgnoreLogs, best.EnableSemanticSorting);

            return ("[UNITY]", Color.white, false, true);
        }

        // ------------------------------------------------------------------ //
        // Stack-trace parsing
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Extracts the first file path and line number from a Unity stack trace.
        /// Skips CustomLogger internal files (CUL.cs, EditorBridge.cs, RuntimeBridge.cs).
        /// Returns (string.Empty, 0) on failure — caller should disable the "Open Script" button.
        /// </summary>
        private static (string filePath, int lineNumber) ParseFileLine(string stackTrace, string message = null)
        {
            var parsed = ParseFileLineInternal(stackTrace);
            if (!string.IsNullOrEmpty(parsed.filePath))
                return parsed;

            parsed = ParseFileLineInternal(message);
            if (!string.IsNullOrEmpty(parsed.filePath))
                return parsed;

            if (!string.IsNullOrEmpty(message))
            {
                var fallback = _messageFilePathParser.Match(message);
                if (fallback.Success)
                {
                    var filePath = NormalizeAssetPath(fallback.Groups[1].Value.Replace('\\', '/'));
                    if (!filePath.EndsWith("CUL.cs") &&
                        !filePath.EndsWith("EditorBridge.cs") &&
                        !filePath.EndsWith("RuntimeBridge.cs") &&
                        !filePath.EndsWith("LogCore.cs"))
                    {
                        return (filePath, 0);
                    }
                }
            }

            return (string.Empty, 0);
        }

        private static (string filePath, int lineNumber) ParseFileLineInternal(string input)
        {
            if (string.IsNullOrEmpty(input))
                return (string.Empty, 0);

            // Try the legacy 'in <file>:<line>' format first.
            var match = _fileLineParser.Match(input);
            if (match.Success && int.TryParse(match.Groups[2].Value, out int line))
            {
                var filePath = NormalizeAssetPath(match.Groups[1].Value.Replace('\\', '/'));
                if (!IsInternalLogFile(filePath))
                    return (filePath, line);
            }

            // Try Unity-style stack trace: (Assets/Path/File.cs:123)
            match = _unityStyleFileLineParser.Match(input);
            if (match.Success && int.TryParse(match.Groups[2].Value, out line))
            {
                var filePath = NormalizeAssetPath(match.Groups[1].Value.Replace('\\', '/'));
                if (!IsInternalLogFile(filePath))
                    return (filePath, line);
            }

            // Try plain Assets path with line number.
            match = _messageFileLineParser.Match(input);
            if (match.Success && int.TryParse(match.Groups[2].Value, out line))
            {
                var filePath = NormalizeAssetPath(match.Groups[1].Value.Replace('\\', '/'));
                if (!IsInternalLogFile(filePath))
                    return (filePath, line);
            }

            return (string.Empty, 0);
        }

        private static bool IsInternalLogFile(string filePath)
        {
            return filePath.EndsWith("CUL.cs") ||
                   filePath.EndsWith("EditorBridge.cs") ||
                   filePath.EndsWith("RuntimeBridge.cs") ||
                   filePath.EndsWith("LogCore.cs");
        }

        /// <summary>
        /// Converts an absolute file path to a project-relative asset path (Assets/...).
        /// If already relative and valid, returns as-is.
        /// </summary>
        private static string NormalizeAssetPath(string filePath)
        {
            // If already relative and starts with Assets, return as-is
            if (!Path.IsPathRooted(filePath) && filePath.StartsWith("Assets/"))
                return filePath;
            
            // If absolute, try to extract the project-relative part
            if (Path.IsPathRooted(filePath))
            {
                var assetsIndex = filePath.IndexOf("Assets/", StringComparison.OrdinalIgnoreCase);
                if (assetsIndex >= 0)
                    return filePath.Substring(assetsIndex);
            }
            
            return filePath;
        }

        /// <summary>
        /// Hashes message + stack trace with line numbers stripped so that the same
        /// logical log from different lines doesn't break aggregation.
        /// </summary>
        private static int ComputeHash(string message, string stackTrace)
        {
            var cleanStack = _lineNumberStripper.Replace(stackTrace ?? string.Empty, string.Empty);
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + (message != null ? message.GetHashCode() : 0);
                hash = hash * 31 + cleanStack.GetHashCode();
                return hash;
            }
        }

        // ------------------------------------------------------------------ //
        // Main-thread processing (called by EditorBridge / RuntimeBridge)
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Drains the queue up to <see cref="LogConfig.MaxProcessingPerFrame"/> entries,
        /// aggregates duplicates, enforces history limit, then fires <see cref="OnLogsUpdated"/>.
        /// Must be called from the main thread.
        /// </summary>
        public static void ProcessQueue()
        {
            var config = _configCache;
            if (config == null) return;

            int processed = 0;
            bool anyAdded = false;

            while (processed < config.MaxProcessingPerFrame && _queue.TryDequeue(out LogEntry entry))
            {
                processed++;

                // --- Aggregation ---
                if (config.CollapseDuplicates && _aggregationCache.TryGetValue(entry.AggregationHash, out LogEntry existing))
                {
                    existing.CollapseCount++;
                    anyAdded = true;
                    continue;
                }

                // --- FIFO history limit ---
                if (RawLogs.Count >= config.HistoryLimit)
                {
                    var oldest = RawLogs[0];
                    RawLogs.RemoveAt(0);
                    _aggregationCache.Remove(oldest.AggregationHash);
                }

                RawLogs.Add(entry);

                if (config.CollapseDuplicates)
                    _aggregationCache[entry.AggregationHash] = entry;

                if (entry.CustomLevel == CustomLevel.Error)
                    OnErrorReceived?.Invoke();

                anyAdded = true;
            }

            if (anyAdded)
                OnLogsUpdated?.Invoke();
        }

        // ------------------------------------------------------------------ //
        // View rebuild
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Filters RawLogs through <paramref name="filter"/> and sorts with <paramref name="sorter"/>,
        /// writing the result into ViewLogs. Call whenever filters, search, or log data changes.
        /// </summary>
        public static void RebuildViewLogs(Predicate<LogEntry> filter, IComparer<LogEntry> sorter)
        {
            ViewLogs.Clear();

            foreach (var entry in RawLogs)
            {
                if (filter == null || filter(entry))
                    ViewLogs.Add(entry);
            }

            if (sorter != null)
                ViewLogs.Sort(sorter);
        }

        // ------------------------------------------------------------------ //
        // Clear
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Clears all log storage and fires <see cref="OnLogsUpdated"/>.
        /// </summary>
        public static void Clear()
        {
            while (_queue.TryDequeue(out _)) { }
            RawLogs.Clear();
            ViewLogs.Clear();
            _aggregationCache.Clear();
            OnLogsUpdated?.Invoke();
        }
    }
}
