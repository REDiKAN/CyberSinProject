using System.Collections;
using UnityEditor;
using UnityEngine;

public class AsyncOperationManager : MonoBehaviour
{
    private static AsyncOperationManager _instance;
    private EditorWindow _editorWindow;

    public static AsyncOperationManager GetInstance(EditorWindow editorWindow = null)
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("AsyncOperationManager");
            _instance = go.AddComponent<AsyncOperationManager>();

            // Не используем DontDestroyOnLoad в редакторе в обычном смысле
            // Вместо этого скрываем и помечаем, чтобы не сохранялся в сцену
            go.hideFlags = HideFlags.HideAndDontSave;

            // Подписываемся на события смены режима игры
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        if (editorWindow != null)
            _instance._editorWindow = editorWindow;

        return _instance;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        // Если мы выходим из Edit Mode или Play Mode, убиваем менеджер
        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
        {
            if (_instance != null)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                DestroyImmediate(_instance.gameObject);
                _instance = null;
            }
        }
    }

    public Coroutine StartCoroutine(IEnumerator routine) { return base.StartCoroutine(routine); }

    // Добавляем OnDestroy для страховки
    private void OnDestroy()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }
}