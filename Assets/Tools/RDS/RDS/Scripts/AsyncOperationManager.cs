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

            // �� ���������� DontDestroyOnLoad � ��������� � ������� ������
            // ������ ����� �������� � ��������, ����� �� ���������� � �����
            go.hideFlags = HideFlags.HideAndDontSave;

            // ������������� �� ������� ����� ������ ����
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        if (editorWindow != null)
            _instance._editorWindow = editorWindow;

        return _instance;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        // ���� �� ������� �� Edit Mode ��� Play Mode, ������� ��������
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

    public new Coroutine StartCoroutine(IEnumerator routine) { return base.StartCoroutine(routine); }

    // ��������� OnDestroy ��� ���������
    private void OnDestroy()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }
}
