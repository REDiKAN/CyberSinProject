using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace CustomLogger.Editor
{
    public enum ExportFormat { Txt, Json }

    public static class LogExporter
    {
        /// <summary>
        /// Exports <paramref name="logs"/> to <paramref name="path"/> in the requested format.
        /// Logs a warning and returns silently on any IO or serialization failure.
        /// </summary>
        public static void Export(List<LogEntry> logs, string path, ExportFormat format)
        {
            if (logs == null || string.IsNullOrEmpty(path)) return;

            try
            {
                if (format == ExportFormat.Json)
                    ExportJson(logs, path);
                else
                    ExportTxt(logs, path);
            }
            catch (Exception e)
            {
                Debug.LogError($"[CUL] Export failed: {e.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        // .txt
        // ------------------------------------------------------------------ //

        private static void ExportTxt(List<LogEntry> logs, string path)
        {
            var sb = new StringBuilder(logs.Count * 128);

            foreach (var entry in logs)
            {
                sb.Append('[').Append(entry.Timestamp).Append(']');
                sb.Append('[').Append(entry.SourceTag).Append(']');
                sb.Append('[').Append(entry.CustomLevel).Append("] ");
                sb.AppendLine(entry.Message);

                if (!string.IsNullOrEmpty(entry.StackTrace))
                {
                    sb.AppendLine(entry.StackTrace);
                }

                sb.AppendLine();
            }

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        // ------------------------------------------------------------------ //
        // .json  (JsonUtility — no external dependencies)
        // ------------------------------------------------------------------ //

        [Serializable]
        private class EntryDto
        {
            public string Timestamp;
            public string Source;
            public string Level;
            public string Message;
            public string StackTrace;
        }

        [Serializable]
        private class ExportDto
        {
            public string         ExportedAt;
            public int            TotalEntries;
            public List<EntryDto> Entries;
        }

        private static void ExportJson(List<LogEntry> logs, string path)
        {
            var dto = new ExportDto
            {
                ExportedAt   = DateTime.Now.ToString("o"),
                TotalEntries = logs.Count,
                Entries      = new List<EntryDto>(logs.Count),
            };

            foreach (var entry in logs)
            {
                dto.Entries.Add(new EntryDto
                {
                    Timestamp  = entry.Timestamp,
                    Source     = entry.SourceTag,
                    Level      = entry.CustomLevel.ToString(),
                    Message    = entry.Message,
                    StackTrace = entry.StackTrace,
                });
            }

            File.WriteAllText(path, JsonUtility.ToJson(dto, prettyPrint: true), Encoding.UTF8);
        }
    }
}
