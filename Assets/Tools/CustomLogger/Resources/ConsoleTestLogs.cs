using CustomLogger;
using UnityEngine;

public class MyMonoBehaviour : MonoBehaviour
{
    void Start()
    {
        CUL.Log("Hello!");                          // Normal log
        CUL.Warn("This is a warning");              // Warning
        CUL.Error("Something went wrong");          // Error
        CUL.Success("Level loaded successfully!");  // Success (custom [SUCCESS] prefix)
        CUL.SLog("Verbose internal message");       // Silent/verbose (custom [SLOG] prefix)
        
        // All methods accept an optional context object
        CUL.Log("Player spawned", context: this);
    }
}