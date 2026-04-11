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
        private static readonly FieldInfo ConditionField;
        private static readonly FieldInfo StackTraceField;
        private static readonly FieldInfo ModeField;

        static EditorConsoleImporter()
        {
            if (LogEntriesType == null || LogEntryType == null)
                return;

            GetCountMethod = LogEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? LogEntriesType.GetMethod("GetCount", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[0], null);

            GetEntryMethod = LogEntriesType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault(m => (m.Name == "GetEntryInternal" || m.Name == "GetEntry") && m.GetParameters().Length == 2 &&
                    (m.GetParameters()[1].ParameterType == LogEntryType || m.GetParameters()[1].ParameterType == typeof(object)));

            ConditionField  = GetFieldByNames(LogEntryType, "condition", "message");
            StackTraceField = GetFieldByNames(LogEntryType, "stackTrace");
            ModeField       = GetFieldByNames(LogEntryType, "mode", "m_Mode");
        }

        public static void ImportExistingLogs()
        {
            if (GetCountMethod == null || GetEntryMethod == null)
                return;

            int count = GetLogEntryCount();
            if (count <= 0)
                return;

            var entry = Activator.CreateInstance(LogEntryType);
            for (int i = 0; i < count; i++)
            {
                var result = GetEntryMethod.Invoke(null, new object[] { i, entry });
                if (result is bool ok && !ok)
                    continue;

                var message = ConditionField?.GetValue(entry) as string;
                var stackTrace = StackTraceField?.GetValue(entry) as string;
                var nativeType = LogType.Log;
                if (ModeField != null)
                {
                    var modeValue = ModeField.GetValue(entry);
                    if (modeValue is int modeInt && modeInt >= 0 && modeInt <= 4)
                        nativeType = (LogType)modeInt;
                }

                if (string.IsNullOrEmpty(message))
                    continue;

                LogCore.ImportExistingLog(message, stackTrace, nativeType);
            }
        }

        private static FieldInfo GetFieldByNames(Type type, params string[] names)
        {
            foreach (var name in names)
            {
                var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                    return field;
            }
            return null;
        }

        private static int GetLogEntryCount()
        {
            if (GetCountMethod == null)
                return 0;

            if (GetCountMethod.GetParameters().Length == 0)
            {
                var result = GetCountMethod.Invoke(null, null);
                return result is int count ? count : 0;
            }

            var parameters = new object[] { 0 };
            if (GetCountMethod.Invoke(null, parameters) is bool ok && ok && parameters[0] is int resultCount)
                return resultCount;

            return 0;
        }
    }
}
