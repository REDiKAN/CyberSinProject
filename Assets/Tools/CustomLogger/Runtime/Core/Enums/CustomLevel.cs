namespace CustomLogger
{
    /// <summary>
    /// Severity levels for CUL log entries.
    /// Higher numeric value = more severe. MinLogLevel filter passes entries >= configured threshold.
    /// </summary>
    public enum CustomLevel
    {
        SLog    = 0,  // Verbose / silent log
        Log     = 1,  // Normal informational log
        Success = 2,  // Operation succeeded
        Warn    = 3,  // Warning
        Error   = 4   // Error / exception
    }
}
