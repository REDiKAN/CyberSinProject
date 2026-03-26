using UnityEngine;

public static class CharacterDataExtensions
{
    public static int GetVariableValue(this CharacterData data, string name, int defaultValue = 0)
    {
        if (data.TryGetVariable(name, out var variable))
            return variable.Value;
        return defaultValue;
    }

    public static void SetVariableValue(this CharacterData data, string name, int value)
    {
        if (data.TryGetVariable(name, out var variable))
            variable.Value = value;
        else
            Debug.LogWarning($"[CharacterData] Переменная '{name}' не найдена для сохранения");
    }

    public static void AddToVariable(this CharacterData data, string name, int amount)
    {
        if (data.TryGetVariable(name, out var variable))
            variable.Value += amount;
        else
            Debug.LogWarning($"[CharacterData] Переменная '{name}' не найдена для изменения");
    }

    public static bool HasVariable(this CharacterData data, string name)
    {
        return data.TryGetVariable(name, out _);
    }

    public static void SetOrCreateVariable(this CharacterData data, string name, int value)
    {
        if (data.TryGetVariable(name, out var variable))
            variable.Value = value;
        else
            data.Variables.Add(new CharacterVariable(name, value));
    }
}