using UnityEngine;
using System.Linq;
using CustomLogger;

namespace DialogueSystem
{
    public static class DialogueDebugHandler
    {
        private enum LogLevel { Log, Warning, Error }

        private static string _cachedResolvedPrefix;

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

            string prefix = GetResolvedPrefix();

            switch (level)
            {
                case LogLevel.Log:
                    Debug.Log($"{prefix} {processedMessage}");
                    break;
                case LogLevel.Warning:
                    Debug.LogWarning($"{prefix} {processedMessage}");
                    break;
                case LogLevel.Error:
                    Debug.LogError($"{prefix} {processedMessage}");
                    break;
            }
        }

        /// <summary>
        /// Возвращает итоговый префикс с однократной инициализацией.
        /// </summary>
        private static string GetResolvedPrefix()
        {
            var settings = Resources.FindObjectsOfTypeAll<DialogueSettingsData>().FirstOrDefault();

            bool isEnabled = settings?.General.EnableLogPrefix ?? true;
            string customText = settings?.General.CustomLogPrefix ?? "[DialogueSystem] ";

            _cachedResolvedPrefix = isEnabled && !string.IsNullOrEmpty(customText) ? customText : "";

            return _cachedResolvedPrefix;
        }
    }
}