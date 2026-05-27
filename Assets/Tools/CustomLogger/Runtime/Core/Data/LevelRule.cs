using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    [Serializable]
    public class LevelRule
    {
        [Tooltip("Regex applied to the log message. Use comma to specify multiple patterns (treated as OR).")]
        public string      Pattern;
        public CustomLevel LevelType;
        public Color       Color = Color.white;

        [NonSerialized]
        private List<Regex> _compiledPatterns;

        public bool TryCompile(out string error)
        {
            error = null;
            _compiledPatterns = null;

            if (string.IsNullOrEmpty(Pattern))
            {
                error = "Pattern is empty.";
                return false;
            }

            var parts = Pattern.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                error = "Pattern is empty.";
                return false;
            }

            _compiledPatterns = new List<Regex>(parts.Length);

            foreach (var raw in parts)
            {
                var part = raw.Trim();
                if (string.IsNullOrEmpty(part)) continue;

                try
                {
                    _compiledPatterns.Add(new Regex(part, RegexOptions.Compiled | RegexOptions.IgnoreCase));
                }
                catch (Exception e)
                {
                    _compiledPatterns = null;
                    error = $"Invalid pattern '{part}': {e.Message}";
                    return false;
                }
            }

            if (_compiledPatterns.Count == 0)
            {
                error = "No valid patterns found.";
                return false;
            }

            return true;
        }

        public bool IsMatch(string input)
        {
            if (_compiledPatterns == null || string.IsNullOrEmpty(input)) return false;
            foreach (var rx in _compiledPatterns)
            {
                if (rx.IsMatch(input)) return true;
            }
            return false;
        }
    }
}