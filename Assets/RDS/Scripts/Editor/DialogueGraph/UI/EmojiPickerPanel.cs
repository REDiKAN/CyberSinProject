using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor.UI
{
    /// <summary>
    /// UIElements-компонент панели выбора эмодзи.
    /// Реализует: поиск, фильтрацию по категориям, сетку и hover-эффекты.
    /// </summary>
    public class EmojiPickerPanel : VisualElement
    {
        public event Action<string> OnEmojiSelected;

        // FIX: Удален readonly для полей, инициализируемых во вспомогательных методах (исправление CS0191)
        private readonly IReadOnlyList<EmojiData> _allEmojis;
        private VisualElement _categoryBar;
        private VisualElement _emojiGrid;
        private TextField _searchField;
        private ScrollView _scrollView;
        private EmojiCategory _currentCategory = EmojiCategory.Smileys;

        private const float BTN_SIZE = 32f;
        private const float GRID_MARGIN = 2f;

        public EmojiPickerPanel()
        {
            _allEmojis = EmojiDatabase.AllEmojis;

            // Стили контейнера
            style.width = 280;
            style.height = 350;
            style.backgroundColor = new StyleColor(new Color(0.15f, 0.15f, 0.15f, 0.98f));
            style.borderTopLeftRadius = 6;
            style.borderTopRightRadius = 6;
            style.paddingTop = 8;
            style.paddingBottom = 8;
            style.paddingLeft = 8;
            style.paddingRight = 8;

            _searchField = new TextField { value = "" };
            _searchField.style.marginBottom = 8;
            _searchField.RegisterValueChangedCallback(evt => FilterEmojis(evt.newValue));
            Add(_searchField);

            CreateCategoryBar();

            // Скролл и сетка
            _scrollView = new ScrollView { style = { flexGrow = 1 } };
            _emojiGrid = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap }
            };
            _scrollView.Add(_emojiGrid);
            Add(_scrollView);

            DisplayCategory(_currentCategory);
        }

        private void CreateCategoryBar()
        {
            _categoryBar = new VisualElement
            {
                style = {
                    flexDirection = FlexDirection.Row,
                    marginBottom = 8,
                    justifyContent = Justify.SpaceBetween
                }
            };

            foreach (EmojiCategory category in Enum.GetValues(typeof(EmojiCategory)))
            {
                // Используем slice [0..3] (C# 8+), поддерживается в Unity 2020+
                var btn = new Button(() => SetCategory(category)) { text = category.ToString()[0..3] };
                btn.tooltip = category.ToString();
                btn.style.flexGrow = 1;
                btn.style.height = 22;
                btn.style.fontSize = 10;
                btn.style.backgroundColor = _currentCategory == category ? new Color(0.3f, 0.3f, 0.3f) : Color.clear;
                _categoryBar.Add(btn);
            }
            Add(_categoryBar);
        }

        private void SetCategory(EmojiCategory category)
        {
            _currentCategory = category;
            FilterEmojis(_searchField.value);
            UpdateCategoryBarVisuals();
        }

        private void UpdateCategoryBarVisuals()
        {
            foreach (var btn in _categoryBar.Children().OfType<Button>())
            {
                var cat = Enum.Parse<EmojiCategory>(btn.tooltip);
                btn.style.backgroundColor = cat == _currentCategory ? new Color(0.3f, 0.3f, 0.3f) : Color.clear;
            }
        }

        private void FilterEmojis(string searchTerm)
        {
            _emojiGrid.Clear();
            var term = searchTerm?.ToLowerInvariant() ?? string.Empty;

            // Линейный поиск, оптимизированный для небольших наборов (< 1000 элементов)
            var filtered = string.IsNullOrEmpty(term)
                ? _allEmojis.Where(e => e.Category == _currentCategory)
                : _allEmojis.Where(e =>
                    e.Category == _currentCategory && (
                        e.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        e.Keywords.Any(k => k.Contains(term, StringComparison.OrdinalIgnoreCase))
                    ));

            foreach (var emoji in filtered)
            {
                CreateEmojiButton(emoji);
            }
        }

        private void CreateEmojiButton(EmojiData data)
        {
            var btn = new Button(() => OnEmojiSelected?.Invoke(data.Symbol))
            {
                text = data.Symbol,
                tooltip = data.Name,
                style = {
                    width = BTN_SIZE,
                    height = BTN_SIZE,
                    fontSize = 18,
                    marginLeft = GRID_MARGIN,
                    marginRight = GRID_MARGIN,
                    marginTop = GRID_MARGIN,
                    marginBottom = GRID_MARGIN,
                    backgroundColor = Color.clear,
                    unityTextAlign = TextAnchor.MiddleCenter
                }
            };

            // Hover-эффекты без создания новых объектов
            btn.RegisterCallback<MouseEnterEvent>(_ => btn.style.backgroundColor = new Color(0.25f, 0.25f, 0.25f, 0.8f));
            btn.RegisterCallback<MouseLeaveEvent>(_ => btn.style.backgroundColor = Color.clear);

            _emojiGrid.Add(btn);
        }

        private void DisplayCategory(EmojiCategory category) => FilterEmojis(string.Empty);
    }
}