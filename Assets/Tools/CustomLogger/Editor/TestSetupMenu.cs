using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CustomLogger.Editor
{
    public static class TestSetupMenu
    {
        [MenuItem("Tools/Custom Logger/Setup Test Configuration")]
        public static void SetupTestConfig()
        {
            // Find or create LogConfig
            LogConfig config = LogConfig.Instance;
            if (config == null)
            {
                // Create new config
                string path = "Assets/Resources/CULLogConfig.asset";
                System.IO.Directory.CreateDirectory("Assets/Resources");
                config = ScriptableObject.CreateInstance<LogConfig>();
                AssetDatabase.CreateAsset(config, path);
            }

            // Clear existing rules
            config.SourceRules.Clear();
            config.LevelRules.Clear();

            // Add Source Rules for different systems
            config.SourceRules.Add(new SourceRule
            {
                Pattern = @"TestLogsFromNetwork",
                TagName = "[NETWORK]",
                Color = new Color(0.3f, 0.7f, 1f),  // Light blue
                Priority = 10
            });

            config.SourceRules.Add(new SourceRule
            {
                Pattern = @"TestLogsFromGameplay",
                TagName = "[GAMEPLAY]",
                Color = new Color(0.2f, 1f, 0.2f),  // Green
                Priority = 10
            });

            config.SourceRules.Add(new SourceRule
            {
                Pattern = @"TestLogsFromAudio",
                TagName = "[AUDIO]",
                Color = new Color(1f, 0.8f, 0.2f),  // Orange/Yellow
                Priority = 10
            });

            config.SourceRules.Add(new SourceRule
            {
                Pattern = @"UISystem",
                TagName = "[UI]",
                Color = new Color(1f, 0.3f, 0.7f),  // Pink/Magenta
                Priority = 10
            });

            config.SourceRules.Add(new SourceRule
            {
                Pattern = @"MoneySystem",
                TagName = "[ECONOMY]",
                Color = new Color(1f, 0.84f, 0f),  // Gold
                Priority = 10
            });

            // Add Level Rules for message prefixes
            config.LevelRules.Add(new LevelRule
            {
                Pattern = @"\[SUCCESS\]",
                LevelType = CustomLevel.Success
            });

            config.LevelRules.Add(new LevelRule
            {
                Pattern = @"\[SLOG\]",
                LevelType = CustomLevel.SLog
            });

            // Mark as dirty and save
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[CUL] Test configuration created/updated successfully!");
        }
    }
}
