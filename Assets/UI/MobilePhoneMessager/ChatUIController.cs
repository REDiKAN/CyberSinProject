using UnityEngine;
using UnityEngine.UIElements;

public class ChatUIController : MonoBehaviour
{
    private VisualElement _bottomPart;
    private VisualElement _contentContainer;


    void Start()
    {
        var uidocument = GetComponent<UIDocument>();
        var root = uidocument.rootVisualElement;

        _bottomPart = root.Q("BottomPart");
        _contentContainer = root.Q("ContentContainer");

        _bottomPart.RegisterCallback<MouseDownEvent>(OnMouseDown);
    }

    private void OnMouseDown(MouseDownEvent evt)
    {
        _contentContainer.ToggleInClassList("UserMessageSelect");
        Debug.Log("Клик");
    }

    private void OnDestroy()
    {
        if (_bottomPart != null)
        {
            _bottomPart.UnregisterCallback<MouseDownEvent>(OnMouseDown);
        }
    }
}