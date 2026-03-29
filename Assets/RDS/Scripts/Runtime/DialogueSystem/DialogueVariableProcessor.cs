using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace DialogueSystem
{
    public static class DialogueVariableProcessor
    {
        private static readonly Regex BlockRegex = new Regex(@"\{(?<content>[^}]+)\}", RegexOptions.Compiled);
        private static readonly Regex VarRegex = new Regex(@"(?<char>[a-zA-Z_][a-zA-Z0-9_]*)\.(?<var>[a-zA-Z_][a-zA-Z0-9_]*)", RegexOptions.Compiled);

        // [NEW] Regex для переменных диалога ($.propertyName)
        // Обязательно указываем \. (точку) после $, т.к. синтаксис: {$.varName}
        private static readonly Regex DialogVarRegex = new Regex(
            @"\$\.(?<var>[a-zA-Z_][a-zA-Z0-9_]*)",
            RegexOptions.Compiled);

        // [NEW] Добавлен параметр DialogueContext
        public static string ProcessText(string text, CharacterData currentSpeaker = null, DialogueContext context = null)
        {
            if (string.IsNullOrEmpty(text)) return text;

            return BlockRegex.Replace(text, match =>
            {
                try
                {
                    string content = match.Groups["content"].Value;
                    string format = null;

                    // Извлекаем формат specifier (например, {Var:C})
                    int formatIndex = content.LastIndexOf(':');
                    if (formatIndex > 0)
                    {
                        format = content.Substring(formatIndex + 1);
                        content = content.Substring(0, formatIndex);
                    }

                    // ─── [NEW] ШАГ 1: Подстановка переменных диалога ($.имя) ───
                    string mathExpression = DialogVarRegex.Replace(content, m =>
                    {
                        string varName = m.Groups["var"].Value;

                        // Сначала проверяем int-переменные
                        if (context != null
                            && context.IntVariables.TryGetValue(varName, out int intVal))
                            return intVal.ToString();

                        // Затем string-переменные
                        if (context != null
                            && context.StringVariables.TryGetValue(varName, out string strVal))
                            return $"\"{strVal}\"";

                        Debug.LogWarning($"[Variables] Exposed property '{varName}' не найден");
                        return "0";
                    });

                    // ─── ШАГ 2: Подстановка переменных персонажей ───
                    mathExpression = VarRegex.Replace(mathExpression, m =>
                    {
                        string charName = m.Groups["char"].Value;
                        string varName = m.Groups["var"].Value;
                        CharacterData charData = ResolveCharacter(charName, currentSpeaker);

                        if (charData == null) return "0";

                        // Built-in свойства имени
                        if (varName.Equals("name", StringComparison.OrdinalIgnoreCase) ||
                            varName.Equals("fullname", StringComparison.OrdinalIgnoreCase))
                            return $"\"{charData.FirstName} {charData.LastName}\"";
                        if (varName.Equals("firstname", StringComparison.OrdinalIgnoreCase) ||
                            varName.Equals("first", StringComparison.OrdinalIgnoreCase))
                            return $"\"{charData.FirstName}\"";
                        if (varName.Equals("lastname", StringComparison.OrdinalIgnoreCase) ||
                            varName.Equals("last", StringComparison.OrdinalIgnoreCase))
                            return $"\"{charData.LastName}\"";

                        // Переменные персонажа
                        if (charData.TryGetVariable(varName, out var variable))
                            return variable.Value.ToString();

                        Debug.LogWarning($"[Variables] Переменная '{varName}' не найдена у '{charName}'");
                        return "0";
                    });

                    // ─── [NEW] ШАГ 3: Обработка чисто строковых значений ───
                    string trimmed = mathExpression.Trim();
                    if (trimmed.StartsWith("\"") && trimmed.EndsWith("\""))
                    {
                        return trimmed.Substring(1, trimmed.Length - 2);
                    }

                    // ─── ШАГ 4: Математика и форматирование ───
                    int result = MathEvaluator.Evaluate(mathExpression);
                    return FormatValue(result, format);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Variables] Ошибка вычисления: {e.Message}");
                    return "[ERROR]";
                }
            });
        }

        private static CharacterData ResolveCharacter(string name, CharacterData speaker)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string lower = name.ToLower();
            if (lower == "self") return speaker;
            if (lower == "player") return CharacterManager.Instance?.GetCharacter("Player");
            return CharacterManager.Instance?.GetCharacter(name);
        }

        private static string FormatValue(int value, string format)
        {
            if (string.IsNullOrEmpty(format)) return value.ToString();
            switch (format.ToUpper())
            {
                case "C": return $"{value:C0}";
                case "P": return $"{value}%";
                case "N": return $"{value:N0}";
                case "+": return value >= 0 ? $"+{value}" : value.ToString();
                case "R": return ToRoman(value);
                default: return value.ToString();
            }
        }

        private static string ToRoman(int number)
        {
            if (number < 1 || number > 3999) return number.ToString();
            string[] m = { "", "M", "MM", "MMM" };
            string[] c = { "", "C", "CC", "CCC", "CD", "D", "DC", "DCC", "DCCC", "CM" };
            string[] x = { "", "X", "XX", "XXX", "XL", "L", "LX", "LXX", "LXXX", "XC" };
            string[] i = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
            return m[number / 1000] + c[(number % 1000) / 100] + x[(number % 100) / 10] + i[number % 10];
        }

        private static class MathEvaluator
        {
            public static int Evaluate(string expression)
            {
                if (string.IsNullOrEmpty(expression)) return 0;
                return ParseExpression(new Tokenizer(expression));
            }

            private static int ParseExpression(Tokenizer t)
            {
                int value = ParseTerm(t);
                while (t.Current == '+' || t.Current == '-')
                {
                    char op = t.Current;
                    t.Next();
                    int right = ParseTerm(t);
                    value = op == '+' ? value + right : value - right;
                }
                return value;
            }

            private static int ParseTerm(Tokenizer t)
            {
                int value = ParseFactor(t);
                while (t.Current == '*' || t.Current == '/')
                {
                    char op = t.Current;
                    t.Next();
                    int right = ParseFactor(t);
                    value = op == '*' ? value * right : value / right;
                }
                return value;
            }

            private static int ParseFactor(Tokenizer t)
            {
                if (t.Current == '(')
                {
                    t.Next();
                    int val = ParseExpression(t);
                    if (t.Current == ')') t.Next();
                    return val;
                }
                if (t.Current == '-')
                {
                    t.Next();
                    return -ParseFactor(t);
                }
                return t.ParseNumber();
            }

            private class Tokenizer
            {
                private readonly string _text;
                private int _pos;
                public char Current => _pos < _text.Length ? _text[_pos] : '\0';

                public Tokenizer(string text) { _text = text.Replace(" ", ""); _pos = 0; }
                public void Next() { _pos++; }

                public int ParseNumber()
                {
                    int start = _pos;
                    while (_pos < _text.Length && (char.IsDigit(_text[_pos]) || _text[_pos] == '-')) _pos++;
                    if (int.TryParse(_text.Substring(start, _pos - start), out int val)) return val;
                    return 0;
                }
            }
        }
    }
}
