using UnityEngine.UI;
using UnityEngine;
using TMPro;

/// <summary>
/// ����������� ���������� ����, ������������ ��� ���������� ����������
/// </summary>
public class ChatHandler : MonoBehaviour
{
    [Header("������ �� ���������� ����")]
    public ChatPanel chatPanel;
    public OptionPanel optionPanel;
    public TimerDisplayController timerDisplayController;

    [Header("Optional UI Elements Settings")]
    [Tooltip("If disabled, the 'Change Chat Name' node will be ignored for this handler.")]
    public bool useNamePanel = true;

    [Tooltip("If disabled, the 'Change Chat Icon' node will be ignored for this handler.")]
    public bool useIconPanel = true;

    [Header("�������������� ���������")]
    public bool isActiveByDefault = true;

    [Range(0, 1)]
    public float fadeDuration = 0.2f;

    public TMP_Text nameChatPanel;
    public Image iconChatPanel;

    private void Awake()
    {
        // �������������� ����������� ��� �������, ���� �� ������ ����
        if (!isActiveByDefault)
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// ����������/������������ ��� ���������� ����� ����
    /// </summary>
    public void SetActive(bool isActive)
    {
        gameObject.SetActive(isActive);

        // ������������� ����� �������� ������ �������� ���������/�������
        if (isActive)
        {
            if (chatPanel != null) chatPanel.gameObject.SetActive(true);
            if (optionPanel != null) optionPanel.gameObject.SetActive(true);
            if (timerDisplayController != null) timerDisplayController.gameObject.SetActive(true);
        }
        else
        {
            if (chatPanel != null) chatPanel.gameObject.SetActive(false);
            if (optionPanel != null) optionPanel.gameObject.SetActive(false);
            if (timerDisplayController != null) timerDisplayController.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// ��������� ������������ �������� �����������
    /// </summary>
    public bool ValidateSetup()
    {
        bool isValid = true;

        if (chatPanel == null)
        {
            Debug.LogError($"ChatHandler '{name}' requires a ChatPanel component!", this);
            isValid = false;
        }

        if (optionPanel == null)
        {
            Debug.LogWarning($"ChatHandler '{name}' has no OptionPanel. Option selection will not work.", this);
        }

        if (timerDisplayController == null)
        {
            Debug.LogWarning($"ChatHandler '{name}' has no TimerDisplayController. Timers will not display.", this);
        }

        return isValid;
    }
}

