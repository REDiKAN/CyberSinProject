using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// ��������� ������, ������������ ���������� ���������� ���.
    /// ������������� ��������������, ����� ���������� �������� ��� ����� ����.
    /// </summary>
    public class SelectionInfoPanel : VisualElement
    {
        private Label _countLabel;

        public SelectionInfoPanel()
        {
            // 1. ������� ���������
            pickingMode = PickingMode.Ignore; // ���� �������� ������
            style.position = Position.Absolute;

            // 2. ���������� �����
            style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.85f); // ����� �������������� ���
            style.borderTopLeftRadius = 4;
            style.borderTopRightRadius = 4;
            style.borderBottomLeftRadius = 4;
            style.borderBottomRightRadius = 4;
            style.paddingLeft = 6;
            style.paddingRight = 6;
            style.paddingTop = 3;
            style.paddingBottom = 3;

            // 3. �����
            _countLabel = new Label
            {
                style = {
                    color = Color.white, // ����� �������
                    fontSize = 12,
                    unityTextAlign = TextAnchor.MiddleCenter
                }
            };
            Add(_countLabel);

            // �������� �� ���������
            style.display = DisplayStyle.None;
        }

        /// <summary>
        /// ��������� �������, ������� � ��������� ������.
        /// </summary>
        /// <param name="nodesBounds">�������������, ������������ ���������� ���� (� ����������� �����).</param>
        /// <param name="graphScale">������� ������� ����� (Zoom).</param>
        /// <param name="count">���������� ���������� ���.</param>
        public void UpdateState(Rect nodesBounds, float graphScale, int count)
        {
            if (count == 0)
            {
                style.display = DisplayStyle.None;
                return;
            }

            style.display = DisplayStyle.Flex;
            _countLabel.text = $"nodes: {count}";

            // ����������������:
            // ��������� ������ ���� ���� ������� ����� ����� ���������� �������.
            // �������� -20px (� ����������� �����) �� �������� ����.
            float offsetY = -30f;
            style.left = nodesBounds.xMin;
            style.top = nodesBounds.yMin + offsetY;

            // �������� �������� (Critical Feature):
            // ��� ��� ������ ��������� � contentViewContainer, ��� �������������� ������ � ������.
            // ����� ����� ��������� �������� (������ ������� �� ������), �� ��������� �������� �������.
            // 1.0 / graphScale ������������ ���.
            if (graphScale > 0.0001f)
            {
                float inverseScale = 1.0f / graphScale;
                style.scale = new Scale(new Vector3(inverseScale, inverseScale, 1f));
            }
        }
    }
}
