using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

namespace CustomLogger
{
    public static class LogCore
    {
        // ------------------------------------------------------------------ //
        // Public Data & Events
        // ------------------------------------------------------------------ //

        public static List<LogEntry> RawLogs  { get; } = new List<LogEntry>();
        public static List<LogEntry> ViewLogs { get; } = new List<LogEntry>();

        public static event Action OnLogsUpdated;
        public static event Action OnErrorReceived;

        // ------------------------------------------------------------------ //
        // Private State & Regex Engine
        // ------------------------------------------------------------------ //

        private static ConcurrentQueue<LogEntry> _queue = new ConcurrentQueue<LogEntry>();
        private static readonly Dictionary<int, LogEntry> _aggregationCache = new Dictionary<int, LogEntry>();
        private static LogConfig _configCache;
        private static long _nextSequenceId;

        // Паттерны для поиска файлов и строк в стек-трейсах
        private static readonly Regex _fileLineParser = new Regex(@"in (.+\.cs):(\d+)", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _unityStyleFileLineParser = new Regex(@"\((Assets/.+\.cs):(\d+)\)", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _messageFileLineParser = new Regex(@"(Assets/.+\.cs):(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _messageFilePathParser = new Regex(@"(Assets/.+\.cs)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _lineNumberStripper = new Regex(@":\d+", RegexOptions.Compiled);

        // Паттерны для очистки сообщений (Дедупликация)
        private static readonly Regex _prefixStripper = new Regex(@"^(\[SUCCESS\]\s?|\[SLOG\]\s?)?(\[[^\]]+\]\s?)?", RegexOptions.Compiled);

        // Системные паттерны для отлова ошибок компилятора
        private static readonly Regex _sysWarningRegex = new Regex(@"\b(warning|warn)\s+CS\d+", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _sysErrorRegex   = new Regex(@"\b(error|err)\s+CS\d+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        // ------------------------------------------------------------------ //
        // Initialization
        // ------------------------------------------------------------------ //

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Initialize()
        {
            Application.logMessageReceivedThreaded -= OnLogMessageReceived;

            _queue = new ConcurrentQueue<LogEntry>();
            lock (RawLogs)
            {
                RawLogs.Clear();
                ViewLogs.Clear();
            }
            _aggregationCache.Clear();
            _nextSequenceId = 0;

            _configCache = LogConfig.Instance;
            _configCache?.CompileRules();

            Application.logMessageReceivedThreaded += OnLogMessageReceived;
        }
#endif

        // ------------------------------------------------------------------ //
        // Entry Points (Live capture & Manual Import)
        // ------------------------------------------------------------------ //

        public static void LogDirect(string message, string stackTrace, LogType nativeType, UnityEngine.Object context = null)
        {
            ProcessAndEnqueue(message, stackTrace, nativeType);
        }

        private static void OnLogMessageReceived(string message, string stackTrace, LogType nativeType)
        {
            ProcessAndEnqueue(message, stackTrace, nativeType);
        }

        public static void ImportExistingLog(string message, string stackTrace, LogType nativeType)
        {
            if (_configCache == null) return;

            // 1. Считаем хеш входящего лога
            int incomingHash = ComputeHash(message, stackTrace);

            // 2. Проверка: нет ли его уже в кэше агрегации (уже отрисован)
            if (_aggregationCache.ContainsKey(incomingHash)) return;

            // 3. Проверка: нет ли его в очереди (еще не отрисован)
            foreach (var pending in _queue)
            {
                if (pending.AggregationHash == incomingHash) return;
            }

            // Если лог уникален для нашей системы — добавляем
            ProcessAndEnqueue(message, stackTrace, nativeType);
        }

        // ------------------------------------------------------------------ //
        // Core Processing Logic
        // ------------------------------------------------------------------ //

        private static void ProcessAndEnqueue(string message, string stackTrace, LogType nativeType)
        {
            var config = _configCache;
            if (config == null) return;

            // Хешируем ДО фильтрации, чтобы иметь консистентные данные
            int hash = ComputeHash(message, stackTrace);

            // Определение уровня (включая проверку на CS ошибки)
            var customLevel = ResolveLevel(message, nativeType, config);

            // Фильтр MinLogLevel
            if (customLevel < config.MinLogLevel) return;

            // Определение источника (теги, цвета)
            var sourceInfo = ResolveSource(stackTrace, config);
            if (sourceInfo.ignore) return;

            var now = DateTime.Now;
            var entry = new LogEntry
            {
                Message         = message,
                StackTrace      = stackTrace,
                NativeType      = nativeType,
                CustomLevel     = customLevel,
                RawTimestamp    = now,
                Timestamp       = now.ToString("HH:mm:ss.fff"),
                CollapseCount   = 1,
                SequenceId      = Interlocked.Increment(ref _nextSequenceId),
                AggregationHash = hash,
                SourceTag       = sourceInfo.tag,
                SourceColor     = sourceInfo.color,
                SemanticSortEnabled = sourceInfo.semanticSortEnabled
            };

            // Парсинг файла и строки
            (entry.FilePath, entry.LineNumber) = ParseFileLine(stackTrace, message);

            _queue.Enqueue(entry);
        }

        // ------------------------------------------------------------------ //
        // Deduplication & Normalization
        // ------------------------------------------------------------------ //

        public static string GetNormalizedMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return string.Empty;
            // Убираем [SUCCESS], [SLOG] и [ClassName] префиксы для сравнения
            return _prefixStripper.Replace(message, "").Trim().Replace("\r", "");
        }

        private static int ComputeHash(string message, string stackTrace)
        {
            string normalizedMsg = GetNormalizedMessage(message);
            // Убираем номера строк из стека, чтобы логи схлопывались при незначительных изменениях кода
            string cleanStack = _lineNumberStripper.Replace(stackTrace ?? string.Empty, string.Empty).Trim();

            unchecked {
                int hash = 17;
                hash = hash * 31 + normalizedMsg.GetHashCode();
                if (!string.IsNullOrEmpty(cleanStack))
                    hash = hash * 31 + cleanStack.GetHashCode();
                return hash;
            }
        }

        // ------------------------------------------------------------------ //
        // Resolvers
        // ------------------------------------------------------------------ //

        private static CustomLevel ResolveLevel(string message, LogType nativeType, LogConfig config)
        {
            if (string.IsNullOrEmpty(message)) return CustomLevel.Log;

            // 1. Наши спец-теги (приоритет ручного ввода)
            if (message.Contains("[SUCCESS]")) return CustomLevel.Success;
            if (message.Contains("[SLOG]"))    return CustomLevel.SLog;

            // 2. Проверка системных ошибок компиляции (error CSXXXX)
            if (_sysErrorRegex.IsMatch(message))   return CustomLevel.Error;
            if (_sysWarningRegex.IsMatch(message)) return CustomLevel.Warn;

            // 3. Анализ типа Unity
            if (nativeType == LogType.Error || nativeType == LogType.Exception || nativeType == LogType.Assert)
                return CustomLevel.Error;

            if (nativeType == LogType.Warning) return CustomLevel.Warn;

            // 4. Пользовательские правила из конфига
            if (config != null && config.LevelRules != null)
            {
                foreach (var rule in config.LevelRules)
                {
                    if (rule.IsMatch(message)) return rule.LevelType;
                }
            }

            return CustomLevel.Log;
        }

        private static (string tag, Color color, bool ignore, bool semanticSortEnabled) ResolveSource(string stackTrace, LogConfig config)
        {
            if (config == null || config.SourceRules == null) 
                return ("[UNITY]", Color.white, false, true);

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
        // Utilities (Stack-trace parsing)
        // ------------------------------------------------------------------ //

        private static (string filePath, int lineNumber) ParseFileLine(string stackTrace, string message = null)
        {
            var parsed = ParseFileLineInternal(stackTrace);
            if (!string.IsNullOrEmpty(parsed.filePath)) return parsed;

            parsed = ParseFileLineInternal(message);
            if (!string.IsNullOrEmpty(parsed.filePath)) return parsed;

            // Fallback: просто поиск пути в сообщении без номера строки
            if (!string.IsNullOrEmpty(message))
            {
                var fallback = _messageFilePathParser.Match(message);
                if (fallback.Success)
                {
                    var filePath = NormalizeAssetPath(fallback.Groups[1].Value.Replace('\\', '/'));
                    if (!IsInternalLogFile(filePath)) return (filePath, 0);
                }
            }
            return (string.Empty, 0);
        }

        private static (string filePath, int lineNumber) ParseFileLineInternal(string input)
        {
            if (string.IsNullOrEmpty(input)) return (string.Empty, 0);

            // Пробуем разные форматы записи пути в стеке
            Match[] matches = {
                _fileLineParser.Match(input),
                _unityStyleFileLineParser.Match(input),
                _messageFileLineParser.Match(input)
            };

            foreach (var match in matches)
            {
                if (match.Success && int.TryParse(match.Groups[2].Value, out int line))
                {
                    var path = NormalizeAssetPath(match.Groups[1].Value.Replace('\\', '/'));
                    if (!IsInternalLogFile(path)) return (path, line);
                }
            }

            return (string.Empty, 0);
        }

        private static bool IsInternalLogFile(string path) =>
            path.EndsWith("CUL.cs") || path.EndsWith("EditorBridge.cs") || 
            path.EndsWith("RuntimeBridge.cs") || path.EndsWith("LogCore.cs");

        private static string NormalizeAssetPath(string filePath)
        {
            if (!Path.IsPathRooted(filePath) && filePath.StartsWith("Assets/")) return filePath;
            if (Path.IsPathRooted(filePath))
            {
                var assetsIndex = filePath.IndexOf("Assets/", StringComparison.OrdinalIgnoreCase);
                if (assetsIndex >= 0) return filePath.Substring(assetsIndex);
            }
            return filePath;
        }

        // ------------------------------------------------------------------ //
        // Queue Processing & View Maintenance
        // ------------------------------------------------------------------ //

        public static void ProcessQueue()
        {
            var config = _configCache;
            if (config == null) return;

            int processed = 0;
            bool anyAdded = false;

            while (processed < config.MaxProcessingPerFrame && _queue.TryDequeue(out LogEntry entry))
            {
                processed++;

                // Механизм схлопывания (Collapse)
                if (config.CollapseDuplicates && _aggregationCache.TryGetValue(entry.AggregationHash, out LogEntry existing))
                {
                    existing.CollapseCount++;
                    anyAdded = true;
                    continue;
                }

                // Лимит истории
                lock (RawLogs)
                {
                    if (RawLogs.Count >= config.HistoryLimit)
                    {
                        var oldest = RawLogs[0];
                        RawLogs.RemoveAt(0);
                        _aggregationCache.Remove(oldest.AggregationHash);
                    }
                    RawLogs.Add(entry);
                }

                if (config.CollapseDuplicates) 
                    _aggregationCache[entry.AggregationHash] = entry;

                if (entry.CustomLevel == CustomLevel.Error) 
                    OnErrorReceived?.Invoke();

                anyAdded = true;
            }

            if (anyAdded) OnLogsUpdated?.Invoke();
        }

        public static void RebuildViewLogs(Predicate<LogEntry> filter, IComparer<LogEntry> sorter)
        {
            lock (RawLogs)
            {
                ViewLogs.Clear();
                foreach (var entry in RawLogs)
                {
                    if (filter == null || filter(entry)) ViewLogs.Add(entry);
                }
                if (sorter != null) ViewLogs.Sort(sorter);
            }
        }

        public static void Clear()
        {
            while (_queue.TryDequeue(out _)) { }
            lock (RawLogs)
            {
                RawLogs.Clear();
                ViewLogs.Clear();
            }
            _aggregationCache.Clear();
            OnLogsUpdated?.Invoke();
        }
    }
}