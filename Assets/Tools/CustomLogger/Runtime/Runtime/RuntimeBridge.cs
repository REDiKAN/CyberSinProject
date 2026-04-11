#if DEVELOPMENT_BUILD
using UnityEngine;

namespace CustomLogger
{
    /// <summary>
    /// Drives LogCore.ProcessQueue() in Development Builds.
    /// Created automatically at runtime via [RuntimeInitializeOnLoadMethod].
    /// Not present in Release builds or in the Editor (EditorBridge handles the Editor).
    /// </summary>
    [AddComponentMenu("")]   // Hidden from Add Component menu
    public sealed class RuntimeBridge : MonoBehaviour
    {
        private static RuntimeBridge _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (_instance != null) return;

            var go = new GameObject("[CUL RuntimeBridge]");
            _instance = go.AddComponent<RuntimeBridge>();
            DontDestroyOnLoad(go);

            var config = LogConfig.Instance;
            if (config != null && config.ShowRuntimeConsole)
                go.AddComponent<RuntimeConsole>();
        }

        private void Update()
        {
            LogCore.ProcessQueue();
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
    }
}
#endif
