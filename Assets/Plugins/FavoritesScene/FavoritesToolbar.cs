using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityToolbarExtender;

[InitializeOnLoad]
public static class FavoritesToolbar
{
    static Rect lastButtonRect;

    static FavoritesToolbar()
    {
        ToolbarExtender.LeftToolbarGUI.Add(OnToolbarGUI);
    }

    static void OnToolbarGUI()
    {
        if (GUILayout.Button("★ Favorites Scene", GUILayout.Width(120)))
        {
            ShowDropdown();
        }
        lastButtonRect = GUILayoutUtility.GetLastRect();
    }

    static void ShowDropdown()
    {
        var menu = new GenericMenu();
        var scenes = EditorPrefs.GetString("FavoritesScenes", "").Split(';');
        foreach (var path in scenes.Where(s => !string.IsNullOrEmpty(s)))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            menu.AddItem(new GUIContent(name), false, () => LoadScene(path));
        }
        menu.AddSeparator("");
        menu.AddItem(new GUIContent("Настроить..."), false, () => FavoritesWindow.ShowWindow());

        if (lastButtonRect.width > 0)
            menu.DropDown(lastButtonRect);
        else
            menu.ShowAsContext();
    }

    static void LoadScene(string path)
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(path);
    }
}