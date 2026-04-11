using UnityEngine;
using System.Linq;

namespace DialogueSystem
{
    /// <summary>
    /// Централизованный обработчик отладочных узлов диалоговой системы.
    /// Поддерживает подстановку переменных и настраиваемый префикс консоли.
    /// </summary>
    public static class DialogueDebugHandler
    {
        private enum LogLevel { Log, Warning, Error }

        private static bool? _isPrefixEnabledCache;

        public static void HandleDebugLog(DebugLogNodeData nodeData, DialogueContext context)
            => ProcessAndLog(nodeData?.MessageText, LogLevel.Log, context);

        public static void HandleDebugWarning(DebugWarningNodeData nodeData, DialogueContext context)
            => ProcessAndLog(nodeData?.MessageText, LogLevel.Warning, context);

        public static void HandleDebugError(DebugErrorNodeData nodeData, DialogueContext context)
            => ProcessAndLog(nodeData?.MessageText, LogLevel.Error, context);

        private static void ProcessAndLog(string message, LogLevel level, DialogueContext context)
        {
            if (string.IsNullOrEmpty(message)) return;

            string processedMessage = DialogueVariableProcessor.ProcessText(message, null, context);

            string prefix = IsPrefixEnabled() ? "" : "[DialogueSystem] ";

            switch (level)
            {
                case LogLevel.Log:
                    Debug.Log($"{prefix}{processedMessage}");
                    break;
                case LogLevel.Warning:
                    Debug.LogWarning($"{prefix}{processedMessage}");
                    break;
                case LogLevel.Error:
                    Debug.LogError($"{prefix}{processedMessage}");
                    break;
            }
        }

        /// <summary>
        /// Безопасное чтение флага префикса с однократной инициализацией.
        /// </summary>
        private static bool IsPrefixEnabled()
        {
            if (_isPrefixEnabledCache.HasValue)
                return _isPrefixEnabledCache.Value;

            var settings = Resources.FindObjectsOfTypeAll<DialogueSettingsData>().FirstOrDefault();

            _isPrefixEnabledCache = settings?.General.EnableLogPrefix ?? true;

            return _isPrefixEnabledCache.Value;
        }
    }
}