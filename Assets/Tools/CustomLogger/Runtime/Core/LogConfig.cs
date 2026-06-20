using System.Collections.Generic;
using UnityEngine;

namespace CustomLogger
{
    [CreateAssetMenu(fileName = "CULLogConfig", menuName = "Custom Logger/Log Config")]
    public class LogConfig : ScriptableObject
    {
        [Header("Performance")]
        [Tooltip("Max log entries dequeued per frame. Prevents hitches.")]
        public int MaxProcessingPerFrame = 150;

        [Tooltip("Max entries kept in RawLogs. Oldest are removed (FIFO).")]
        public int HistoryLimit = 2000;

        [Header("Behaviour")]
        [Tooltip("Aggregate identical logs instead of duplicating them.")]
        public bool CollapseDuplicates = true;
        public bool AutoPrependClassName = true;

        [Tooltip("Pause the editor/timescale when an Error is received.")]
        public bool PauseOnError = false;

        [Tooltip("Show the in-game IMGUI console overlay in Development Builds.")]
        public bool ShowRuntimeConsole = false;

        [Header("Search")]
        [Tooltip("Milliseconds to wait after typing before applying the search filter.")]
        public int SearchDebounceMs = 250;

        [Header("Filtering")]
        [Tooltip("Log entries below this level are discarded at capture time.")]
        public CustomLevel MinLogLevel = CustomLevel.SLog;

        [Tooltip("Enable semantic ordering by severity in the console UI.")]
        public bool SortByLevel = false;

        [Header("Rules")]
        public List<SourceRule> SourceRules = new List<SourceRule>();
        public List<LevelRule>  LevelRules  = new List<LevelRule>();
        public List<TagRule>    TagRules    = new List<TagRule>();

        
        public static event System.Action OnConfigChanged;
        private int _compileCount;
        public int CompileCount => _compileCount;
        // ------------------------------------------------------------------ //
        // Singleton via Resources
        // ------------------------------------------------------------------ //

        private static LogConfig _instance;

        public static LogConfig Instance
        {
            get
            {
                if (_instance == null)
                    _instance = Resources.Load<LogConfig>("CULLogConfig");

                return _instance;
            }
        }

        // ------------------------------------------------------------------ //
        // Rule compilation
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Compiles all SourceRule and LevelRule Regex patterns.
        /// Invalid patterns are logged and their rule is disabled (IsMatch returns false).
        /// Call this after loading or modifying rules at runtime.
        /// </summary>
        public void CompileRules()
        {
            _compileCount++;
            foreach (var rule in SourceRules)
            {
                if (!rule.TryCompile(out string err))
                    Debug.LogWarning($"[CUL] SourceRule '{rule.Pattern}' is invalid: {err}");
            }

            foreach (var rule in LevelRules)
            {
                if (!rule.TryCompile(out string err))
                    Debug.LogWarning($"[CUL] LevelRule '{rule.Pattern}' is invalid: {err}");
            }
            
            foreach (var rule in TagRules)
            {
                if (!rule.TryCompile(out string err))
                    Debug.LogWarning($"[CUL] TagRule '{rule.Pattern}' is invalid: {err}");
            }
            OnConfigChanged?.Invoke();
        }

        private void OnEnable()
        {
            // Compile rules when the asset is loaded (both Editor and Runtime).
            CompileRules();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Recompile whenever values are changed in the Inspector.
            CompileRules();
        }
#endif
    }
}
