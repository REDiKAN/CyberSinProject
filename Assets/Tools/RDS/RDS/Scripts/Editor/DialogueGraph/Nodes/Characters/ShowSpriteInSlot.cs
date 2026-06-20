namespace DialogueSystem.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.Experimental.GraphView;
    using UnityEditor.UIElements;
    using UnityEngine;
    using UnityEngine.UIElements;
    using CustomLogger;

    /// <summary>
    /// Узел графа для отображения спрайта в слоте с поддержкой Addressables Drag & Drop
    /// и валидацией принадлежности спрайта выбранному персонажу.
    /// </summary>
    public class ShowSpriteInSlot : BaseNode
    {
        public SpriteDisplayMode DisplayMode = SpriteDisplayMode.Standard;
        public string CharacterGuid = string.Empty;
        public string SpriteAddress = string.Empty;
        public int SlotIndex = 0;
        public bool Flipped = false;
        public float Hue = 0f, Saturation = 0f, Brightness = 0f;

        private EnumField _modeDropdown;
        private DropdownField _characterDropdown;
        private DropdownField _slotDropdown;

        private ObjectField _spriteField;
        private Label _addressLabel;
        private Label _characterValidationLabel;

        private Toggle _flippedToggle;
        private VisualElement _previewContainer;
        private Slider _hueSlider, _satSlider, _brightSlider;
        private FloatField _hueField, _satField, _brightField;
        private Sprite _previewSprite;
        private Sprite _tempCorrectedSprite;

        private Slider _heightSlider;
        private FloatField _heightField;
        public float _heightScale = 1f;

        private static readonly string[] SlotDisplayNames = { "[0] SlotLeftFar", "[1] SlotLeftNear", "[2] SlotRightNear", "[3] SlotRightFar" };

        [Serializable]
        private class ColorCorrectionClipboardDto
        {
            public float H;
            public float S;
            public float B;
        }

        public void SyncFromUI() { if (_spriteField != null && _spriteField.value is Sprite sprite) OnSpriteDropped(sprite); }

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Show Sprite In Slot";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input"; inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next"; outputContainer.Add(outputPort);

            BuildUI();
            SetPosition(new Rect(position, new Vector2(320, 520)));

            RefreshExpandedState();
            RefreshPorts();
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        private void AddHeightScaleUI()
        {
            var header = new Label("Height Scale") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8, marginBottom = 4 } };
            mainContainer.Add(header);
            _heightSlider = new Slider(0f, 1f) { value = _heightScale, style = { flexGrow = 1, marginRight = 4 } };
            _heightField = new FloatField { value = _heightScale, style = { width = 45 }, formatString = "F2" };
            _heightSlider.RegisterValueChangedCallback(e => { _heightField.SetValueWithoutNotify(Mathf.Clamp(e.newValue, 0f, 1f)); OnHeightScaleChanged(Mathf.Clamp(e.newValue, 0f, 1f)); });
            _heightField.RegisterValueChangedCallback(e => { _heightSlider.SetValueWithoutNotify(Mathf.Clamp(e.newValue, 0f, 1f)); OnHeightScaleChanged(Mathf.Clamp(e.newValue, 0f, 1f)); });
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 3 } };
            row.Add(new Label("Height") { style = { width = 75 } }); row.Add(_heightSlider); row.Add(_heightField);
            mainContainer.Add(row);
            var controlRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 4, width = Length.Percent(100) } };
            var copyBtn = new Button(OnCopyHeightScale) { text = "Copy", style = { flexGrow = 1, marginRight = 4 } };
            var pasteBtn = new Button(OnPasteHeightScale) { text = "Paste", style = { flexGrow = 1, marginRight = 4 } };
            var resetBtn = new Button(() => { _heightScale = 1f; UpdateHeightUI(); MarkGraphDirty(); }) { text = "Reset", style = { flexGrow = 1 } };
            controlRow.Add(copyBtn); controlRow.Add(pasteBtn); controlRow.Add(resetBtn);
            mainContainer.Add(controlRow);
        }

        private void OnHeightScaleChanged(float value) { _heightScale = value; UpdatePreview(); MarkGraphDirty(); }
        private void OnCopyHeightScale() { var dto = new HeightScaleClipboardDto { Value = _heightScale }; GUIUtility.systemCopyBuffer = JsonUtility.ToJson(dto); }
        private void OnPasteHeightScale() { try { var dto = JsonUtility.FromJson<HeightScaleClipboardDto>(GUIUtility.systemCopyBuffer); _heightScale = Mathf.Clamp(dto.Value, 0f, 1f); UpdateHeightUI(); UpdatePreview(); MarkGraphDirty(); } catch { } }
        private void UpdateHeightUI() { if (_heightSlider != null) _heightSlider.SetValueWithoutNotify(_heightScale); if (_heightField != null) _heightField.SetValueWithoutNotify(_heightScale); }
        [Serializable]
        private class HeightScaleClipboardDto { public float Value; }


        private void BuildUI()
        {
            _modeDropdown = new EnumField("Display Mode", SpriteDisplayMode.Standard);
            _modeDropdown.RegisterValueChangedCallback(evt =>
            {
                DisplayMode = (SpriteDisplayMode)evt.newValue;
                UpdateSlotVisibility();
                MarkGraphDirty();
            });
            mainContainer.Add(_modeDropdown);

            _characterDropdown = new DropdownField("Character");
            RefreshCharacterDropdown();
            _characterDropdown.RegisterValueChangedCallback(evt =>
            {
                CharacterGuid = evt.newValue == "-- None --" ? string.Empty : GetGuidByName(evt.newValue);
                MarkGraphDirty();
                UpdateCharacterValidation();
            });
            mainContainer.Add(_characterDropdown);

            _slotDropdown = new DropdownField("Slot", SlotDisplayNames.ToList(), SlotDisplayNames[0]);
            _slotDropdown.RegisterValueChangedCallback(evt => { SlotIndex = Array.IndexOf(SlotDisplayNames, evt.newValue); MarkGraphDirty(); });
            mainContainer.Add(_slotDropdown);

            _spriteField = new ObjectField("Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false,
                tooltip = "Перетащите спрайт из Project Window. Путь автоматически конвертируется в Addressable."
            };
            _spriteField.RegisterValueChangedCallback(evt => OnSpriteDropped(evt.newValue as Sprite));
            mainContainer.Add(_spriteField);


            _addressLabel = new Label("Address: -")
            { style = { fontSize = 9, color = Color.gray, marginTop = 2, marginBottom = 2 } };
            mainContainer.Add(_addressLabel);

            _characterValidationLabel = new Label()
            { style = { fontSize = 9, color = Color.white, marginTop = 2, marginBottom = 8, whiteSpace = WhiteSpace.Normal } };
            mainContainer.Add(_characterValidationLabel);

            _flippedToggle = new Toggle("Flipped (Horizontal)");
            _flippedToggle.value = Flipped;
            _flippedToggle.RegisterValueChangedCallback(evt => { Flipped = evt.newValue; UpdatePreview(); MarkGraphDirty(); });
            mainContainer.Add(_flippedToggle);

            _previewContainer = new VisualElement
            {
                style = {
                    height = 120, marginTop = 8, marginBottom = 8,
                    justifyContent = Justify.Center, alignItems = Align.Center,
                    backgroundColor = new Color(0.12f, 0.12f, 0.12f, 0.6f),
                    backgroundSize = new BackgroundSize(BackgroundSizeType.Contain),
                    backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center),
                    backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center)
                }
            };
            mainContainer.Add(_previewContainer);

            AddColorCorrectionUI();
            AddHeightScaleUI();
            UpdateSlotVisibility();
            UpdatePreview();
        }

        /// <summary>
        /// Обрабатывает событие Drag & Drop. Конвертирует путь ассета в Addressables Address.
        /// </summary>
        private void OnSpriteDropped(Sprite sprite)
        {
            if (sprite == null)
            {
                SpriteAddress = string.Empty;
                UpdateAddressLabel();
                UpdateCharacterValidation();
                UpdatePreview();
                MarkGraphDirty();
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(sprite);
            string resolvedAddress = ProjectAddressablesSetup.GetLegacyAddress(assetPath);

            if (string.IsNullOrEmpty(resolvedAddress))
            {
                CUL.LogWarning($"[ShowSpriteInSlot] Спрайт '{sprite.name}' не добавлен в Addressables или находится вне LegacyRoots. Drag & Drop проигнорирован.");
                SpriteAddress = string.Empty;
                _spriteField.SetValueWithoutNotify(null);
            }
            else
            {
                SpriteAddress = resolvedAddress;
                CUL.SLog($"[ShowSpriteInSlot] Address resolved: {resolvedAddress}");
            }

            UpdateAddressLabel();
            UpdateCharacterValidation();
            UpdatePreview();
            MarkGraphDirty();
        }

        /// <summary>
        /// Обновляет статус Addressables (зеленый/серый).
        /// </summary>
        private void UpdateAddressLabel()
        {
            if (_addressLabel == null) return;
            bool isValid = !string.IsNullOrEmpty(SpriteAddress);
            _addressLabel.text = isValid ? $"Address: {SpriteAddress}" : "Address: Not set";
            _addressLabel.style.color = isValid ? new Color(0.3f, 0.8f, 0.3f) : Color.gray;
        }

        /// <summary>
        /// Валидирует принадлежность спрайта пути персонажа (SpritesAddressPath).
        /// </summary>
        private void UpdateCharacterValidation()
        {
            if (_characterValidationLabel == null) return;

            CharacterData selectedChar = string.IsNullOrEmpty(CharacterGuid)
                ? null
                : AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(CharacterGuid);

            if (selectedChar == null)
            {
                _characterValidationLabel.text = "No character selected";
                _characterValidationLabel.style.color = Color.gray;
                return;
            }

            string charPath = selectedChar.SpritesAddressPath?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(charPath))
            {
                _characterValidationLabel.text = "Selected character has no file path specified (the Sprites Address Path variable is empty)";
                _characterValidationLabel.style.color = Color.white;
                return;
            }

            if (string.IsNullOrEmpty(SpriteAddress))
            {
                _characterValidationLabel.text = string.Empty;
                return;
            }

            string cleanCharPath = charPath.TrimEnd('/');
            if (SpriteAddress.StartsWith(cleanCharPath, StringComparison.OrdinalIgnoreCase))
            {
                _characterValidationLabel.text = "Sprite is specified correctly, it belongs to the selected character";
                _characterValidationLabel.style.color = new Color(0.3f, 0.8f, 0.3f);
            }
            else
            {
                _characterValidationLabel.text = "Picture is not a sprite of the selected character";
                _characterValidationLabel.style.color = new Color(0.8f, 0.3f, 0.3f);
            }
        }

        /// <summary>
        /// Синхронизирует ObjectField с сохраненным SpriteAddress для Editor Preview.
        /// </summary>
        private void UpdateSpriteFieldFromAddress()
        {
            if (_spriteField == null) return;

            if (string.IsNullOrEmpty(SpriteAddress))
            {
                _spriteField.SetValueWithoutNotify(null);
                UpdateAddressLabel();
                UpdateCharacterValidation();
                return;
            }

            Sprite loadedSprite = RdsEditorAssetLoader.LoadSprite(SpriteAddress);
            _spriteField.SetValueWithoutNotify(loadedSprite);
            UpdateAddressLabel();
            UpdateCharacterValidation();
        }

        private void UpdateSlotVisibility()
        {
            if (_slotDropdown != null)
                _slotDropdown.style.display = DisplayMode == SpriteDisplayMode.Solo ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void AddColorCorrectionUI()
        {
            var header = new Label("Color Correction") { style = { unityFontStyleAndWeight = FontStyle.Bold, marginTop = 8, marginBottom = 4 } };
            mainContainer.Add(header);

            (_hueSlider, _hueField) = CreateSlider("Hue", -180f, 180f, Hue, 1, v => { Hue = v; UpdatePreview(); MarkGraphDirty(); });
            (_satSlider, _satField) = CreateSlider("Saturation", -1f, 1f, Saturation, 2, v => { Saturation = v; UpdatePreview(); MarkGraphDirty(); });
            (_brightSlider, _brightField) = CreateSlider("Brightness", -1f, 1f, Brightness, 2, v => { Brightness = v; UpdatePreview(); MarkGraphDirty(); });

            var controlRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 4, width = Length.Percent(100) } };
            var copyBtn = new Button(OnCopyColorCorrection) { text = "Copy", style = { flexGrow = 1, marginRight = 4 } };
            var pasteBtn = new Button(OnPasteColorCorrection) { text = "Paste", style = { flexGrow = 1, marginRight = 4 } };
            var resetBtn = new Button(() => {
                Hue = 0f; Saturation = 0f; Brightness = 0f;
                _hueSlider.SetValueWithoutNotify(0f); _satSlider.SetValueWithoutNotify(0f); _brightSlider.SetValueWithoutNotify(0f);
                _hueField.SetValueWithoutNotify(0f); _satField.SetValueWithoutNotify(0f); _brightField.SetValueWithoutNotify(0f);
                UpdatePreview(); MarkGraphDirty();
            })
            { text = "Reset", style = { flexGrow = 1 } };

            controlRow.Add(copyBtn); controlRow.Add(pasteBtn); controlRow.Add(resetBtn);
            mainContainer.Add(controlRow);
        }

        private (Slider slider, FloatField field) CreateSlider(string label, float min, float max, float start, int decimals, Action<float> onChg)
        {
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 3 } };
            var slider = new Slider(min, max) { value = start, style = { flexGrow = 1, marginRight = 4 } };
            var field = new FloatField { value = start, style = { width = 45 }, formatString = $"F{decimals}" };
            slider.RegisterValueChangedCallback(e => { field.SetValueWithoutNotify(e.newValue); onChg(e.newValue); });
            field.RegisterValueChangedCallback(e => { slider.SetValueWithoutNotify(Mathf.Clamp(e.newValue, min, max)); onChg(e.newValue); });
            row.Add(new Label(label) { style = { width = 75 } }); row.Add(slider); row.Add(field);
            mainContainer.Add(row); return (slider, field);
        }

        private void OnCopyColorCorrection()
        {
            var dto = new ColorCorrectionClipboardDto { H = Hue, S = Saturation, B = Brightness };
            GUIUtility.systemCopyBuffer = JsonUtility.ToJson(dto);
        }

        private void OnPasteColorCorrection()
        {
            string json = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var dto = JsonUtility.FromJson<ColorCorrectionClipboardDto>(json);
                Hue = dto.H; Saturation = dto.S; Brightness = dto.B;
                _hueSlider.SetValueWithoutNotify(Hue); _satSlider.SetValueWithoutNotify(Saturation); _brightSlider.SetValueWithoutNotify(Brightness);
                _hueField.SetValueWithoutNotify(Hue); _satField.SetValueWithoutNotify(Saturation); _brightField.SetValueWithoutNotify(Brightness);
                UpdatePreview(); MarkGraphDirty();
            }
            catch { /* Silent fail */ }
        }

        private void UpdatePreview()
        {
            if (_previewContainer == null) return;
            CleanupTempSprites();

            if (string.IsNullOrEmpty(SpriteAddress))
            {
                _previewContainer.style.backgroundImage = StyleKeyword.Null;
                _previewContainer.style.scale = new Scale(Vector3.one);
                return;
            }

            _previewSprite = RdsEditorAssetLoader.LoadSprite(SpriteAddress);
            if (_previewSprite == null || _previewSprite.texture == null)
            {
                _previewContainer.style.backgroundImage = StyleKeyword.Null;
                _previewContainer.style.scale = new Scale(Vector3.one);
                return;
            }

            Texture tex = _previewSprite.texture;
            if (HasColorCorrection())
            {
                _tempCorrectedSprite = DialogueSystem.SpriteColorCorrection.ApplyColorCorrection(_previewSprite, Hue, Saturation, Brightness);
                if (_tempCorrectedSprite != null && _tempCorrectedSprite.texture != null) tex = _tempCorrectedSprite.texture;
            }

            _previewContainer.style.backgroundImage = new StyleBackground(_previewSprite);
            _previewContainer.style.scale = new Scale(new Vector3(Flipped ? -1f : 1f, 1f, 1f));
        }

        private bool HasColorCorrection() => Mathf.Abs(Hue) > 0.01f || Mathf.Abs(Saturation) > 0.01f || Mathf.Abs(Brightness) > 0.01f;

        private void CleanupTempSprites()
        {
            if (_tempCorrectedSprite != null)
            {
                UnityEngine.Object.DestroyImmediate(_tempCorrectedSprite);
                _tempCorrectedSprite = null;
            }
        }

        private List<CharacterData> GetAllCharacters()
        {
            var guids = AssetDatabase.FindAssets("t:CharacterData");
            return guids.Select(g => AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(g))).Where(c => c != null).ToList();
        }

        private string GetGuidByName(string name)
        {
            var chars = GetAllCharacters();
            var match = chars.FirstOrDefault(c => c.name == name);
            return match != null ? AssetDatabaseHelper.GetAssetGuid(match) : string.Empty;
        }

        private void RefreshCharacterDropdown()
        {
            if (_characterDropdown == null) return;
            var chars = GetAllCharacters();
            var options = new List<string> { "-- None --" };
            options.AddRange(chars.Select(c => c.name));
            _characterDropdown.choices = options;
            if (!string.IsNullOrEmpty(CharacterGuid))
            {
                var match = chars.FirstOrDefault(c => AssetDatabaseHelper.GetAssetGuid(c) == CharacterGuid);
                _characterDropdown.value = match != null ? match.name : "-- None --";
            }
        }

        [Serializable]
        private class SerializedData
        {
            public SpriteDisplayMode DisplayMode;
            public string CharacterGuid;
            public string SpriteAddress;
            public int SlotIndex; public bool Flipped;
            public float Hue, Saturation, Brightness;
            public float HeightScale;
        }

        public override string SerializeNodeData() => JsonUtility.ToJson(new SerializedData
        {
            DisplayMode = DisplayMode,
            CharacterGuid = CharacterGuid,
            SpriteAddress = SpriteAddress,
            SlotIndex = SlotIndex,
            Flipped = Flipped,
            Hue = Hue,
            Saturation = Saturation,
            Brightness = Brightness,
            HeightScale = _heightScale
        });


        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;
            var d = JsonUtility.FromJson<SerializedData>(jsonData);
            DisplayMode = d.DisplayMode; CharacterGuid = d.CharacterGuid; SpriteAddress = d.SpriteAddress;
            SlotIndex = Mathf.Clamp(d.SlotIndex, 0, 3); Flipped = d.Flipped;
            Hue = d.Hue; Saturation = d.Saturation; Brightness = d.Brightness;
            _heightScale = Mathf.Clamp(d.HeightScale, 0f, 1f);

            RefreshCharacterDropdown();
            UpdateSpriteFieldFromAddress();

            if (_modeDropdown != null) _modeDropdown.SetValueWithoutNotify(DisplayMode);
            if (_slotDropdown != null) _slotDropdown.SetValueWithoutNotify(SlotDisplayNames[SlotIndex]);
            if (_flippedToggle != null) _flippedToggle.SetValueWithoutNotify(Flipped);

            UpdateSlotVisibility();
            UpdateHeightUI();
            UpdatePreview();
        }

        public void UpdateUIFromData()
        {
            RefreshCharacterDropdown();
            UpdateSpriteFieldFromAddress();

            if (_modeDropdown != null) _modeDropdown.SetValueWithoutNotify(DisplayMode);
            if (_slotDropdown != null) _slotDropdown.SetValueWithoutNotify(SlotDisplayNames[SlotIndex]);
            if (_flippedToggle != null) _flippedToggle.SetValueWithoutNotify(Flipped);

            UpdateSlotVisibility();
            UpdateHeightUI();
            UpdatePreview();
            MarkGraphDirty();
        }

        private void MarkGraphDirty() => GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
        private void OnDetach(DetachFromPanelEvent evt) { CleanupTempSprites(); UnregisterCallback<DetachFromPanelEvent>(OnDetach); }
    }
}