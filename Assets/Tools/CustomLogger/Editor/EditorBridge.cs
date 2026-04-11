using UnityEditor;

namespace CustomLogger.Editor
{
    /// <summary>
    /// Drives LogCore.ProcessQueue() in the Editor and wires up side-effects
    /// (PauseOnError, LogWindow refresh).
    ///
    /// [InitializeOnLoad] ensures the static ctor runs on every domain reload
    /// so log capture is active before the user presses Play.
    /// </summary>
    [InitializeOnLoad]
    public static class EditorBridge
    {
        static EditorBridge()
        {
            // Initialize the pipeline on the main thread so _configCache is set
            // before background threads start arriving.
            LogCore.Initialize();
            EditorConsoleImporter.ImportExistingLogs();

            EditorApplication.update  += OnEditorUpdate;
            LogCore.OnErrorReceived   += OnErrorReceived;
        }

        private static void OnEditorUpdate()
        {
            LogCore.ProcessQueue();
        }

        private static void OnErrorReceived()
        {
            var config = LogConfig.Instance;
            if (config != null && config.PauseOnError && !EditorApplication.isPaused)
                EditorApplication.isPaused = true;
        }
    }
}
