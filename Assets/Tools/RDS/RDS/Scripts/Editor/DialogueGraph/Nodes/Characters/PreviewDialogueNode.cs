#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
namespace DialogueSystem.Editor
{
    public class PreviewDialogueNode : BaseNode
    {
        private VisualElement _previewArea;
        private VisualElement _bgLayer;
        private VisualElement _charLayer;
        private VisualElement _statusBar;
        private Label _bgStatusLabel;
        private Label _charStatusLabel;
        private Button _refreshButton;
        private ResizeHandle _resizeHandle;
        private Texture2D _cachedBgTexture;
        private Sprite _tempCorrectedSprite;
        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Preview Dialogue";
            capabilities = Capabilities.Selectable | Capabilities.Collapsible | Capabilities.Movable | Capabilities.Deletable;
            // === 1. Настройка входных портов ===
            var bgPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            bgPort.portName = "Background";
            inputContainer.Add(bgPort);
            var spritePort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            spritePort.portName = "Sprite";
            inputContainer.Add(spritePort);
            // === 2. Базовая настройка контейнера ===
            mainContainer.style.flexDirection = FlexDirection.Column;
            mainContainer.style.paddingTop = 4f;
            mainContainer.style.paddingBottom = 6f;
            mainContainer.style.flexGrow = 1;
            // === 3. Область предпросмотра ===
            _previewArea = new VisualElement
            {
                style = 
                {
                    flexGrow = 1,
                    minHeight = 200f,
                    marginTop = 22f,
                    position = Position.Relative,
                    borderTopLeftRadius = 6f, borderTopRightRadius = 6f,
                    borderBottomLeftRadius = 6f, borderBottomRightRadius = 6f,
                    overflow = Overflow.Hidden,
                    backgroundColor = new StyleColor(new Color(0.08f, 0.08f, 0.08f, 1f)),
                    borderTopWidth = 1f, borderTopColor = new StyleColor(new Color(0.25f, 0.25f, 0.25f, 1f))
                }
            };
            _bgLayer = CreateLayer(ScaleMode.ScaleAndCrop);
            _charLayer = CreateLayer(ScaleMode.ScaleToFit);
            _charLayer.style.alignSelf = Align.Center;
            _previewArea.Add(_bgLayer);
            _previewArea.Add(_charLayer);
            mainContainer.Add(_previewArea);
            // === 4. Статус-бар ===
            _statusBar = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, marginTop = 6f, marginBottom = 4f,
justifyContent = Justify.SpaceBetween, paddingLeft = 8f, paddingRight = 8f }
            };
            _bgStatusLabel = CreateStatusLabel("BG: Отключён");
            _charStatusLabel = CreateStatusLabel("Sprite: Отключён");
            _statusBar.Add(_bgStatusLabel);
            _statusBar.Add(_charStatusLabel);
            mainContainer.Add(_statusBar);
            // === 5. Кнопка обновления ===
            _refreshButton = new Button(OnUpdatePreview)
            {
                text = "⟳ Refresh",
                tooltip = "Обновить превью",
                style = { width = 90f, height = 22f, fontSize = 10f, alignSelf = Align.Center, marginBottom = 4f }
            };
            mainContainer.Add(_refreshButton);
            // === 6. ResizeHandle ===
            _resizeHandle = new ResizeHandle(this);
            this.Add(_resizeHandle);
            // === 7. Инициализация ===
            SetPosition(new Rect(position, new Vector2(420f, 480f)));
            RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
            RefreshExpandedState();
            RefreshPorts();
        }
        private VisualElement CreateLayer(ScaleMode mode)
        {
            BackgroundSizeType sizeType = (mode == ScaleMode.ScaleAndCrop)
            ? BackgroundSizeType.Cover
            : BackgroundSizeType.Contain;
            var layer = new VisualElement
            {
                style = {
position = Position.Absolute, left = 0, right = 0, top = 0, bottom = 0,
backgroundSize = new BackgroundSize(sizeType),
backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center),
// === ИСПРАВЛЕНО: Используем StyleKeyword.Null, чтобы избежать ошибок конвертации в разных версиях UI Toolkit ===
backgroundRepeat = StyleKeyword.Null
}
            };
            layer.pickingMode = PickingMode.Ignore;
            layer.style.backgroundImage = StyleKeyword.Null;
            return layer;
        }
        private Label CreateStatusLabel(string text) => new Label(text) { style = { fontSize = 9f, color = Color.gray } };
        private void OnUpdatePreview()
        {
            CleanupTempAssets();
            var bgPort = inputContainer.Children().OfType<Port>().FirstOrDefault(p => p.portName == "Background");
            var spritePort = inputContainer.Children().OfType<Port>().FirstOrDefault(p => p.portName == "Sprite");
            UpdateBackgroundLayer(bgPort);
            UpdateSpriteLayer(spritePort);
        }
        private void UpdateBackgroundLayer(Port port)
        {
            var bgNode = port?.connections.FirstOrDefault()?.output?.node as SetBackgroundNode;
            if (bgNode?.BackgroundSprite != null)
            {
                _cachedBgTexture = bgNode.BackgroundSprite.texture;
                if (_cachedBgTexture != null)
                {
                    _bgLayer.style.backgroundImage = new StyleBackground(new Background(_cachedBgTexture));
                    _bgStatusLabel.text = $"BG: {bgNode.BackgroundSprite.name}";
                    _bgStatusLabel.style.color = new Color(0.45f, 0.85f, 0.45f);
                    return;
                }
            }
            _bgLayer.style.backgroundImage = StyleKeyword.Null;
            _bgStatusLabel.text = "BG: Отключён";
            _bgStatusLabel.style.color = Color.gray;
        }
        // === ИСПРАВЛЕННЫЙ МЕТОД ===
        [System.Obsolete]
        private void UpdateSpriteLayer(Port port)
        {
            var spriteNode = port?.connections.FirstOrDefault()?.output?.node as ShowSpriteInSlot;
            if (spriteNode == null)
            {
                _charLayer.style.backgroundImage = StyleKeyword.Null;
                _charStatusLabel.text = "Sprite: Отключён";
                _charStatusLabel.style.color = Color.gray;
                return;
            }
            Sprite previewSprite = null;
            // Загружаем спрайт для превью через систему Addressables/Legacy (работает синхронно в Editor)
            if (!string.IsNullOrEmpty(spriteNode.SpriteAddress))
            {
                previewSprite = RdsEditorAssetLoader.LoadSprite(spriteNode.SpriteAddress);
            }
            if (previewSprite != null && previewSprite.texture != null)
            {
                Texture tex = previewSprite.texture;
                if (DialogueSystem.SpriteColorCorrection.NeedsColorCorrection(spriteNode.Hue, spriteNode.Saturation, spriteNode.Brightness))
                {
                    CleanupTempAssets();
                    _tempCorrectedSprite = DialogueSystem.SpriteColorCorrection.ApplyColorCorrection(
                    previewSprite, spriteNode.Hue, spriteNode.Saturation, spriteNode.Brightness);
                    if (_tempCorrectedSprite != null) tex = _tempCorrectedSprite.texture;
                }
                _charLayer.style.backgroundImage = new StyleBackground(new Background(tex as Texture2D));
                _charStatusLabel.text = $"Sprite: {previewSprite.name}";
                _charStatusLabel.style.color = new Color(0.45f, 0.85f, 0.45f);
            }
            else
            {
                _charLayer.style.backgroundImage = StyleKeyword.Null;
                _charStatusLabel.text = "Sprite: Отключён";
                _charStatusLabel.style.color = Color.gray;
            }
        }
        private void CleanupTempAssets()
        {
            _cachedBgTexture = null;
            if (_tempCorrectedSprite != null)
            {
                if (_tempCorrectedSprite.texture != null) Object.DestroyImmediate(_tempCorrectedSprite.texture);
                Object.DestroyImmediate(_tempCorrectedSprite);
                _tempCorrectedSprite = null;
            }
        }
        private void OnDetachFromPanel(DetachFromPanelEvent evt)
        {
            if (_resizeHandle != null) { _resizeHandle.Cleanup(); _resizeHandle = null; }
            CleanupTempAssets();
            UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
        }
        public override string SerializeNodeData() => "{}";
        public override void DeserializeNodeData(string jsonData) { }
    }
}
#endif