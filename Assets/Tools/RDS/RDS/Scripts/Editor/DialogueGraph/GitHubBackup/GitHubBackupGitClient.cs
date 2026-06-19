#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using CustomLogger;

namespace DialogueSystem.Editor.GitHubBackup
{
    public class GitHubBackupGitClient
    {
        private const int TIMEOUT_SECONDS = 30;
        private const string LOG_PREFIX = "[GitHubBackup]";

        public async Task<(bool success, string output, string error)> ExecuteGitCommandAsync(
            string worktreePath,
            string arguments,
            string patForLogging = null)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = worktreePath,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                startInfo.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
                startInfo.EnvironmentVariables["GCM_INTERACTIVE"] = "never";
                startInfo.EnvironmentVariables["GCM_MODAL_PROMPT"] = "0";
                startInfo.EnvironmentVariables["GIT_ASKPASS"] = "";
                startInfo.EnvironmentVariables["SSH_ASKPASS"] = "";
                startInfo.EnvironmentVariables["GIT_CREDENTIAL_HELPER"] = "";

                using (var process = new Process { StartInfo = startInfo })
                {
                    var outputBuilder = new StringBuilder();
                    var errorBuilder = new StringBuilder();

                    process.OutputDataReceived += (sender, e) =>
                    {
                        if (e.Data != null)
                            outputBuilder.AppendLine(e.Data);
                    };
                    process.ErrorDataReceived += (sender, e) =>
                    {
                        if (e.Data != null)
                            errorBuilder.AppendLine(e.Data);
                    };

                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    var completedTask = Task.Run(() => process.WaitForExit(TIMEOUT_SECONDS * 1000));
                    await completedTask;

                    if (!process.HasExited)
                    {
                        process.Kill();
                        var errorMsg = $"Git command timed out after {TIMEOUT_SECONDS} seconds";
                        CUL.LogError($"{LOG_PREFIX} {errorMsg}");
                        return (false, "", errorMsg);
                    }

                    var output = outputBuilder.ToString();
                    var error = errorBuilder.ToString();
                    var success = process.ExitCode == 0;

                    if (!success)
                    {
                        var maskedArgs = MaskSensitiveData(arguments, patForLogging);
                        CUL.LogError($"{LOG_PREFIX} Git command failed: git {maskedArgs}");
                        CUL.LogError($"{LOG_PREFIX} Exit code: {process.ExitCode}");
                        if (!string.IsNullOrEmpty(error))
                            CUL.LogError($"{LOG_PREFIX} Error: {error}");
                    }

                    return (success, output, error);
                }
            }
            catch (Exception ex)
            {
                var errorMsg = $"Failed to execute git command: {ex.Message}";
                CUL.LogError($"{LOG_PREFIX} {errorMsg}");
                return (false, "", errorMsg);
            }
        }

        public async Task<bool> CheckGitAvailableAsync()
        {
            var (success, output, _) = await ExecuteGitCommandAsync(".", "--version");
            return success && output.Contains("git version");
        }

        public async Task<bool> CheckRemoteAccessibleAsync(string url, string pat)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(pat))
                return false;

            var authenticatedUrl = InjectPAT(url, pat);
            var maskedUrl = MaskPAT(url);

            var (success, _, _) = await ExecuteGitCommandAsync(
                ".",
                $"-c credential.helper= ls-remote {authenticatedUrl}",
                pat
            );

            if (success)
                CUL.Log($"{LOG_PREFIX} Remote accessible: {maskedUrl}");
            else
                CUL.LogError($"{LOG_PREFIX} Remote not accessible: {maskedUrl}");

            return success;
        }

        public string InjectPAT(string url, string pat)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(pat))
                return url;

            if (url.StartsWith("https://github.com/"))
            {
                return url.Replace("https://github.com/", $"https://x-access-token:{pat}@github.com/");
            }

            return url;
        }

        public string MaskPAT(string url)
        {
            if (string.IsNullOrEmpty(url))
                return url;

            if (url.Contains("x-access-token:"))
            {
                var atIndex = url.IndexOf('@');
                var tokenStartIndex = url.IndexOf("x-access-token:") + "x-access-token:".Length;

                if (atIndex > tokenStartIndex)
                {
                    return url.Substring(0, tokenStartIndex) + "***" + url.Substring(atIndex);
                }
            }

            return url;
        }

        private string MaskSensitiveData(string data, string pat)
        {
            if (string.IsNullOrEmpty(data) || string.IsNullOrEmpty(pat))
                return data;

            return data.Replace(pat, "***");
        }
    }
}
#endif