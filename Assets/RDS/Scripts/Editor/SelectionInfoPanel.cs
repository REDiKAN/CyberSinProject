using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Плавающая панель, отображающая количество выделенных нод.
    /// Автоматически масштабируется, чтобы оставаться читаемым при любом зуме.
    /// </summary>
    public class SelectionInfoPanel : VisualElement
    {
        private Label _countLabel;

        public SelectionInfoPanel()
        {
            // 1. Базовая настройка
            pickingMode = PickingMode.Ignore; // Клик проходит сквозь
            style.position = Position.Absolute;

            // 2. Визуальный стиль
            style.backgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.85f); // Серый полупрозрачный фон
            style.borderTopLeftRadius = 4;
            style.borderTopRightRadius = 4;
            style.borderBottomLeftRadius = 4;
            style.borderBottomRightRadius = 4;
            style.paddingLeft = 6;
            style.paddingRight = 6;
            style.paddingTop = 3;
            style.paddingBottom = 3;

            // 3. Текст
            _countLabel = new Label
            {
                style = {
                    color = Color.white, // Белая надпись
                    fontSize = 12,
                    unityTextAlign = TextAnchor.MiddleCenter
                }
            };
            Add(_countLabel);

            // Скрываем по умолчанию
            style.display = DisplayStyle.None;
        }

        /// <summary>
        /// Обновляет позицию, масштаб и видимость панели.
        /// </summary>
        /// <param name="nodesBounds">Прямоугольник, охватывающий выделенные ноды (в координатах графа).</param>
        /// <param name="graphScale">Текущий масштаб графа (Zoom).</param>
        /// <param name="count">Количество выделенных нод.</param>
        public void UpdateState(Rect nodesBounds, float graphScale, int count)
        {
            if (count == 0)
            {
                style.display = DisplayStyle.None;
                return;
            }

            style.display = DisplayStyle.Flex;
            _countLabel.text = $"nodes: {count}";

            // Позиционирование:
            // Размещаем панель чуть выше верхней левой точки выделенной области.
            // Смещение -20px (в координатах графа) от верхнего края.
            float offsetY = -30f;
            style.left = nodesBounds.xMin;
            style.top = nodesBounds.yMin + offsetY;

            // Инверсия масштаба (Critical Feature):
            // Так как панель находится в contentViewContainer, она масштабируется вместе с графом.
            // Чтобы текст оставался читаемым (одного размера на экране), мы применяем обратный масштаб.
            // 1.0 / graphScale компенсирует зум.
            if (graphScale > 0.0001f)
            {
                float inverseScale = 1.0f / graphScale;
                // Используем transform для лучшей производительности при рендеринге
                transform.scale = Vector3.one * inverseScale;
            }
        }
    }
}