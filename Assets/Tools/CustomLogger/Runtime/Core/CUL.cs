using System;
using System;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    public static class CUL
    {
        // Убрали проблемное статическое поле _classNamePresentRegex

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage(message, context, 1), CaptureFullStackTrace(2), LogType.Log, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void LogWarning(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage(message, context, 1), CaptureFullStackTrace(2), LogType.Warning, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void LogError(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage(message, context, 1), CaptureFullStackTrace(2), LogType.Error, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void Success(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage($"[SUCCESS] {message}", context, 1), CaptureFullStackTrace(2), LogType.Log, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void SLog(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage($"[SLOG] {message}", context, 1), CaptureFullStackTrace(2), LogType.Log, context);
        }

        private static string GetSmartMessage(string message, UnityEngine.Object context, int frameOffset)
        {
            var config = LogConfig.Instance;
            if (config == null || !config.AutoPrependClassName) return message;

            string className = string.Empty;
            if (context != null)
            {
                className = GetCleanTypeName(context.GetType());
            }
            else
            {
                var frame = new StackFrame(frameOffset + 1, false);
                var method = frame.GetMethod();
                if (method != null && method.DeclaringType != null)
                {
                    className = GetCleanTypeName(method.DeclaringType);
                }
            }

            if (string.IsNullOrEmpty(className) || className == "CUL") return message;

            string sysTag = "";
            string body = message;

            if (message.StartsWith("[SUCCESS]"))
            {
                sysTag = "[SUCCESS] ";
                body = message.Substring(9).Trim();
            }
            else if (message.StartsWith("[SLOG]"))
            {
                sysTag = "[SLOG] ";
                body = message.Substring(6).Trim();
            }

            // ПРОВЕРКА: Не добавлено ли имя класса уже?
            if (!IsClassNameAlreadyPresent(body, className))
            {
                return $"{sysTag}[{className}] {body}";
            }

            return message;
        }

        private static bool IsClassNameAlreadyPresent(string message, string className)
        {
            if (string.IsNullOrEmpty(message)) return false;

            // 1. Быстрая проверка на самые частые случаи без Regex
            if (message.StartsWith("[" + className + "]", StringComparison.OrdinalIgnoreCase)) return true;
            if (message.StartsWith(className + ":", StringComparison.OrdinalIgnoreCase)) return true;

            // 2. Более сложная проверка через динамический Regex
            try
            {
                string escapedName = Regex.Escape(className);
                // Ищем: начало строки, возможная скобка [, имя класса, возможная скобка ], затем разделитель или конец строки
                string pattern = $@"^\[?{escapedName}\]?(?:[\s\:\-\,\|]|$)";
                return Regex.IsMatch(message, pattern, RegexOptions.IgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static string GetCleanTypeName(Type type)
        {
            if (type == null) return "Unknown";
            while (type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false) && type.DeclaringType != null)
            {
                type = type.DeclaringType;
            }
            string name = type.Name;
            int tickIndex = name.IndexOf('`');
            if (tickIndex > 0) name = name.Substring(0, tickIndex);
            return name;
        }

        private static string CaptureFullStackTrace(int frameOffset)
        {
            try
            {
                var trace = new StackTrace(true);
                var sb = new StringBuilder();
                for (int i = frameOffset; i < trace.FrameCount; i++)
                {
                    var frame = trace.GetFrame(i);
                    if (frame == null) continue;
                    var method = frame.GetMethod();
                    if (method == null) continue;
                    string typeName = method.DeclaringType?.FullName ?? "UnknownType";
                    string methodName = method.Name;
                    string filePath = frame.GetFileName();
                    int line = frame.GetFileLineNumber();

                    if (!string.IsNullOrEmpty(filePath))
                        sb.AppendLine($"at {typeName}.{methodName} (in {filePath}:{line})");
                    else
                        sb.AppendLine($"at {typeName}.{methodName}");
                }
                return sb.ToString();
            }
            catch { return string.Empty; }
        }
    }
}