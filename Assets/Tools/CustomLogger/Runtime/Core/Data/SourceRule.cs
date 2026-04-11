using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    [Serializable]
    public class SourceRule
    {
        public string Pattern;   // Regex applied to the stack trace
        public string TagName;   // e.g. "[UI]"
        public Color  Color = Color.white;
        public int    Priority;  // Higher wins when multiple rules match

        [Tooltip("Ignore logs that match this source rule.")]
        public bool IgnoreLogs = false;

        [Tooltip("When disabled, logs matching this source will not be ordered by severity when Sort By Level is active.")]
        public bool EnableSemanticSorting = true;

        [NonSerialized]
        private Regex _compiled;

        /// <summary>
        /// Compiles the pattern. Returns false and sets <paramref name="error"/> on failure.
        /// Safe to call multiple times.
        /// </summary>
        public bool TryCompile(out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(Pattern))
            {
                error = "Pattern is empty.";
                _compiled = null;
                return false;
            }

            try
            {
                if (Regex.IsMatch(Pattern, "^[A-Za-z0-9_]+$") )
                {
                    // Treat simple alphanumeric patterns as whole-word matches to avoid accidental substring matches
                    _compiled = new Regex("\\b" + Regex.Escape(Pattern) + "\\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
                }
                else
                {
                    _compiled = new Regex(Pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
                }

                return true;
            }
            catch (Exception e)
            {
                _compiled = null;
                error = e.Message;
                return false;
            }
        }

        public bool IsMatch(string input)
        {
            return _compiled != null && !string.IsNullOrEmpty(input) && _compiled.IsMatch(input);
        }
    }
}
