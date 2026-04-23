using System;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    public static class CUL
    {
        // Регулярка для проверки, не написано ли имя класса уже в начале сообщения
        private static bool IsClassNameAlreadyPresent(string message, string className)
        {
            if (string.IsNullOrEmpty(className)) return false;
            string escapedName = Regex.Escape(className);
            // Проверяем форматы: [Class], Class:, Class -
            string pattern = $@"^(\[?{escapedName}\]?([\s\:\-\,\|]+|$))";
            return Regex.IsMatch(message, pattern, RegexOptions.IgnoreCase);
        }

        // Метод для очистки имен классов от мусора компилятора (async/coroutines)
        private static string GetCleanTypeName(Type type)
        {
            if (type == null) return "Unknown";
            string name = type.Name;

            // Если это вложенный тип компилятора для async (<MethodName>d__1)
            if (name.StartsWith("<") && name.Contains(">") && type.DeclaringType != null)
            {
                return type.DeclaringType.Name;
            }
            
            // Если это анонимный тип или лямбда
            if (name.Contains("<>")) return type.DeclaringType?.Name ?? name;

            return name;
        }

        private static string GetSmartMessage(string message, UnityEngine.Object context, int frameOffset)
        {
            var config = LogConfig.Instance;
            if (config == null || !config.AutoPrependClassName) return message;

            // 1. Определяем имя класса
            string className = string.Empty;
            if (context != null)
            {
                className = GetCleanTypeName(context.GetType());
            }
            else
            {
                try
                {
                    var trace = new StackTrace(false);
                    // Ищем первый кадр в стеке, который не является самим CUL
                    for (int i = frameOffset; i < trace.FrameCount; i++)
                    {
                        var method = trace.GetFrame(i).GetMethod();
                        var declaringType = method.DeclaringType;
                        if (declaringType != null && declaringType != typeof(CUL))
                        {
                            className = GetCleanTypeName(declaringType);
                            break;
                        }
                    }
                }
                catch { }
            }

            if (string.IsNullOrEmpty(className)) return message;

            // 2. Обработка системных префиксов ([SUCCESS], [SLOG])
            // Чтобы не было дублей [Success] [SUCCESS], мы можем оставить 
            // префикс только для работы правил, но сделать его компактнее.
            string body = message;
            string sysTag = "";

            if (message.StartsWith("[SUCCESS] ")) {
                sysTag = "[SUCCESS] ";
                body = message.Substring(10);
            } else if (message.StartsWith("[SLOG] ")) {
                sysTag = "[SLOG] ";
                body = message.Substring(7);
            }

            // 3. Проверка на дубликат имени класса
            if (!IsClassNameAlreadyPresent(body, className))
            {
                // Если есть системный тег, ставим его ПЕРЕД именем класса
                // Это важно для работы LevelRules (они обычно смотрят начало строки)
                return $"{sysTag}[{className}] {body}";
            }

            return message;
        }

        // --- ПУБЛИЧНЫЙ API ---

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage(message, context, 1), CaptureFullStackTrace(2), LogType.Log, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage(message, context, 1), CaptureFullStackTrace(2), LogType.Warning, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void Error(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage(message, context, 1), CaptureFullStackTrace(2), LogType.Error, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void Success(string message, UnityEngine.Object context = null)
        {
            // Передаем с префиксом для работы правил раскраски
            LogCore.LogDirect(GetSmartMessage($"[SUCCESS] {message}", context, 1), CaptureFullStackTrace(2), LogType.Log, context);
        }

        [Conditional("UNITY_EDITOR")] [Conditional("DEVELOPMENT_BUILD")]
        public static void SLog(string message, UnityEngine.Object context = null)
        {
            LogCore.LogDirect(GetSmartMessage($"[SLOG] {message}", context, 1), CaptureFullStackTrace(2), LogType.Log, context);
        }

        private static string CaptureFullStackTrace(int frameOffset = 2)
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
                    string methodFullName = method.DeclaringType?.FullName ?? method.DeclaringType?.Name ?? "Unknown";
                    string filePath = frame.GetFileName();
                    int lineNumber = frame.GetFileLineNumber();
                    if (string.IsNullOrEmpty(filePath)) sb.AppendLine($"at {methodFullName}.{method.Name}");
                    else sb.AppendLine($"at {methodFullName}.{method.Name} (in {filePath}:{lineNumber})");
                }
                return sb.ToString();
            }
            catch { return string.Empty; }
        }
    }
}