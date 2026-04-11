#if DEVELOPMENT_BUILD
using UnityEngine;

namespace CustomLogger
{
    /// <summary>
    /// Lightweight IMGUI overlay console for Development Builds.
    /// Activated when LogConfig.ShowRuntimeConsole is true.
    /// Added to the RuntimeBridge GameObject automatically.
    /// </summary>
    [AddComponentMenu("")]   // Hidden from Add Component menu
    public sealed class RuntimeConsole : MonoBehaviour
    {
        private const int MaxVisibleEntries = 60;

        private bool      _visible;
        private Vector2   _scrollPos;
        private GUIStyle  _labelStyle;

        private static readonly Rect ToggleButtonRect = new Rect(10, 10, 130, 28);

        private void OnGUI()
        {
            // Lazy-init style (GUISkin not available in Awake/Start)
            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize  = 11,
                    richText  = true,
                    wordWrap  = false,
                    alignment = TextAnchor.MiddleLeft,
                };
            }

            if (GUI.Button(ToggleButtonRect, _visible ? "Hide Logs [CUL]" : "Show Logs [CUL]"))
                _visible = !_visible;

            if (!_visible) return;

            float panelHeight = Screen.height / 3f;
            var panelRect = new Rect(0, 44, Screen.width, panelHeight);

            GUI.Box(panelRect, GUIContent.none);

            var scrollArea = new Rect(panelRect.x + 4, panelRect.y + 4,
                                      panelRect.width - 8, panelRect.height - 8);

            var logs = LogCore.ViewLogs;
            int start = Mathf.Max(0, logs.Count - MaxVisibleEntries);

            GUILayout.BeginArea(scrollArea);
            _scrollPos = GUILayout.BeginScrollView(_scrollPos,
                GUILayout.Width(scrollArea.width),
                GUILayout.Height(scrollArea.height));

            for (int i = start; i < logs.Count; i++)
            {
                var entry = logs[i];
                string htmlColor = LevelToHtmlColor(entry.CustomLevel);
                GUILayout.Label(
                    $"<color={htmlColor}>[{entry.Timestamp}] {entry.SourceTag} {entry.Message}</color>",
                    _labelStyle);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static string LevelToHtmlColor(CustomLevel level)
        {
            switch (level)
            {
                case CustomLevel.Error:   return "#FF6666";
                case CustomLevel.Warn:    return "#FFAA00";
                case CustomLevel.Success: return "#66FF66";
                case CustomLevel.SLog:    return "#888888";
                default:                  return "#DDDDDD";
            }
        }
    }
}
#endif
