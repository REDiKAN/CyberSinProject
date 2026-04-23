using UnityEditor;
using UnityEngine;

namespace CustomLogger.Editor
{
    /// <summary>
    /// Связующее звено между LogCore и редактором Unity.
    /// </summary>
    [InitializeOnLoad]
    public static class EditorBridge
    {
        static EditorBridge()
        {
            // Вызывается автоматически при старте и после Assembly Reload
            Initialize();
        }

        private static void Initialize()
        {
            // 1. Сброс и подготовка ядра
            LogCore.Initialize();
            
            // 2. Подписка на обновление редактора для прокачки очереди логов
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;

            // 3. Подписка на ошибки для функции Pause On Error
            LogCore.OnErrorReceived -= OnErrorReceived;
            LogCore.OnErrorReceived += OnErrorReceived;

            // 4. Импорт логов из системного буфера Unity.
            // Делаем это через delayCall, чтобы Unity успела наполнить нативный буфер
            // после перезагрузки скриптов.
            EditorApplication.delayCall += () => 
            {
                EditorConsoleImporter.ImportExistingLogs();
            };
        }

        private static void OnEditorUpdate()
        {
            // Обработка очереди логов. Без этого логи не попадут из ConcurrentQueue в RawLogs.
            LogCore.ProcessQueue();
        }

        private static void OnErrorReceived()
        {
            // Реализация функции Pause On Error
            var config = LogConfig.Instance;
            if (config != null && config.PauseOnError && !EditorApplication.isPaused)
            {
                EditorApplication.isPaused = true;
                // Не используем CUL.Log здесь, чтобы не зациклиться
                Debug.LogWarning("[CUL] Editor paused due to an error log.");
            }
        }
    }
}