using UnityEngine;
using System.Collections.Generic;
using UnityEditor;

public class FavoritesData : ScriptableObject
{
    public List<string> scenePaths = new List<string>();
    private static FavoritesData _instance;
    public static FavoritesData Instance
    {
        get
        {
            if (_instance == null)
            {
                var guids = AssetDatabase.FindAssets("t:FavoritesData");
                if (guids.Length > 0)
                    _instance = AssetDatabase.LoadAssetAtPath<FavoritesData>(AssetDatabase.GUIDToAssetPath(guids[0]));
                else
                    _instance = CreateInstance<FavoritesData>();
            }
            return _instance;
        }
    }
}