#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Systems.Core.Addressables;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

public static class ProjectAddressablesSetup
{
    private const string SettingsFolder = "Assets/AddressableAssetsData";
    private const string GroupName = "Project Content";
    private static readonly string[] SupportedExtensions =
    {
        ".asset", ".prefab", ".png", ".jpg", ".jpeg", ".svg", ".uxml", ".uss", ".renderTexture",
        ".mp4", ".wav", ".ogg", ".mp3"
    };

    private static readonly (string Root, string Prefix)[] LegacyRoots =
    {
        ("Assets/Content/LegacyResources", ""),
        ("Assets/Tools/RDS/RDS/Content/LegacyResources", "RDS"),
        ("Assets/Resources", ""),
        ("Assets/Tools/RDS/RDS/Scripts/Resources", "RDS"),
        ("Assets/Content", "Content")
    };

    [MenuItem("CyberSin/Addressables/Setup Project Addressables")]
    public static void Setup()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings ??
                       AddressableAssetSettings.Create(SettingsFolder, "AddressableAssetSettings", true, true);
        AddressableAssetSettingsDefaultObject.Settings = settings;

        var group = settings.FindGroup(GroupName) ??
                    settings.CreateGroup(GroupName, false, false, true,
                        new List<AddressableAssetGroupSchema>(),
                        typeof(BundledAssetGroupSchema),
                        typeof(ContentUpdateGroupSchema));

        var entries = new List<ProjectGuidMap.Entry>();

        foreach (var assetPath in EnumerateLegacyAssetPaths())
        {
            var guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrWhiteSpace(guid))
            {
                continue;
            }

            var address = GetLegacyAddress(assetPath);
            if (string.IsNullOrWhiteSpace(address))
            {
                continue;
            }

            var entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = address;
            entry.SetLabel(ProjectAssetCache.PreloadLabel, true, true);
            var assetType = AssetDatabase.GetMainAssetTypeAtPath(assetPath);
            entries.Add(new ProjectGuidMap.Entry
            {
                Guid = guid,
                Address = address,
                AssetType = assetType?.AssemblyQualifiedName
            });
        }

        var mapPath = "Assets/Systems/Core/Addressables/ProjectGuidMap.asset";
        var map = AssetDatabase.LoadAssetAtPath<ProjectGuidMap>(mapPath);
        if (map == null)
        {
            map = ScriptableObject.CreateInstance<ProjectGuidMap>();
            AssetDatabase.CreateAsset(map, mapPath);
        }

        map.SetEntries(entries.OrderBy(x => x.Address, StringComparer.Ordinal).ToList());
        EditorUtility.SetDirty(map);

        var mapGuid = AssetDatabase.AssetPathToGUID(mapPath);
        var mapEntry = settings.CreateOrMoveEntry(mapGuid, group);
        mapEntry.address = ProjectAssetCache.GuidMapAddress;
        mapEntry.SetLabel(ProjectAssetCache.PreloadLabel, true, true);

        AssetDatabase.SaveAssets();
        settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
        AssetDatabase.Refresh();

        Debug.Log($"Addressables setup complete. Registered {entries.Count} legacy assets.");
    }

    [InitializeOnLoadMethod]
    private static void SetupOnEditorLoad()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            Setup();
        };
    }

    public static string GetLegacyAddress(string assetPath)
    {
        foreach (var (root, prefix) in LegacyRoots)
        {
            if (!assetPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relativePath = assetPath.Substring(root.Length).TrimStart('/', '\\');
            var withoutExtension = Path.ChangeExtension(relativePath, null)?.Replace('\\', '/');
            if (string.IsNullOrWhiteSpace(withoutExtension))
            {
                return null;
            }

            return string.IsNullOrEmpty(prefix) ? withoutExtension : $"{prefix}/{withoutExtension}";
        }

        return null;
    }

    public static T LoadByLegacyAddress<T>(string address) where T : UnityEngine.Object
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        foreach (var (root, prefix) in LegacyRoots)
        {
            var candidateAddresses = new List<string> { address };
            if (!string.IsNullOrEmpty(prefix) && address.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            {
                candidateAddresses.Add(address.Substring(prefix.Length + 1));
            }

            if (!string.IsNullOrEmpty(prefix))
            {
                candidateAddresses.Add($"{prefix}/{address}");
            }

            foreach (var candidateAddress in candidateAddresses.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var candidates = new[]
                {
                    $"{root}/{candidateAddress}",
                    $"{root}/{candidateAddress}.asset",
                    $"{root}/{candidateAddress}.png",
                    $"{root}/{candidateAddress}.jpg",
                    $"{root}/{candidateAddress}.jpeg",
                    $"{root}/{candidateAddress}.svg",
                    $"{root}/{candidateAddress}.uxml",
                    $"{root}/{candidateAddress}.uss",
                    $"{root}/{candidateAddress}.prefab"
                };

                foreach (var candidate in candidates)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<T>(candidate);
                    if (asset != null)
                    {
                        return asset;
                    }
                }
            }
        }

        return null;
    }

    private static IEnumerable<string> EnumerateLegacyAssetPaths()
    {
        foreach (var (root, _) in LegacyRoots)
        {
            if (!AssetDatabase.IsValidFolder(root))
            {
                continue;
            }

            foreach (var guid in AssetDatabase.FindAssets(string.Empty, new[] { root }))
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(assetPath))
                {
                    continue;
                }

                var extension = Path.GetExtension(assetPath);
                if (!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                yield return assetPath;
            }
        }
    }
}
#endif
