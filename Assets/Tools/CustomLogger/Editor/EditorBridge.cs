using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using System.Linq;

namespace CustomLogger.Editor
{
    [InitializeOnLoad]
    public static class EditorBridge
    {
        static EditorBridge()
        {
            Initialize();
        }

        private static void Initialize()
        {
            LogCore.Initialize();
            
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;

            LogCore.OnErrorReceived -= OnErrorReceived;
            LogCore.OnErrorReceived += OnErrorReceived;

            // ИСПРАВЛЕНО: Подписываемся на завершение компиляции, чтобы ловить ошибки 
            // даже если домен не перезагружается из-за сбоя в синтаксисе.
            CompilationPipeline.assemblyCompilationFinished -= OnCompilationFinished;
            CompilationPipeline.assemblyCompilationFinished += OnCompilationFinished;

            EditorApplication.delayCall += () => 
            {
                EditorConsoleImporter.ImportExistingLogs();
            };
        }

        private static void OnCompilationFinished(string assemblyPath, CompilerMessage[] messages)
        {
            // Если компиляция провалилась, заставляем импортер вытащить логи ошибок
            if (messages.Any(m => m.type == CompilerMessageType.Error))
            {
                EditorApplication.delayCall += EditorConsoleImporter.ImportExistingLogs;
            }
        }

        private static void OnEditorUpdate()
        {
            LogCore.ProcessQueue();
        }

        private static void OnErrorReceived()
        {
            var config = LogConfig.Instance;
            if (config != null && config.PauseOnError && !EditorApplication.isPaused)
            {
                EditorApplication.isPaused = true;
                Debug.LogWarning("[CUL] Editor paused due to an error log.");
            }
        }
    }
}