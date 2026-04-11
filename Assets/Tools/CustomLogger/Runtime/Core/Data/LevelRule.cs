using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomLogger
{
    [Serializable]
    public class LevelRule
    {
        public string      Pattern;    // Regex applied to the log message
        public CustomLevel LevelType;
        public Color       Color = Color.white;

        [NonSerialized]
        private Regex _compiled;

        /// <summary>
        /// Compiles the pattern. Returns false and sets <paramref name="error"/> on failure.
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
                _compiled = new Regex(Pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase);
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
