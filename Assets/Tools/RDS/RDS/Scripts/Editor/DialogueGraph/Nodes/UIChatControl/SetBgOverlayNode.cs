#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using CustomLogger;
using DialogueSystem;
using UnityEditor.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Узел для установки оверлея фона (BG Overlay).
    /// Поддерживает Drag & Drop, резолвинг адресов и визуальное превью картинки.
    /// Архитектура UI унифицирована с узлом ShowSpriteInSlot.
    /// </summary>
    public class SetBgOverlayNode : BaseNode
    {
        /// <summary>
        /// Разрешённый Addressables/Legacy адрес.
        /// </summary>
        public string SpriteAddress { get; set; }

        private ObjectField _spriteField;
        private Label _addressLabel;
        private VisualElement _previewContainer;
        private Sprite _previewSprite;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Set BG Overlay";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            _spriteField = new ObjectField("Overlay Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false,
                tooltip = "Перетащите спрайт из Project Window. Адрес будет вычислен автоматически."
            };
            _spriteField.RegisterValueChangedCallback(evt => OnSpriteDropped(evt.newValue as Sprite));
            mainContainer.Add(_spriteField);

            _addressLabel = new Label("Address: -")
            { style = { fontSize = 9, color = Color.gray, marginTop = 2, marginBottom = 8, whiteSpace = WhiteSpace.Normal } };

            mainContainer.Add(_addressLabel);

            _previewContainer = new VisualElement
            {
                style = {
                    height = 120,
                    marginTop = 4,
                    marginBottom = 8,
                    justifyContent = Justify.Center,
                    alignItems = Align.Center,
                    backgroundColor = new Color(0.12f, 0.12f, 0.12f, 0.6f),
                    backgroundSize = new BackgroundSize(BackgroundSizeType.Contain),
                    backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center),
                    backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center),
                    borderTopLeftRadius = 4, borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4, borderBottomRightRadius = 4
                }
            };
            mainContainer.Add(_previewContainer);

            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
            SetPosition(new Rect(position, new Vector2(280f, 350f)));

            UpdateSpriteFieldFromAddress();
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        /// <summary>
        /// Обработчик выбора спрайта через ObjectField.
        /// </summary>
        private void OnSpriteDropped(Sprite sprite)
        {
            if (sprite == null)
            {
                SpriteAddress = string.Empty;
                UpdateAddressLabel();
                UpdatePreview();
                MarkGraphDirty();
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(sprite);
            string resolvedAddress = ProjectAddressablesSetup.GetLegacyAddress(assetPath);

            if (string.IsNullOrEmpty(resolvedAddress))
            {
                if (assetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    SpriteAddress = assetPath.Substring(7);
                    CUL.LogWarning($"[SetBgOverlayNode] Ассет вне LegacyRoots. Используется fallback-путь: {SpriteAddress}");
                }
                else
                {
                    SpriteAddress = string.Empty;
                    CUL.LogError("[SetBgOverlayNode] Ассет находится вне папки Assets. Загрузка невозможна.");
                    _spriteField.SetValueWithoutNotify(null);
                    return;
                }
            }
            else
            {
                SpriteAddress = resolvedAddress;
                CUL.SLog($"[SetBgOverlayNode] Legacy Address resolved: {SpriteAddress}");
            }

            UpdateAddressLabel();
            UpdatePreview();
            MarkGraphDirty();
        }

        /// <summary>
        /// Обновляет текстовую метку адреса.
        /// </summary>
        private void UpdateAddressLabel()
        {
            if (_addressLabel == null) return;

            bool isValid = !string.IsNullOrEmpty(SpriteAddress);

            _addressLabel.text = isValid ? $"Address: {SpriteAddress}" : "Address: Not set";
            _addressLabel.style.color = isValid ? new Color(0.3f, 0.8f, 0.3f) : Color.gray;
        }

        /// <summary>
        /// Обновляет поле ввода и превью на основе сохранённого адреса.
        /// </summary>
        private void UpdateSpriteFieldFromAddress()
        {
            if (_spriteField == null) return;

            UpdatePreview();

            if (string.IsNullOrEmpty(SpriteAddress))
            {
                _spriteField.SetValueWithoutNotify(null);
                UpdateAddressLabel();
                return;
            }

            Sprite loadedSprite = RdsEditorAssetLoader.LoadSprite(SpriteAddress);
            _spriteField.SetValueWithoutNotify(loadedSprite);
            UpdateAddressLabel();
        }

        /// <summary>
        /// Логика обновления окна превью.
        /// Синхронизировано с ShowSpriteInSlot.
        /// </summary>
        private void UpdatePreview()
        {
            if (_previewContainer == null) return;

            if (_previewSprite != null)
                _previewSprite = null;

            if (string.IsNullOrEmpty(SpriteAddress))
            {
                _previewContainer.style.backgroundImage = StyleKeyword.Null;
                return;
            }

            _previewSprite = RdsEditorAssetLoader.LoadSprite(SpriteAddress);

            if (_previewSprite != null && _previewSprite.texture != null)
                _previewContainer.style.backgroundImage = new StyleBackground(_previewSprite);
            else
                _previewContainer.style.backgroundImage = StyleKeyword.Null;
        }

        #region Serialization

        [Serializable]
        private class SerializedData
        { public string SpriteAddress; }

        public override string SerializeNodeData()
        { return JsonUtility.ToJson(new SerializedData { SpriteAddress = SpriteAddress ?? string.Empty }); }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;

            var data = JsonUtility.FromJson<SerializedData>(jsonData);
            SpriteAddress = data.SpriteAddress;
            UpdateSpriteFieldFromAddress();
        }

        public void UpdateUIFromData() => UpdateSpriteFieldFromAddress();

        #endregion

        private void MarkGraphDirty() => GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();

        private void OnDetach(DetachFromPanelEvent evt) => UnregisterCallback<DetachFromPanelEvent>(OnDetach);
    }
}
#endif