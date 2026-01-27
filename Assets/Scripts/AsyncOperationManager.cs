using System.Collections;
using UnityEngine;
using UnityEditor;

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
            DontDestroyOnLoad(go);

            go.hideFlags = HideFlags.HideAndDontSave;
        }

        if (editorWindow != null)
            _instance._editorWindow = editorWindow;

        return _instance;
    }

    public Coroutine StartCoroutine(IEnumerator routine) { return base.StartCoroutine(routine); }
}