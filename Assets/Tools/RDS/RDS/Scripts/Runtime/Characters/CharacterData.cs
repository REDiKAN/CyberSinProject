using DialogueSystem;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacter", menuName = "Dialogue System/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Basic Info")]
    public string FirstName = "New";
    public string LastName = "Character";
    public Sprite Icon;

    [TextArea(3, 10)] public string Description = "";
    public Color NameColor = Color.white;

    [Header("Addressables Configuration")]
    [Tooltip(" орневой путь в Addressables, где хран€тс€ спрайты персонажа (например: 'Characters/Alise/Sprites').")]
    public string SpritesAddressPath = string.Empty;

    [Header("Novel UI Behavior")]
    [Tooltip("≈сли true, узлы Speech Novell будут автоматически включать 'Focus on speaker' при выборе этого персонажа.")]
    public bool FocusOnSpeakerByDefault = true;

    [Header("Variables")]
    public List<CharacterVariable> Variables = new List<CharacterVariable>();

    [Header("Message Prefabs")]
    public GameObject SpeechTextMessagePrefab;
    public GameObject SpeechImageMessagePrefab;
    public GameObject SpeechAudioMessagePrefab;

    public void AddVariable(string variableName = "NewVariable", int initialValue = 0) => Variables.Add(new CharacterVariable(variableName, initialValue));
    public void AddVariable(string variableName, string initialValue) => Variables.Add(new CharacterVariable(variableName, initialValue));
    public void AddVariable(string variableName, float initialValue) => Variables.Add(new CharacterVariable(variableName, initialValue));
    public void AddVariable(string variableName, bool initialValue) => Variables.Add(new CharacterVariable(variableName, initialValue));
    public void RemoveVariable(int index) { if (index >= 0 && index < Variables.Count) Variables.RemoveAt(index); }
    public bool TryGetVariable(string variableName, out CharacterVariable variable)
    {
        variable = Variables.Find(v => v.VariableName == variableName);
        return variable != null;
    }
}

[System.Serializable]
public class CharacterVariable
{
    public string VariableName = "NewVariable";
    public VariableType Type = VariableType.Int;
    public int IntValue = 0;
    public string StringValue = "";
    public float FloatValue = 0f;
    public bool BoolValue = false;
    public int Value { get => IntValue; set => IntValue = value; }
    public CharacterVariable(string name, int value) { VariableName = name; Type = VariableType.Int; IntValue = value; }
    public CharacterVariable(string name, string value) { VariableName = name; Type = VariableType.String; StringValue = value; }
    public CharacterVariable(string name, float value) { VariableName = name; Type = VariableType.Float; FloatValue = value; }
    public CharacterVariable(string name, bool value) { VariableName = name; Type = VariableType.Bool; BoolValue = value; }
}