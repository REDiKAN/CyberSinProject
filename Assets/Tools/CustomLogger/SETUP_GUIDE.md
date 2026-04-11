# Custom Unity Logger (CUL) - Setup Guide

## Quick Setup (5 minutes)

### Step 1: Create the Log Config Asset

1. **Open your Unity project**
2. **Navigate to folder:** `Assets/CustomLogger/Resources/`
3. **Right-click in the folder** → **Create** → **Custom Logger** → **Log Config**
4. **Name it exactly:** `CULLogConfig`

> **Why?** The singleton pattern in `LogConfig.cs` loads via `Resources.Load<LogConfig>("CULLogConfig")`. The asset must be named exactly this way.

### Step 2: Configure Rules in the Inspector

Select the `CULLogConfig` asset and open the Inspector. You'll see:

#### **Performance Settings**
- **Max Processing Per Frame:** 150 (prevents frame hitches)
- **History Limit:** 2000 (max entries kept in memory)

#### **Behaviour Settings**
- **Collapse Duplicates:** Toggle to merge identical logs
- **Pause On Error:** Check to pause when an Error log appears
- **Show Runtime Console:** Enable to see IMGUI overlay in Development Builds

#### **Search**
- **Search Debounce Ms:** 250 (wait time before filtering applies)

#### **Filtering**
- **Min Log Level:** Choose minimum severity (SLog, Log, Success, Warn, Error)
  - Logs below this level are discarded at capture

#### **Rules** (Optional but Useful)

**SourceRules** — Tag logs by their call site (stack trace pattern):
```
Pattern:    Regex to match the caller (e.g. "PlayerController|EnemyAI")            Simple alphanumeric patterns like "UI" are treated as whole-word matches,
            so they will not match substrings inside names like "UnityEngine".TagName:    Display tag (e.g. "[Player]", "[AI]")
Color:      Tag color in the window
Priority:   Higher priority wins when multiple rules match
IgnoreLogs: When checked, logs matching this source are discarded and not shown in the logger.
```

Example:
- Pattern: `PlayerController` → TagName: `[Player]` → Color: Blue
- Pattern: `EnemyAI` → TagName: `[Enemy]` → Color: Red
- Pattern: `Debug|Telemetry` → IgnoreLogs: true → Logs from debug sources are hidden

**LevelRules** — Color logs by message content:
```
Pattern:    Regex to match the message (e.g. "ERROR|CRITICAL")
LevelType:  Override the log level (SLog, Log, Success, Warn, Error)
Color:      Text color in the window
```

Example:
- Pattern: `\[SUCCESS\]` → LevelType: Success → Color: Green
- Pattern: `\[SLOG\]` → LevelType: SLog → Color: Gray

### Step 3: Open the Logger Window

**Menu:** `Window` → **`Custom Logger`** (or press **Shift+Ctrl+L**)

The window shows:
- **Toolbar:** Clear / Save / Collapse / Pause on Error / Search
- **Filter Bar:** Toggle log levels and source tags to show/hide
- **Log List:** Virtual scrolling of all captured logs
- **Details Panel:** Full message, stack trace, copy/open script buttons

### Step 4: Use CUL.Log() in Your Scripts

```csharp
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
```

**Logs appear instantly in the Custom Logger window** (if it's open).

---

## Log Levels (Severity Order)

| Level   | Value | Use Case |
|---------|-------|----------|
| SLog    | 0     | High-frequency, verbose logs (framerate, ticks) |
| Log     | 1     | Normal informational messages |
| Success | 2     | Operation succeeded (custom prefix `[SUCCESS]`) |
| Warn    | 3     | Warnings (potential issues) |
| Error   | 4     | Errors / exceptions |

---

## API Reference

```csharp
// All methods are decorated with [Conditional("UNITY_EDITOR")] 
// and [Conditional("DEVELOPMENT_BUILD")]
// → Zero overhead in Release builds

CUL.Log(string message, Object context = null);
CUL.Warn(string message, Object context = null);
CUL.Error(string message, Object context = null);
CUL.Success(string message, Object context = null);
CUL.SLog(string message, Object context = null);
```

---

## Troubleshooting

**Q: Logs not appearing in the Custom Logger window?**
- A: Ensure `CULLogConfig` asset exists at `Assets/CustomLogger/Resources/CULLogConfig`
- Check that the asset name is **exactly** `CULLogConfig`
- Open the window via `Window → Custom Logger`

**Q: Rules aren't being applied?**
- A: Invalid Regex patterns are logged as warnings in the Console
- Check Console for validation errors
- Ensure patterns are valid regular expressions

**Q: Performance issues / frame hitches?**
- A: Reduce `Max Processing Per Frame` (default 150)
- Reduce `History Limit` (default 2000)
- Use `Min Log Level` filter to exclude SLog entries

**Q: Logs appear in Console but not Custom Logger?**
- A: Ensure the asset is loaded and configured:
  ```csharp
  if (LogConfig.Instance == null)
      Debug.LogError("LogConfig not found in Resources/CULLogConfig");
  ```

---

## File Structure

```
Assets/CustomLogger/
├── Runtime/
│   ├── Core/
│   │   ├── CUL.cs                 ← Public API (entry point)
│   │   ├── LogConfig.cs           ← Configuration ScriptableObject
│   │   ├── Enums/
│   │   │   └── CustomLevel.cs     ← Severity levels
│   │   └── Data/
│   │       ├── SourceRule.cs      ← Source-based tagging
│   │       └── LevelRule.cs       ← Content-based coloring
│   └── Runtime/
│       ├── RuntimeBridge.cs       ← Runtime hook into logging
│       └── RuntimeConsole.cs      ← In-game IMGUI overlay
├── Editor/
│   ├── LogWindow.cs               ← EditorWindow UI (UIToolkit)
│   ├── EditorBridge.cs            ← Editor integration
│   ├── LogExporter.cs             ← Save/export functionality
│   ├── LogFilter.cs               ← Filtering logic
│   └── LogSorter.cs               ← Sorting logic
├── Resources/
│   └── CULLogConfig.asset         ← ← Create this asset here!
└── UI/
    └── (UI resources)
```

---

## Build & Runtime Behavior

| Context | Behavior |
|---------|----------|
| **Editor** | All logs captured and displayed in Custom Logger window |
| **Development Build** | Logs captured (requires `DEVELOPMENT_BUILD` symbol) |
| **Release Build** | Calls completely stripped by C# compiler (zero overhead) |

---

## Advanced: Regex Pattern Examples

### Source Patterns (stack trace matching)
```
PlayerController          ← Matches class name
.*Manager                 ← Matches any *Manager class
(Player\|Enemy).*Script   ← Matches PlayerScript or EnemyScript
```

### Level Patterns (message matching)
```
\[SUCCESS\]              ← Matches [SUCCESS] prefix
\[SLOG\]                 ← Matches [SLOG] prefix
ERROR|CRITICAL           ← Matches "ERROR" or "CRITICAL"
^(Null|Missing).*        ← Matches lines starting with Null or Missing
```

---

## Next Steps

1. ✅ Create `CULLogConfig` asset
2. ✅ Configure performance / behaviour settings
3. ✅ Add Source and Level rules (optional)
4. ✅ Open `Window → Custom Logger`
5. ✅ Call `CUL.Log()` from any script
6. 📊 Use the Details panel to copy stack traces or navigate to source code
7. 💾 Export logs via the Save button for bug reports
