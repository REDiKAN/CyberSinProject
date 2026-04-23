using CustomLogger;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SceneAutoLoader
{
    static SceneAutoLoader()
    {
        CUL.Success($"SceneAutoLoader инициализирован...");
        var bootScene = EditorBuildSettings.scenes[0];
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(bootScene.path);
        
        if (sceneAsset != null)
        {
            EditorSceneManager.playModeStartScene = sceneAsset;
            CUL.Log($"[Editor] Авто-запуск установлен на: {sceneAsset.name}");
        }
    }
}