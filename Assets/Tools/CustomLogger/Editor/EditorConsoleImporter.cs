using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CustomLogger.Editor
{
    internal static class EditorConsoleImporter
    {
        private static readonly Type LogEntriesType = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries");
        private static readonly Type LogEntryType   = typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntry");
        
        private static readonly MethodInfo GetCountMethod;
        private static readonly MethodInfo GetEntryMethod;
        private static readonly MethodInfo StartGettingEntriesMethod;
        private static readonly MethodInfo EndGettingEntriesMethod;
        private static readonly FieldInfo ConditionField;
        private static readonly FieldInfo StackTraceField;
        private static readonly FieldInfo ModeField;

        static EditorConsoleImporter()
        {
            if (LogEntriesType == null || LogEntryType == null) return;

            GetCountMethod = LogEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? LogEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[0], null);

            GetEntryMethod = LogEntriesType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => (m.Name == "GetEntryInternal" || m.Name == "GetEntry") && m.GetParameters().Length == 2);

            StartGettingEntriesMethod = LogEntriesType.GetMethod("StartGettingEntries", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            EndGettingEntriesMethod   = LogEntriesType.GetMethod("EndGettingEntries", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            ConditionField  = LogEntryType.GetField("condition", flags) ?? LogEntryType.GetField("message", flags);
            StackTraceField = LogEntryType.GetField("stackTrace", flags);
            ModeField       = LogEntryType.GetField("mode", flags) ?? LogEntryType.GetField("m_Mode", flags);
        }

        public static void ImportExistingLogs()
        {
            if (GetCountMethod == null || GetEntryMethod == null || ConditionField == null) return;

            StartGettingEntriesMethod?.Invoke(null, null);

            int count = GetLogEntryCount();
            if (count <= 0) 
            {
                EndGettingEntriesMethod?.Invoke(null, null);
                return;
            }

            var entry = Activator.CreateInstance(LogEntryType);
            
            for (int i = 0; i < count; i++)
            {
                if (!(bool)GetEntryMethod.Invoke(null, new object[] { i, entry })) continue;

                string message = ConditionField.GetValue(entry) as string ?? string.Empty;
                string stackTrace = StackTraceField?.GetValue(entry) as string ?? string.Empty;
                
                if (string.IsNullOrEmpty(message)) continue;

                int mode = (int)ModeField.GetValue(entry);
                LogType nativeType = GetLogTypeFromMode(mode);

                // Очистка от трейса теперь происходит внутри ImportExistingLog (в LogCore)
                LogCore.ImportExistingLog(message, stackTrace, nativeType);
            }

            EndGettingEntriesMethod?.Invoke(null, null);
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
            const int ErrorMask   = 1 | 16 | 64 | 256 | 2048 | 131072 | 524288 | 2097152;
            const int WarningMask = 128 | 512 | 4096;
            const int AssertMask  = 2 | 1048576;

            if ((mode & ErrorMask) != 0) return LogType.Error;
            if ((mode & WarningMask) != 0) return LogType.Warning;
            if ((mode & AssertMask) != 0) return LogType.Assert;

            return LogType.Log;
        }
    }
}