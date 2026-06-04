using DialogueSystem;
using DialogueSystem.Editor;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class CharacterEditorWindow : EditorWindow
{
    private List<CharacterData> characters = new List<CharacterData>();
    private CharacterData selectedCharacter;
    private Vector2 scrollPosition;
    private string searchString = "";

    private Vector2 characterListScrollPosition;
    private Vector2 variablesScrollPosition;
    private int variableToRemove = -1;

    private float _lastChangeTime;
    private const float DEBOUNCE_DELAY = 0.5f;
    private CharacterData _lastSavedCharacterState;

    private List<CharacterData> _filteredCharactersCache = new List<CharacterData>();
    private bool _isFilterDirty = true;

    private bool _isCharacterDirty = false;

    [MenuItem("Dialog System/Character Editor")]
    public static void ShowWindow() => GetWindow<CharacterEditorWindow>("Character Editor");

    private void OnEnable()
    {
        RefreshCharacterList();
        MarkDirty();
    }

    private void OnDisable() => SaveOnExit();
    private void SaveOnExit()
    {
        if (_isCharacterDirty && selectedCharacter != null)
        {
            try
            {
                EditorUtility.SetDirty(selectedCharacter);
                AssetDatabase.SaveAssets();
                CharacterChangeNotifier.NotifySaved(selectedCharacter);
                Debug.Log($"Character {selectedCharacter.name} saved on window close.");
                _isCharacterDirty = false;
            }
            catch (Exception e) { Debug.LogError($"Error saving character on exit: {e.Message}"); }
        }
    }

    private void OnGUI()
    {
        DrawToolbar();
        EditorGUILayout.BeginHorizontal();
        DrawCharacterList();
        DrawCharacterDetails();
        EditorGUILayout.EndHorizontal();

        if (variableToRemove != -1)
        {
            selectedCharacter.RemoveVariable(variableToRemove);
            MarkDirty();
            variableToRemove = -1;
            GUIUtility.ExitGUI();
        }
    }

    private void MarkDirty()
    {
        _lastChangeTime = Time.realtimeSinceStartup;
        _isCharacterDirty = true;
    }

    private void AutoSaveCharacter()
    {
        if (selectedCharacter == null) return;
        if (Time.realtimeSinceStartup - _lastChangeTime < DEBOUNCE_DELAY)
            return;
        if (!_isCharacterDirty) return;

        AsyncOperationManager.GetInstance(this).StartCoroutine(SaveCharacterAsync());
    }

    private IEnumerator SaveCharacterAsync()
    {
        var progressDialog = ProgressDialog.Show("Auto-saving character", "Saving character data...");
        yield return null;
        try
        {
            EditorUtility.SetDirty(selectedCharacter);
            AssetDatabase.SaveAssets();
            CharacterChangeNotifier.NotifySaved(selectedCharacter);
            Debug.Log($"Character {selectedCharacter.name} auto-saved");
            _isCharacterDirty = false;
        }
        catch (Exception e) { Debug.LogError($"Error auto-saving character: {e.Message}"); }
        progressDialog.CloseWhenDone();
    }

    private bool HasCharacterChanged(CharacterData currentCharacter)
    {
        if (_lastSavedCharacterState == null)
            return true;

        // Сравниваем основные поля
        if (_lastSavedCharacterState.FirstName != currentCharacter.FirstName ||
            _lastSavedCharacterState.LastName != currentCharacter.LastName ||
            _lastSavedCharacterState.Icon != currentCharacter.Icon ||
            _lastSavedCharacterState.Description != currentCharacter.Description ||
            _lastSavedCharacterState.NameColor != currentCharacter.NameColor ||
            _lastSavedCharacterState.SpeechTextMessagePrefab != currentCharacter.SpeechTextMessagePrefab ||
            _lastSavedCharacterState.SpeechImageMessagePrefab != currentCharacter.SpeechImageMessagePrefab ||
            _lastSavedCharacterState.SpeechAudioMessagePrefab != currentCharacter.SpeechAudioMessagePrefab)
        {
            return true;
        }

        // Сравниваем переменные
        if (_lastSavedCharacterState.Variables.Count != currentCharacter.Variables.Count)
            return true;

        for (int i = 0; i < _lastSavedCharacterState.Variables.Count; i++)
        {
            if (_lastSavedCharacterState.Variables[i].VariableName != currentCharacter.Variables[i].VariableName ||
                _lastSavedCharacterState.Variables[i].Value != currentCharacter.Variables[i].Value)
            {
                return true;
            }
        }

        return false;
    }

    // === ОБНОВЛЕННЫЙ МЕТОД ПАНЕЛИ ИНСТРУМЕНТОВ ===
    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("Create New", EditorStyles.toolbarButton))
        {
            // Сбрасываем фокус перед созданием нового персонажа
            EditorGUI.FocusTextInControl(null);
            EditorGUIUtility.editingTextField = false;
            CreateNewCharacter();
        }
        if (GUILayout.Button("Save", EditorStyles.toolbarButton) && selectedCharacter != null)
        {
            SaveCharacter(); // Ручное сохранение по-прежнему работает
        }
        if (GUILayout.Button("Delete", EditorStyles.toolbarButton) && selectedCharacter != null)
        {
            // Сбрасываем фокус перед удалением персонажа
            EditorGUI.FocusTextInControl(null);
            EditorGUIUtility.editingTextField = false;
            DeleteCharacter();
        }

        GUILayout.FlexibleSpace();

        string newSearchString = EditorGUILayout.TextField(searchString, EditorStyles.toolbarSearchField, GUILayout.Width(200));

        // Обновляем фильтр только если строка поиска изменилась
        if (newSearchString != searchString)
        {
            searchString = newSearchString;
            _isFilterDirty = true; // Помечаем, что нужно пересчитать список

            // Сбрасываем фокус корректно
            if (string.IsNullOrEmpty(searchString))
            {
                EditorGUI.FocusTextInControl(null);
                selectedCharacter = null; // Опционально, если нужно сбрасывать выбор
            }
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawCharacterList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(250));
        EditorGUILayout.LabelField("Characters", EditorStyles.boldLabel);

        // Пересчитываем список только если он "грязный" (изменился поиск или список персонажей)
        if (_isFilterDirty)
        {
            _filteredCharactersCache.Clear();
            if (string.IsNullOrEmpty(searchString))
                _filteredCharactersCache.AddRange(characters);

            else
            {
                var lowerSearch = searchString.ToLower();
                // Используем foreach вместо Where/ToList для избежания аллокаций
                foreach (var c in characters)
                {
                    if (c.name.ToLower().Contains(lowerSearch))
                        _filteredCharactersCache.Add(c);
                }
            }

            // Если выбранный персонаж не входит в новый список, сбрасываем выбор
            if (selectedCharacter != null && !_filteredCharactersCache.Contains(selectedCharacter))
                selectedCharacter = null;

            _isFilterDirty = false;
        }

        // Рисуем список из кэша
        characterListScrollPosition = EditorGUILayout.BeginScrollView(characterListScrollPosition, GUILayout.ExpandHeight(true));

        foreach (var character in _filteredCharactersCache)
        {
            bool isSelected = (selectedCharacter == character);
            // Используем стиль кнопки, чтобы клик обрабатывался корректно
            if (GUILayout.Toggle(isSelected, character.name, EditorStyles.toolbarButton) && !isSelected)
            {
                selectedCharacter = character;

                if (selectedCharacter != null)
                    _lastSavedCharacterState = Instantiate(selectedCharacter);
                MarkDirty();

                GUI.FocusControl(null);
            }
        }
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawCharacterDetails()
    {

        EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        if (selectedCharacter == null)
        {
            EditorGUILayout.HelpBox("Select a character or create a new one", UnityEditor.MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }

        EditorGUI.BeginChangeCheck();

        EditorGUILayout.LabelField("Basic Information", EditorStyles.boldLabel);
        selectedCharacter.FirstName = EditorGUILayout.TextField("First Name", selectedCharacter.FirstName);
        selectedCharacter.LastName = EditorGUILayout.TextField("Last Name", selectedCharacter.LastName);
        selectedCharacter.Icon = (Sprite)EditorGUILayout.ObjectField("Icon", selectedCharacter.Icon, typeof(Sprite), false);
        selectedCharacter.Description = EditorGUILayout.TextArea(selectedCharacter.Description, GUILayout.Height(60));
        selectedCharacter.NameColor = EditorGUILayout.ColorField("Name Color", selectedCharacter.NameColor);

        selectedCharacter.SpritesAddressPath = EditorGUILayout.TextField(
            new GUIContent("Sprites Address Path", "Корневой путь в Addressables для спрайтов"),
            selectedCharacter.SpritesAddressPath);
        if (GUILayout.Button("Test Scan (Log to Console)", EditorStyles.miniButton))
        {
        #if UNITY_EDITOR
            var settings = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null)
            {
                int count = settings.groups.SelectMany(g => g.entries)
                    .Count(e => e.address.StartsWith(selectedCharacter.SpritesAddressPath.TrimEnd('/')));
                UnityEngine.Debug.Log($"[Addressables] Found {count} entries starting with '{selectedCharacter.SpritesAddressPath}'");
            }
        #endif
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Novel UI Behavior", EditorStyles.boldLabel);
        selectedCharacter.FocusOnSpeakerByDefault = EditorGUILayout.Toggle(
            new GUIContent("Focus on Speaker (Default)",
                "Если true, узлы Speech Novell будут автоматически включать 'Focus on speaker' при выборе этого персонажа."),
            selectedCharacter.FocusOnSpeakerByDefault
        );

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Message Prefabs", EditorStyles.boldLabel);
        DrawPrefabFieldWithValidation("Speech Text Message", ref selectedCharacter.SpeechTextMessagePrefab, typeof(SpeechTextMessage));
        DrawPrefabFieldWithValidation("Speech Image Message", ref selectedCharacter.SpeechImageMessagePrefab, typeof(SpeechImageMessage));
        DrawPrefabFieldWithValidation("Speech Audio Message", ref selectedCharacter.SpeechAudioMessagePrefab, typeof(SpeechAudioMessage));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Variables", EditorStyles.boldLabel);
        variablesScrollPosition = EditorGUILayout.BeginScrollView(variablesScrollPosition, GUILayout.Height(250));
        for (int i = 0; i < selectedCharacter.Variables.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            selectedCharacter.Variables[i].VariableName = EditorGUILayout.TextField(GUIContent.none, selectedCharacter.Variables[i].VariableName, GUILayout.Width(120));
            selectedCharacter.Variables[i].Type = (VariableType)EditorGUILayout.EnumPopup(selectedCharacter.Variables[i].Type, GUILayout.Width(60));

            switch (selectedCharacter.Variables[i].Type)
            {
                case VariableType.Int: selectedCharacter.Variables[i].IntValue = EditorGUILayout.IntField(GUIContent.none, selectedCharacter.Variables[i].IntValue, GUILayout.Width(80)); break;
                case VariableType.String: selectedCharacter.Variables[i].StringValue = EditorGUILayout.TextField(GUIContent.none, selectedCharacter.Variables[i].StringValue, GUILayout.Width(80)); break;
                case VariableType.Float: selectedCharacter.Variables[i].FloatValue = EditorGUILayout.FloatField(GUIContent.none, selectedCharacter.Variables[i].FloatValue, GUILayout.Width(80)); break;
                case VariableType.Bool: selectedCharacter.Variables[i].BoolValue = EditorGUILayout.Toggle(GUIContent.none, selectedCharacter.Variables[i].BoolValue, GUILayout.Width(60)); break;
            }
            if (GUILayout.Button("X", GUILayout.Width(20))) { variableToRemove = i; MarkDirty(); }
            EditorGUILayout.EndHorizontal();
            if (GUI.changed) MarkDirty();
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Avatar Variations", EditorStyles.boldLabel);
        if (GUILayout.Button("Add Avatar Variation"))
        {
            selectedCharacter.AvatarVariations.Add(new AvatarVariation { Name = "New Avatar" });
            MarkDirty();
        }

        for (int i = 0; i < selectedCharacter.AvatarVariations.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            selectedCharacter.AvatarVariations[i].Name = EditorGUILayout.TextField("Name", selectedCharacter.AvatarVariations[i].Name);
            selectedCharacter.AvatarVariations[i].Image = (Sprite)EditorGUILayout.ObjectField(selectedCharacter.AvatarVariations[i].Image, typeof(Sprite), false, GUILayout.Width(60));
            if (GUILayout.Button("X", GUILayout.Width(20)))
            {
                selectedCharacter.AvatarVariations.RemoveAt(i);
                MarkDirty();
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
            if (GUI.changed) MarkDirty();
        }
        EditorGUILayout.EndScrollView();
        if (GUILayout.Button("Add Variable"))
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Int"), false, () => { selectedCharacter.AddVariable("NewVariable", 0); MarkDirty(); });
            menu.AddItem(new GUIContent("String"), false, () => { selectedCharacter.AddVariable("NewVariable", ""); MarkDirty(); });
            menu.AddItem(new GUIContent("Float"), false, () => { selectedCharacter.AddVariable("NewVariable", 0f); MarkDirty(); });
            menu.AddItem(new GUIContent("Bool"), false, () => { selectedCharacter.AddVariable("NewVariable", false); MarkDirty(); });
            menu.ShowAsContext();
        }
        if (EditorGUI.EndChangeCheck()) MarkDirty();
        EditorGUILayout.EndVertical();
    }
    private void DrawPrefabFieldWithValidation(string label, ref GameObject prefab, System.Type expectedComponentType)
    {
        prefab = (GameObject)EditorGUILayout.ObjectField(label, prefab, typeof(GameObject), false);
        if (prefab == null)
        {
            EditorGUILayout.HelpBox("⚠️ Not assigned", MessageType.Warning);
        }
        else
        {
            // Проверяем, есть ли нужный компонент, реализующий IMessageObject
            var component = prefab.GetComponent(expectedComponentType);
            if (component != null && component is IMessageObject)
            {
                EditorGUILayout.HelpBox("✅ Valid: implements IMessageObject", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("❌ Invalid: missing required component or it doesn't implement IMessageObject", MessageType.Error);
            }
        }
        // Обновляем время после изменения префаба
        if (GUI.changed)
            MarkDirty();
    }

    private void CreateNewCharacter()
    {
        EditorGUI.FocusTextInControl(null);
        EditorGUIUtility.editingTextField = false;

        var newCharacter = CreateInstance<CharacterData>();
        newCharacter.name = "NewCharacter";
        var path = EditorUtility.SaveFilePanelInProject(
            "Create Character",
            "NewCharacter",
            "asset",
            "Please enter a file name to save the character");
        if (!string.IsNullOrEmpty(path))
        {
            AssetDatabase.CreateAsset(newCharacter, path);
            AssetDatabase.SaveAssets();
            CharacterChangeNotifier.NotifySaved(newCharacter);
            RefreshCharacterList();
            selectedCharacter = newCharacter;
            _lastSavedCharacterState = Instantiate(selectedCharacter);
            MarkDirty();
        }
    }

    private void SaveCharacter()
    {
        if (selectedCharacter == null) return;

        EditorUtility.SetDirty(selectedCharacter);
        AssetDatabase.SaveAssets();
        CharacterChangeNotifier.NotifySaved(selectedCharacter);

        _lastSavedCharacterState = Instantiate(selectedCharacter);

        Debug.Log($"Character {selectedCharacter.name} saved successfully");
    }

    private void DeleteCharacter()
    {
        if (EditorUtility.DisplayDialog(
            "Delete Character",
            $"Are you sure you want to delete {selectedCharacter.name}?",
            "Delete",
            "Cancel"))
        {
            var path = AssetDatabase.GetAssetPath(selectedCharacter);
            string charName = selectedCharacter.name;
            AssetDatabase.DeleteAsset(path);
            CharacterChangeNotifier.NotifyDeleted(charName);
            RefreshCharacterList();
            selectedCharacter = null;
            _lastSavedCharacterState = null;
        }
    }

    private void RefreshCharacterList()
    {
        characters.Clear();
        var guids = AssetDatabase.FindAssets("t:CharacterData");
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var character = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
            if (character != null)
                characters.Add(character);
        }
    }
}