using DialogueSystem;
using UnityEngine;

public static class CharacterDataExtensions
{
    // Int (������������)
    public static int GetVariableValue(this CharacterData data, string name, int defaultValue = 0) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.Int) return v.IntValue; return defaultValue; }
    public static void SetVariableValue(this CharacterData data, string name, int value) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.Int) v.IntValue = value; }

    // String
    public static string GetStringValue(this CharacterData data, string name, string defaultVal = "") 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.String) return v.StringValue; return defaultVal; }
    public static void SetStringValue(this CharacterData data, string name, string value) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.String) v.StringValue = value; }

    // Float
    public static float GetFloatValue(this CharacterData data, string name, float defaultVal = 0f) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.Float) return v.FloatValue; return defaultVal; }
    public static void SetFloatValue(this CharacterData data, string name, float value) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.Float) v.FloatValue = value; }

    // Bool
    public static bool GetBoolValue(this CharacterData data, string name, bool defaultVal = false) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.Bool) return v.BoolValue; return defaultVal; }
    public static void SetBoolValue(this CharacterData data, string name, bool value) 
    { if (data.TryGetVariable(name, out var v) && v.Type == VariableType.Bool) v.BoolValue = value; }

    public static bool HasVariable(this CharacterData data, string name) => data.TryGetVariable(name, out _);
}