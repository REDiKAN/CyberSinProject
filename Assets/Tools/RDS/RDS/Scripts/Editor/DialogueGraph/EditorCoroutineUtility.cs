using System.Collections;
using UnityEditor;
using UnityEngine;

public static class EditorCoroutineUtility
{
    private class Runner : EditorWindow
    {
        private static Runner _instance;
        public static Runner Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = CreateInstance<Runner>();
                    _instance.titleContent = new GUIContent("Editor Coroutine Runner");
                    _instance.ShowUtility();
                    _instance.hideFlags = HideFlags.HideAndDontSave;
                }
                return _instance;
            }
        }

        private void OnGUI()
        {
            // This window is invisible and only exists to start Editor Coroutines
        }

        public void StartEditorCoroutine(IEnumerator routine)
            => StartCoroutine(routine);
    }

    public static void StartCoroutine(IEnumerator routine, EditorWindow ownerWindow = null) 
        => Runner.Instance.StartEditorCoroutine(routine);
}