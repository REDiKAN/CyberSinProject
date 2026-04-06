using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// ��������� ���� - ����� ����� � ���������� ����
/// �� ����� ���� ������ ��� ���������
/// </summary>
public class EntryNode : BaseNode
{
    /// <summary>
    /// ������������� ���������� ����
    /// </summary>
    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "START";
        EntryPoint = true;

        // ������� �������� ����
        var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
        outputPort.portName = "Next";
        outputContainer.Add(outputPort);

        // �������� ���������
        DialogueSettingsData settings = null;
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
            settings = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
        }

        bool canMove = settings != null && settings.General.EnableEntryNodeMovement;

        // �����: ��������� ��� ������� capabilities ��� ���������� ������ � ������
        capabilities = Capabilities.Selectable | Capabilities.Collapsible | Capabilities.Movable;

        // ������������ � ����������� �� ��������� �����������
        if (!canMove)
        {
            capabilities &= ~Capabilities.Movable;
        }

        capabilities &= ~Capabilities.Deletable; // ��������� �������� ������

        // ��������� ��������� ����
        RefreshExpandedState();
        RefreshPorts();

        // ��������� �����
        styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("DefNode"));
    }

    public override string SerializeNodeData()
    {
        return null;
    }

    public override void DeserializeNodeData(string jsonData)
    {
        // �������������� ������ �� JSON � ����
    }
}