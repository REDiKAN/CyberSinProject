using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    public enum TagIgnoreMode
    {
        Soft, // Мягкое скрытие (сохраняется в памяти, фильтруется в UI)
        Hard  // Жесткое скрытие (отбрасывается при захвате)
    }

    [Serializable]
    public class TagRule
    {
        [Tooltip("Тэг для поиска в сообщении (например, [Init] или просто Init). Поддерживает регулярные выражения.")]
        public string Pattern;

        [Tooltip("Понятное имя тега для отображения и фильтрации (например: Init, Network). Если пустое — заполнится автоматически.")]
        public string TagName;

        [Tooltip("Режим игнорирования.")]
        public TagIgnoreMode IgnoreMode = TagIgnoreMode.Soft;

        [Tooltip("Игнорировать лог при совпадении (если выключено, правило игнорируется).")]
        public bool IgnoreLogs = true;

        [NonSerialized]
        private Regex _compiledPattern;

        public bool TryCompile(out string error)
        {
            error = null;
            _compiledPattern = null;

            if (string.IsNullOrEmpty(Pattern))
            {
                error = "Pattern is empty.";
                return false;
            }

            // Упрощаем: теперь просто компилируем паттерн
            try
            {
                string finalPattern = Pattern;
                if (!Pattern.StartsWith("^") && !Pattern.Contains("[") && !Pattern.Contains("\\"))
                {
                    finalPattern = $@"\[{Regex.Escape(Pattern)}\]";
                }

                _compiledPattern = new Regex(finalPattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
                return true;
            }
            catch (Exception e)
            {
                error = $"Invalid pattern '{Pattern}': {e.Message}";
                return false;
            }
        }
        
        public string GetSafeTagName()
        {
            if (!string.IsNullOrEmpty(TagName)) return TagName;
            if (string.IsNullOrEmpty(Pattern)) return "UnknownTag";
            
            // Если TagName пуст, очищаем паттерн от спецсимволов регулярных выражений
            return Pattern.Replace("[", "").Replace("]", "").Replace("^", "").Replace("$", "").Trim();
        }

        public bool IsMatch(string input)
        {
            // Проверяем только совпадение по паттерну. 
            // Лог должен идентифицировать свой тег даже тогда, когда само скрытие временно выключено.
            return _compiledPattern != null && _compiledPattern.IsMatch(input);
        }
    }
}