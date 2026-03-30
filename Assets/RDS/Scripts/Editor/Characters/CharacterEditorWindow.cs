using DialogueSystem;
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
        // Если были изменения и персонаж выбран
        if (_isCharacterDirty && selectedCharacter != null)
        {
            try
            {
                EditorUtility.SetDirty(selectedCharacter);
                AssetDatabase.SaveAssets();
                Debug.Log($"Character {selectedCharacter.name} saved on window close.");

                _isCharacterDirty = false;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error saving character on exit: {e.Message}");
            }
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
            GUIUtility.ExitGUI(); // Выходим из текущего GUI цикла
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
        // Показываем прогресс-бар
        var progressDialog = ProgressDialog.Show("Auto-saving character", "Saving character data...");
        yield return null;

        try
        {
            EditorUtility.SetDirty(selectedCharacter);
            AssetDatabase.SaveAssets();

            Debug.Log($"Character {selectedCharacter.name} auto-saved");
            _isCharacterDirty = false;

            // if (progressDialog != null) progressDialog.UpdateProgress(1.0f, "Done");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error auto-saving character: {e.Message}");
        }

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
                {
                    // Создаем копию состояния (это тоже может быть тяжело, если персонаж огромный, но это делается редко)
                    _lastSavedCharacterState = Instantiate(selectedCharacter);
                }
                MarkDirty();

                // Сбрасываем фокус с поля поиска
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

        // Basic Info
        EditorGUILayout.LabelField("Basic Information", EditorStyles.boldLabel);
        string firstNameControlId = "FirstName_" + selectedCharacter.GetInstanceID();
        string lastNameControlId = "LastName_" + selectedCharacter.GetInstanceID();
        string descriptionControlId = "Description_" + selectedCharacter.GetInstanceID();

        EditorGUI.BeginChangeCheck();
        selectedCharacter.FirstName = EditorGUILayout.TextField("First Name", selectedCharacter.FirstName);
        if (EditorGUI.EndChangeCheck()) MarkDirty();

        EditorGUI.BeginChangeCheck();
        selectedCharacter.LastName = EditorGUILayout.TextField("Last Name", selectedCharacter.LastName);
        if (EditorGUI.EndChangeCheck()) MarkDirty();

        selectedCharacter.Icon = (Sprite)EditorGUILayout.ObjectField("Icon", selectedCharacter.Icon, typeof(Sprite), false);

        EditorGUI.BeginChangeCheck();
        selectedCharacter.Description = EditorGUILayout.TextArea(selectedCharacter.Description, GUILayout.Height(60));
        if (EditorGUI.EndChangeCheck()) MarkDirty();

        selectedCharacter.NameColor = EditorGUILayout.ColorField("Name Color", selectedCharacter.NameColor);

        EditorGUILayout.Space();
        EditorGUILayout.Space();

        // Message Sending
        EditorGUILayout.LabelField("Message Sending", EditorStyles.boldLabel);
        selectedCharacter.RequireButtonPressForMessages = EditorGUILayout.Toggle(
            "Require Button Press",
            selectedCharacter.RequireButtonPressForMessages
        );
        EditorGUILayout.HelpBox(
            selectedCharacter.RequireButtonPressForMessages ?
            "Messages will require player button press to continue." :
            "Messages will auto-continue after delay.",
            MessageType.Info
        );
        EditorGUILayout.Space();

        // Message Prefabs
        EditorGUILayout.LabelField("Message Prefabs", EditorStyles.boldLabel);
        DrawPrefabFieldWithValidation("Speech Text Message", ref selectedCharacter.SpeechTextMessagePrefab, typeof(SpeechTextMessage));
        DrawPrefabFieldWithValidation("Speech Image Message", ref selectedCharacter.SpeechImageMessagePrefab, typeof(SpeechImageMessage));
        DrawPrefabFieldWithValidation("Speech Audio Message", ref selectedCharacter.SpeechAudioMessagePrefab, typeof(SpeechAudioMessage));
        EditorGUILayout.Space();

        // === ОБНОВЛЕННАЯ СЕКЦИЯ VARIABLES ===
        EditorGUILayout.LabelField("Variables", EditorStyles.boldLabel);
        variablesScrollPosition = EditorGUILayout.BeginScrollView(variablesScrollPosition, GUILayout.Height(250));

        for (int i = 0; i < selectedCharacter.Variables.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();

            // Имя переменной
            selectedCharacter.Variables[i].VariableName = EditorGUILayout.TextField(
                GUIContent.none,
                selectedCharacter.Variables[i].VariableName,
                GUILayout.Width(120)
            );

            // Тип переменной (Dropdown)
            selectedCharacter.Variables[i].Type = (VariableType)EditorGUILayout.EnumPopup(
                selectedCharacter.Variables[i].Type,
                GUILayout.Width(60)
            );

            // Значение в зависимости от типа
            switch (selectedCharacter.Variables[i].Type)
            {
                case VariableType.Int:
                    selectedCharacter.Variables[i].IntValue = EditorGUILayout.IntField(
                        GUIContent.none,
                        selectedCharacter.Variables[i].IntValue,
                        GUILayout.Width(80)
                    );
                    break;

                case VariableType.String:
                    selectedCharacter.Variables[i].StringValue = EditorGUILayout.TextField(
                        GUIContent.none,
                        selectedCharacter.Variables[i].StringValue,
                        GUILayout.Width(80)
                    );
                    break;

                case VariableType.Float:
                    selectedCharacter.Variables[i].FloatValue = EditorGUILayout.FloatField(
                        GUIContent.none,
                        selectedCharacter.Variables[i].FloatValue,
                        GUILayout.Width(80)
                    );
                    break;

                case VariableType.Bool:
                    selectedCharacter.Variables[i].BoolValue = EditorGUILayout.Toggle(
                        GUIContent.none,
                        selectedCharacter.Variables[i].BoolValue,
                        GUILayout.Width(60)
                    );
                    break;
            }

            // Кнопка удаления
            if (GUILayout.Button("X", GUILayout.Width(20)))
            {
                variableToRemove = i;
                MarkDirty();
            }

            EditorGUILayout.EndHorizontal();

            if (GUI.changed) MarkDirty();
        }

        EditorGUILayout.EndScrollView();

        // Кнопка добавления с выбором типа
        if (GUILayout.Button("Add Variable"))
        {
            // Показываем меню с выбором типа
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Int"), false, () => {
                selectedCharacter.AddVariable("NewVariable", 0);
                MarkDirty();
            });
            menu.AddItem(new GUIContent("String"), false, () => {
                selectedCharacter.AddVariable("NewVariable", "");
                MarkDirty();
            });
            menu.AddItem(new GUIContent("Float"), false, () => {
                selectedCharacter.AddVariable("NewVariable", 0f);
                MarkDirty();
            });
            menu.AddItem(new GUIContent("Bool"), false, () => {
                selectedCharacter.AddVariable("NewVariable", false);
                MarkDirty();
            });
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
            RefreshCharacterList();
            selectedCharacter = newCharacter;
            // Инициализируем состояние для автосохранения
            _lastSavedCharacterState = Instantiate(selectedCharacter);
            MarkDirty();
        }
    }

    private void SaveCharacter()
    {
        if (selectedCharacter == null) return;

        EditorUtility.SetDirty(selectedCharacter);
        AssetDatabase.SaveAssets();

        // Обновляем состояние последнего сохраненного персонажа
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
            AssetDatabase.DeleteAsset(path);
            RefreshCharacterList();
            selectedCharacter = null;
            _lastSavedCharacterState = null; // Очищаем состояние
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