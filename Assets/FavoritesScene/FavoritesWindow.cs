using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;

public class FavoritesWindow : EditorWindow
{
    private ReorderableList _list;
    private List<string> _scenePaths;

    [MenuItem("Tools/Favorites Scene")]
    public static void ShowWindow()
    {
        GetWindow<FavoritesWindow>("Favorites Scene");
    }

    private void OnEnable()
    {
        _scenePaths = EditorPrefs.GetString("FavoritesScenes", "").Split(';').ToList();
        _scenePaths.RemoveAll(string.IsNullOrEmpty);

        _list = new ReorderableList(_scenePaths, typeof(string), true, true, true, true);
        _list.drawElementCallback = (rect, index, active, focused) =>
        {
            _scenePaths[index] = EditorGUI.TextField(rect, _scenePaths[index]);
        };
        _list.onRemoveCallback = list =>
        {
            _scenePaths.RemoveAt(list.index);
            Save();
        };
        _list.onReorderCallback = list => Save();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Избранное сцен", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // Кнопка добавить текущую сцену
        if (GUILayout.Button("Добавить текущую сцену"))
        {
            var currentScene = EditorSceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(currentScene) && !_scenePaths.Contains(currentScene))
            {
                _scenePaths.Add(currentScene);
                Save();
            }
        }

        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Перетащите сцену сюда:");
        var dropRect = GUILayoutUtility.GetRect(0, 50, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "Перетащите .unity файл", EditorStyles.helpBox);

        if (dropRect.Contains(Event.current.mousePosition) &&
            DragAndDrop.paths.Length > 0 &&
            DragAndDrop.paths[0].EndsWith(".unity"))
        {
            var path = DragAndDrop.paths[0];
            if (!_scenePaths.Contains(path))
            {
                _scenePaths.Add(path);
                Save();
            }
            DragAndDrop.AcceptDrag();
            Event.current.Use();
        }

        EditorGUILayout.Space();
        _list.DoLayoutList();
        EditorGUILayout.Space();

        if (GUILayout.Button("Сохранить"))
            Save();
    }

    private void Save()
        => EditorPrefs.SetString("FavoritesScenes", string.Join(";", _scenePaths.Where(s => !string.IsNullOrEmpty(s))));
}