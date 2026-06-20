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
        public static List<LogEntry> RawLogs  { get; } = new List<LogEntry>();
        public static List<LogEntry> ViewLogs { get; } = new List<LogEntry>();

        public static event Action OnLogsUpdated;
        public static event Action OnErrorReceived;

        private static ConcurrentQueue<LogEntry> _queue = new ConcurrentQueue<LogEntry>();
        private static readonly Dictionary<int, LogEntry> _aggregationCache = new Dictionary<int, LogEntry>();
        private static LogConfig _configCache;
        private static long _nextSequenceId;

        private static readonly Regex _fileLineParser = new Regex(@"in (.+\.cs):(\d+)", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _unityStyleFileLineParser = new Regex(@"\((Assets/.+\.cs):(\d+)\)", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _messageFileLineParser = new Regex(@"(Assets/.+\.cs):(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _messageFilePathParser = new Regex(@"(Assets/.+\.cs)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _lineNumberStripper = new Regex(@":\d+", RegexOptions.Compiled);
        private static readonly Regex _prefixStripper = new Regex(@"^(\[SUCCESS\]\s?|\[SLOG\]\s?)?(\[[^\]]+\]\s?)?", RegexOptions.Compiled);

        private static readonly Regex _sysWarningRegex = new Regex(@"\b(warning|warn)(?:\s+CS\d+|:)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _sysErrorRegex   = new Regex(@"\b(error|err)(?:\s+CS\d+|:)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Initialize()
        {
            Application.logMessageReceivedThreaded -= OnLogMessageReceived;
            
            // НОВОЕ: Отписываемся и подписываемся на события изменений конфигурации
            LogConfig.OnConfigChanged -= HandleConfigChanged;
            LogConfig.OnConfigChanged += HandleConfigChanged;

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

        // НОВОЕ: Обработчик изменения настроек в инспекторе
        private static void HandleConfigChanged()
        {
            // Оповещаем UI-окно о необходимости перестроить логи (RebuildAndRefresh)
            OnLogsUpdated?.Invoke();
        }
#endif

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

            // Чистим перед проверкой хэша
            message = CleanMessage(message, stackTrace);

            int incomingHash = ComputeHash(message, stackTrace);

            if (_aggregationCache.ContainsKey(incomingHash)) return;

            foreach (var pending in _queue)
            {
                if (pending.AggregationHash == incomingHash) return;
            }

            ProcessAndEnqueueInternal(message, stackTrace, nativeType, incomingHash);
        }

        private static void ProcessAndEnqueue(string message, string stackTrace, LogType nativeType)
        {
            message = CleanMessage(message, stackTrace);
            int hash = ComputeHash(message, stackTrace);
            ProcessAndEnqueueInternal(message, stackTrace, nativeType, hash);
        }

                private static void ProcessAndEnqueueInternal(string cleanMessage, string stackTrace, LogType nativeType, int hash)
        {
            var config = _configCache;
            if (config == null) return;

            // Находим совпадение по правилам тегов (проверяем только текст паттерна)
            var matchedTagRule = ResolveTagRule(cleanMessage, config);
            if (matchedTagRule != null)
            {
                // ИСПРАВЛЕНО: Отбрасываем лог полностью (Hard) только если само правило включено (IgnoreLogs == true)
                if (matchedTagRule.IgnoreLogs && matchedTagRule.IgnoreMode == TagIgnoreMode.Hard)
                    return;
            }

            var customLevel = ResolveLevel(cleanMessage, nativeType, config);
            if (customLevel < config.MinLogLevel) return;

            var sourceInfo = ResolveSource(stackTrace, config);
            if (sourceInfo.ignore) return;

            var now = DateTime.Now;
            var entry = new LogEntry
            {
                Message         = cleanMessage,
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
                SemanticSortEnabled = sourceInfo.semanticSortEnabled,
                
                // ИСПРАВЛЕНО: Записываем имя тега всегда. Даже если сокрытие выключено, 
                // лог должен знать свой тег, чтобы мы могли скрыть его позже в лайве.
                CustomTag       = matchedTagRule != null ? matchedTagRule.GetSafeTagName() : string.Empty
            };

            (entry.FilePath, entry.LineNumber) = ParseFileLine(stackTrace, cleanMessage);

            _queue.Enqueue(entry);
        }

        private static TagRule ResolveTagRule(string message, LogConfig config)
        {
            if (config.TagRules == null || config.TagRules.Count == 0) return null;

            for (int i = 0; i < config.TagRules.Count; i++)
            {
                var rule = config.TagRules[i];
                if (rule.IsMatch(message))
                {
                    return rule;
                }
            }

            return null;
        }

        // НОВОЕ: Метод проверки сообщения на игнорируемые теги
        private static bool IsTagIgnored(string message, LogConfig config)
        {
            if (config.TagRules == null || config.TagRules.Count == 0) return false;

            for (int i = 0; i < config.TagRules.Count; i++)
            {
                var rule = config.TagRules[i];
                if (rule.IgnoreLogs && rule.IsMatch(message))
                {
                    return true;
                }
            }

            return false;
        }

        // --- НОВАЯ ФУНКЦИЯ ОЧИСТКИ ОТ МУСОРА UNITY ---
        public static string CleanMessage(string message, string stackTrace)
        {
            if (string.IsNullOrEmpty(message)) return string.Empty;

            // 1. Унифицируем переносы строк
            message = message.Replace("\r\n", "\n");
            
            // 2. Вырезаем точную копию трейса, если она приклеилась
            if (!string.IsNullOrEmpty(stackTrace))
            {
                string normStack = stackTrace.Replace("\r\n", "\n");
                if (message.Contains(normStack))
                {
                    message = message.Replace(normStack, "");
                }
            }

            // 3. Отсекаем "ошметки" нативного трейса Unity
            var lines = message.Split('\n');
            if (lines.Length > 1)
            {
                int cutIndex = -1;
                for (int i = 1; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    // Ищем характерные признаки начала системного трейса
                    if (line.StartsWith("UnityEngine.Debug:") || 
                        line.StartsWith("UnityEngine.Logger:") || 
                        line.StartsWith("UnityEngine.StackTraceUtility:") ||
                        (line.Contains(" (at ") && line.Contains(".cs:")))
                    {
                        cutIndex = i;
                        break; // Нашли начало трейса, всё что ниже — мусор
                    }
                }

                if (cutIndex > 0)
                {
                    message = string.Join("\n", lines, 0, cutIndex);
                }
            }

            return message.TrimEnd();
        }

        public static string GetNormalizedMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return string.Empty;
            return _prefixStripper.Replace(message, "").Trim();
        }

        private static int ComputeHash(string message, string stackTrace)
        {
            // Здесь теперь не режем Message по переносу, так как CleanMessage уже убрал трейс.
            // Это позволит правильно хэшировать реальные многострочные логи (например JSON).
            string normalizedMsg = GetNormalizedMessage(message);
            string topFrame = string.Empty;

            if (!string.IsNullOrWhiteSpace(stackTrace))
            {
                var lines = stackTrace.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                if (lines.Length > 0) 
                {
                    topFrame = lines[0];
                    topFrame = _lineNumberStripper.Replace(topFrame, string.Empty);
                    topFrame = Regex.Replace(topFrame, @"\s+", "");
                }
            }

            unchecked {
                int hash = 17;
                hash = hash * 31 + normalizedMsg.GetHashCode();
                if (!string.IsNullOrEmpty(topFrame))
                    hash = hash * 31 + topFrame.GetHashCode();
                return hash;
            }
        }

        private static CustomLevel ResolveLevel(string message, LogType nativeType, LogConfig config)
        {
            if (string.IsNullOrEmpty(message)) return CustomLevel.Log;

            if (message.Contains("[SUCCESS]")) return CustomLevel.Success;
            if (message.Contains("[SLOG]"))    return CustomLevel.SLog;

            if (_sysErrorRegex.IsMatch(message))   return CustomLevel.Error;
            if (_sysWarningRegex.IsMatch(message)) return CustomLevel.Warn;

            if (nativeType == LogType.Error || nativeType == LogType.Exception || nativeType == LogType.Assert)
                return CustomLevel.Error;

            if (nativeType == LogType.Warning) return CustomLevel.Warn;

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

        private static (string filePath, int lineNumber) ParseFileLine(string stackTrace, string message = null)
        {
            var parsed = ParseFileLineInternal(stackTrace);
            if (!string.IsNullOrEmpty(parsed.filePath)) return parsed;

            parsed = ParseFileLineInternal(message);
            if (!string.IsNullOrEmpty(parsed.filePath)) return parsed;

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
            path.EndsWith("RuntimeBridge.cs") || path.EndsWith("LogCore.cs") || path.EndsWith("EditorConsoleImporter.cs");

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

        public static void ProcessQueue()
        {
            var config = _configCache;
            if (config == null) return;

            int processed = 0;
            bool anyAdded = false;

            while (processed < config.MaxProcessingPerFrame && _queue.TryDequeue(out LogEntry entry))
            {
                processed++;

                if (config.CollapseDuplicates && _aggregationCache.TryGetValue(entry.AggregationHash, out LogEntry existing))
                {
                    existing.CollapseCount++;
                    anyAdded = true;
                    continue;
                }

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