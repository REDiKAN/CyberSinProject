using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;

public class ProgressDialog : EditorWindow
{
    private VisualElement _root;
    private ProgressBar _progressBar;
    private Label _statusLabel;
    private Button _cancelButton;
    private float _progress;
    private string _status;
    private System.Action _onCancel;
    private bool _isCancelled;

    public static ProgressDialog Show(string title, string initialStatus, System.Action onCancel = null)
    {
        var window = CreateInstance<ProgressDialog>();
        window.titleContent = new GUIContent(title);
        window.minSize = new Vector2(400, 150);
        window._status = initialStatus;
        window._onCancel = onCancel;
        window.ShowUtility();
        window.Initialize();
        return window;
    }

    private void Initialize()
    {
        _root = rootVisualElement;
        _root.style.paddingTop = 15;

        _statusLabel = new Label(_status)
        {
            style = {
                unityFontStyleAndWeight = FontStyle.Bold,
                marginBottom = 15,
                whiteSpace = WhiteSpace.Normal,
                alignItems = Align.FlexStart
            }
        };
        _root.Add(_statusLabel);

        _progressBar = new ProgressBar
        {
            lowValue = 0,
            highValue = 1,
            value = 0,
            style = { marginBottom = 15 }
        };
        _root.Add(_progressBar);

        _cancelButton = new Button(CancelOperation)
        {
            text = "Cancel",
            style = {
                alignSelf = Align.FlexEnd,
                width = 100
            }
        };
        _root.Add(_cancelButton);
    }

    public void UpdateProgress(float progress, string status = null)
    {
        _progress = Mathf.Clamp01(progress);
        if (!string.IsNullOrEmpty(status))
        {
            _status = status;
        }

        EditorApplication.delayCall += () =>
        {
            if (_progressBar != null)
            {
                _progressBar.value = _progress;
                _statusLabel.text = $"{_status} ({Mathf.Round(_progress * 100)}%)";
            }
        };
    }

    public bool IsCancelled()
    {
        return _isCancelled;
    }

    private void CancelOperation()
    {
        _isCancelled = true;
        if (_onCancel != null)
        {
            _onCancel();
        }
        Close();
    }

    public void CloseWhenDone()
    {
        EditorApplication.delayCall += () =>
        {
            if (_progress >= 1.0f && !_isCancelled)
            {
                Close();
            }
            else
            {
                EditorApplication.delayCall += CloseWhenDone;
            }
        };
    }
}