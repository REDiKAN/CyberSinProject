using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace CustomLogger
{
    /// <summary>
    /// Public API facade for the Custom Unity Logger.
    ///
    /// All methods are decorated with two [Conditional] attributes.
    /// The C# compiler strips call sites when NEITHER symbol is defined,
    /// guaranteeing zero allocations and zero IL overhead in Release builds.
    ///
    /// All log methods now capture stack traces for "Open Script" functionality.
    ///
    /// Usage:
    ///   CUL.Log("Player spawned");
    ///   CUL.LogWithStackTrace("Important event");
    ///   CUL.Warn("Low memory", context: this);
    ///   CUL.Error("Null reference in Foo.Bar");
    ///   CUL.Success("Level loaded");
    ///   CUL.SLog("Verbose internal tick");
    /// </summary>
    public static class CUL
    {
        /// <summary>
        /// Helper to capture full caller's stack trace and format for UI.
        /// </summary>
        private static string CaptureFullStackTrace(int frameOffset = 2)
        {
            try
            {
                var trace = new StackTrace(true);  // fNeedFileInfo = true
                var sb = new StringBuilder();
                
                // Build full stack trace for display
                for (int i = frameOffset; i < trace.FrameCount; i++)
                {
                    var frame = trace.GetFrame(i);
                    if (frame == null) continue;
                    
                    var method = frame.GetMethod();
                    string filePath = frame.GetFileName();
                    int lineNumber = frame.GetFileLineNumber();
                    
                    if (method != null)
                    {
                        string methodFullName = method.DeclaringType?.FullName ?? method.DeclaringType?.Name ?? "Unknown";
                        string methodName = method.Name;
                        
                        if (string.IsNullOrEmpty(filePath))
                            sb.AppendLine($"at {methodFullName}.{methodName}");
                        else
                            sb.AppendLine($"at {methodFullName}.{methodName} (in {filePath}:{lineNumber})");
                    }
                }
                
                return sb.ToString();
            }
            catch { }
            
            return string.Empty;
        }

        /// <summary>
        /// Helper to capture caller's file/line info for "Open Script" button.
        /// Returns only the first valid file/line, or empty string if not found.
        /// </summary>
        private static (string filePath, int lineNumber) CaptureCallerFileLine(int frameOffset = 2)
        {
            try
            {
                var trace = new StackTrace(true);  // fNeedFileInfo = true
                
                // Try multiple frames to find valid file info
                for (int i = frameOffset; i < trace.FrameCount && i < frameOffset + 3; i++)
                {
                    var frame = trace.GetFrame(i);
                    if (frame?.GetFileName() != null)
                    {
                        string filePath = frame.GetFileName();
                        int lineNumber = frame.GetFileLineNumber();
                        return (filePath, lineNumber);
                    }
                }
            }
            catch { }
            
            return (string.Empty, 0);
        }

        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void Log(string message, UnityEngine.Object context = null)
        {
            string stackTrace = CaptureFullStackTrace(2);
            
            if (!string.IsNullOrEmpty(stackTrace))
            {
                LogCore.LogDirect(message, stackTrace, LogType.Log, context);
            }
            else
            {
                // Fallback
                if (context != null)
                    UnityEngine.Debug.Log(message, context);
                else
                    UnityEngine.Debug.Log(message);
            }
        }

        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void LogWithStackTrace(string message, UnityEngine.Object context = null)
        {
            // Same as Log now - all methods capture stack trace
            Log(message, context);
        }

        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void Warn(string message, UnityEngine.Object context = null)
        {
            string stackTrace = CaptureFullStackTrace(2);
            
            if (!string.IsNullOrEmpty(stackTrace))
            {
                LogCore.LogDirect(message, stackTrace, LogType.Warning, context);
            }
            else
            {
                // Fallback
                if (context != null)
                    UnityEngine.Debug.LogWarning(message, context);
                else
                    UnityEngine.Debug.LogWarning(message);
            }
        }

        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void Error(string message, UnityEngine.Object context = null)
        {
            string stackTrace = CaptureFullStackTrace(2);
            
            if (!string.IsNullOrEmpty(stackTrace))
            {
                LogCore.LogDirect(message, stackTrace, LogType.Error, context);
            }
            else
            {
                // Fallback
                if (context != null)
                    UnityEngine.Debug.LogError(message, context);
                else
                    UnityEngine.Debug.LogError(message);
            }
        }

        /// <summary>
        /// Emits a log with the [SUCCESS] prefix so LevelRules can colour it distinctly.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void Success(string message, UnityEngine.Object context = null)
        {
            string stackTrace = CaptureFullStackTrace(2);
            
            if (!string.IsNullOrEmpty(stackTrace))
            {
                LogCore.LogDirect($"[SUCCESS] {message}", stackTrace, LogType.Log, context);
            }
            else
            {
                // Fallback
                if (context != null)
                    UnityEngine.Debug.Log($"[SUCCESS] {message}", context);
                else
                    UnityEngine.Debug.Log($"[SUCCESS] {message}");
            }
        }

        /// <summary>
        /// Silent/verbose log. Intended for high-frequency, low-importance messages.
        /// Emits [SLOG] prefix so LevelRules can suppress or dim it.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        public static void SLog(string message, UnityEngine.Object context = null)
        {
            string stackTrace = CaptureFullStackTrace(2);
            
            if (!string.IsNullOrEmpty(stackTrace))
            {
                LogCore.LogDirect($"[SLOG] {message}", stackTrace, LogType.Log, context);
            }
            else
            {
                // Fallback
                if (context != null)
                    UnityEngine.Debug.Log($"[SLOG] {message}", context);
                else
                    UnityEngine.Debug.Log($"[SLOG] {message}");
            }
        }
    }
}

