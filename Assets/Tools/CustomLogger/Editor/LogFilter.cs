using System;
using System.Collections.Generic;

namespace CustomLogger.Editor
{
    public sealed class LogFilter
    {
        public HashSet<string>      ActiveSourceTags { get; } = new HashSet<string>();
        public HashSet<CustomLevel> ActiveLevels     { get; } = new HashSet<CustomLevel>();
        public HashSet<string>      HiddenCustomTags { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public string SearchText { get; set; } = string.Empty;

        private bool _isSynced = false;
        
        // НОВОЕ: Храним версию конфигурации, под которую настроен фильтр
        private int _lastConfigCompileCount = -1;

        public LogFilter()
        {
        }

        public void ResetSync()
        {
            _isSynced = false;
            _lastConfigCompileCount = -1;
        }

        public void SyncWithConfig(LogConfig config)
        {
            HiddenCustomTags.Clear();
            _isSynced = true;

            if (config == null) return;
            
            // Фиксируем текущую версию конфига
            _lastConfigCompileCount = config.CompileCount;

            if (config.TagRules == null) return;

            foreach (var rule in config.TagRules)
            {
                if (rule.IgnoreLogs && rule.IgnoreMode == TagIgnoreMode.Soft)
                {
                    string tagName = rule.GetSafeTagName();
                    if (!string.IsNullOrEmpty(tagName))
                    {
                        HiddenCustomTags.Add(tagName);
                    }
                }
            }
        }

        public bool Match(LogEntry entry)
        {
            var config = LogConfig.Instance;
            int currentCompileCount = config != null ? config.CompileCount : 0;

            // ИСПРАВЛЕНО: Автоматически перестраиваем фильтр, если версия конфига обновилась в инспекторе
            if (!_isSynced || _lastConfigCompileCount != currentCompileCount)
            {
                SyncWithConfig(config);
            }

            if (!string.IsNullOrEmpty(entry.CustomTag) && HiddenCustomTags.Contains(entry.CustomTag))
                return false;

            if (ActiveSourceTags.Count > 0 && !ActiveSourceTags.Contains(entry.SourceTag))
                return false;

            if (ActiveLevels.Count > 0 && !ActiveLevels.Contains(entry.CustomLevel))
                return false;

            if (!string.IsNullOrEmpty(SearchText))
            {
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