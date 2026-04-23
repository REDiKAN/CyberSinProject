using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CustomLogger.Editor
{
    /// <summary>
    /// Извлекает логи напрямую из нативного буфера Unity Editor (LogEntries).
    /// </summary>
    internal static class EditorConsoleImporter
    {
        private static readonly Type LogEntriesType = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries");
        private static readonly Type LogEntryType   = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntry");
        
        private static readonly MethodInfo GetCountMethod;
        private static readonly MethodInfo GetEntryMethod;
        private static readonly FieldInfo ConditionField;
        private static readonly FieldInfo StackTraceField;
        private static readonly FieldInfo ModeField;

        static EditorConsoleImporter()
        {
            if (LogEntriesType == null || LogEntryType == null) return;

            // Получаем методы доступа к консоли
            GetCountMethod = LogEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? LogEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[0], null);

            GetEntryMethod = LogEntriesType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => (m.Name == "GetEntryInternal" || m.Name == "GetEntry") && m.GetParameters().Length == 2);

            // ИСПРАВЛЕНО: Убран несуществующий флаг NonTypeInformation
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            ConditionField  = LogEntryType.GetField("condition", flags) 
                            ?? LogEntryType.GetField("message", flags);
            
            StackTraceField = LogEntryType.GetField("stackTrace", flags);
            
            ModeField       = LogEntryType.GetField("mode", flags) 
                            ?? LogEntryType.GetField("m_Mode", flags);
        }

        public static void ImportExistingLogs()
        {
            if (GetCountMethod == null || GetEntryMethod == null || ConditionField == null) return;

            int count = GetLogEntryCount();
            if (count <= 0) return;

            // Создаем экземпляр структуры LogEntry через Reflection
            var entry = Activator.CreateInstance(LogEntryType);
            
            for (int i = 0; i < count; i++)
            {
                // Вызываем GetEntry(index, out entry)
                if (!(bool)GetEntryMethod.Invoke(null, new object[] { i, entry })) continue;

                string message = ConditionField.GetValue(entry) as string;
                string stackTrace = StackTraceField?.GetValue(entry) as string ?? string.Empty;
                
                if (string.IsNullOrEmpty(message)) continue;

                int mode = (int)ModeField.GetValue(entry);
                LogType nativeType = GetLogTypeFromMode(mode);

                // Отправляем в LogCore. Он сам проверит хеш и решит, дубликат это или нет.
                LogCore.ImportExistingLog(message, stackTrace, nativeType);
            }
        }

        private static int GetLogEntryCount()
        {
            if (GetCountMethod.GetParameters().Length == 0) return (int)GetCountMethod.Invoke(null, null);
            var parameters = new object[] { 0 };
            GetCountMethod.Invoke(null, parameters);
            return (int)parameters[0];
        }

        private static LogType GetLogTypeFromMode(int mode)
        {
            // Битовые маски Unity: 1=Error, 32=Warning, 2=Assert, 1024+=CompileError/Fatal
            const int ErrorMask = 1 | 1024 | 2048; 
            const int WarningMask = 32 | 4096;    

            if ((mode & ErrorMask) != 0) return LogType.Error;
            if ((mode & WarningMask) != 0) return LogType.Warning;
            if ((mode & 2) != 0) return LogType.Assert;

            return LogType.Log;
        }
    }
}