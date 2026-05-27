using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    [Serializable]
    public class SourceRule
    {
        [Tooltip("Regex applied to the stack trace. Use comma to specify multiple patterns (treated as OR).")]
        public string Pattern;
        public string TagName;
        public Color  Color = Color.white;
        public int    Priority;

        [Tooltip("Ignore logs that match this source rule.")]
        public bool IgnoreLogs = false;

        [Tooltip("When disabled, logs matching this source will not be ordered by severity when Sort By Level is active.")]
        public bool EnableSemanticSorting = true;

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
                    Regex rx;
                    if (Regex.IsMatch(part, @"^[A-Za-z0-9_]+$"))
                    {
                        rx = new Regex("\\b" + Regex.Escape(part) + "\\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
                    }
                    else
                    {
                        rx = new Regex(part, RegexOptions.Compiled | RegexOptions.IgnoreCase);
                    }
                    _compiledPatterns.Add(rx);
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