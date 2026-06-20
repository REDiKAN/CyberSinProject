#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using CustomLogger;
using DialogueSystem;

namespace DialogueSystem.Editor
{
    public class SetChatHeaderNode : BaseNode
    {
        public Sprite CurrentAvatarSprite => _spriteField?.value as Sprite;
        public string HeaderName { get; set; }
        public string AvatarSpriteAddress { get; set; }

        private TextField _nameField;
        private ObjectField _spriteField;
        private Label _addressLabel;

        public void SyncFromUI() { if (_spriteField != null && _spriteField.value is Sprite sprite) OnSpriteDropped(sprite); }


        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Set Chat Header";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            _nameField = new TextField("Header Name");
            _nameField.RegisterValueChangedCallback(evt =>
            {
                HeaderName = evt.newValue;
                MarkGraphDirty();
            });
            mainContainer.Add(_nameField);

            _spriteField = new ObjectField("Avatar Sprite")
            {
                objectType = typeof(Sprite),
                allowSceneObjects = false
            };
            _spriteField.RegisterValueChangedCallback(evt => OnSpriteDropped(evt.newValue as Sprite));
            mainContainer.Add(_spriteField);

            _addressLabel = new Label("Address: Not set")
            {
                style = { fontSize = 9, color = Color.gray, marginTop = 2, marginBottom = 8, whiteSpace = WhiteSpace.Normal }
            };
            mainContainer.Add(_addressLabel);

            var descContainer = new VisualElement
            {
                style = { marginTop = 8, marginBottom = 8, paddingLeft = 8, paddingRight = 8, unityTextAlign = TextAnchor.MiddleCenter }
            };

            var descLabel = new Label("Updates chat header name and avatar (Messenger mode)")
            {
                style = { color = new StyleColor(new Color(0.7f, 0.7f, 0.7f, 1f)), fontSize = 10, whiteSpace = WhiteSpace.Normal }
            };

            var apiLabel = new Label("API: ChatUIController.SetHeaderName() / SetHeaderIcon()")
            {
                style = { color = new StyleColor(new Color(0.5f, 0.7f, 0.9f, 1f)), fontSize = 9, unityFontStyleAndWeight = FontStyle.Italic, marginTop = 4, whiteSpace = WhiteSpace.Normal }
            };

            descContainer.Add(descLabel);
            descContainer.Add(apiLabel);
            mainContainer.Add(descContainer);

            SetPosition(new Rect(position, new Vector2(280, 200)));
            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
        }

        public void ApplyLoadedData(string headerName, string avatarAddress, Sprite loadedByGuidSprite)
        {
            HeaderName = headerName;
            AvatarSpriteAddress = avatarAddress;

            if (_nameField != null) _nameField.SetValueWithoutNotify(HeaderName);

            if (loadedByGuidSprite != null)
            {
                if (_spriteField != null) _spriteField.SetValueWithoutNotify(loadedByGuidSprite);
                UpdateAddressLabel();
            }
            else UpdateSpriteFieldFromAddress();
        }

        public void SetAvatarSpriteForEditor(Sprite sprite)
        {
            if (_spriteField != null)
            {
                _spriteField.SetValueWithoutNotify(sprite);
                UpdateAddressLabel();
            }
        }

        private void OnSpriteDropped(Sprite sprite)
        {
            if (sprite == null)
            {
                AvatarSpriteAddress = string.Empty;
                UpdateAddressLabel();
                MarkGraphDirty();
                return;
            }

            string assetPath = AssetDatabase.GetAssetPath(sprite);
            string resolvedAddress = ProjectAddressablesSetup.GetLegacyAddress(assetPath);
    
            bool isSubAsset = AssetDatabase.IsSubAsset(sprite);
            string subAssetSuffix = isSubAsset ? $"[{sprite.name}]" : string.Empty;

            if (string.IsNullOrEmpty(resolvedAddress))
            {
                if (assetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    AvatarSpriteAddress = $"{assetPath.Substring(7)}{subAssetSuffix}";
            
                    CUL.LogWarning($"[SetChatHeaderNode] Fallback address used: {AvatarSpriteAddress}");
                }
                else
                {
                    AvatarSpriteAddress = string.Empty;
                    CUL.LogError("[SetChatHeaderNode] Invalid asset path.");
                    _spriteField.SetValueWithoutNotify(null);
                    return;
                }
            }
            else
            {
                AvatarSpriteAddress = $"{resolvedAddress}{subAssetSuffix}";
            }

            UpdateAddressLabel();
            MarkGraphDirty();
        }

        private void UpdateAddressLabel()
        {
            if (_addressLabel == null) return;
            bool isValid = !string.IsNullOrEmpty(AvatarSpriteAddress);
            _addressLabel.text = isValid ? $"Address: {AvatarSpriteAddress}" : "Address: Not set";
            _addressLabel.style.color = isValid ? new Color(0.3f, 0.8f, 0.3f) : Color.gray;
        }

        private void UpdateSpriteFieldFromAddress()
        {
            if (_spriteField == null) return;
            if (string.IsNullOrEmpty(AvatarSpriteAddress))
            {
                _spriteField.SetValueWithoutNotify(null);
                UpdateAddressLabel();
                return;
            }
            Sprite loadedSprite = RdsEditorAssetLoader.LoadSprite(AvatarSpriteAddress);
            _spriteField.SetValueWithoutNotify(loadedSprite);
            UpdateAddressLabel();
        }

        public void UpdateUIFromData()
        {
            if (_nameField != null) _nameField.SetValueWithoutNotify(HeaderName);
            UpdateSpriteFieldFromAddress();
        }

        [Serializable]
        private class SerializedData
        {
            public string HeaderName;
            public string AvatarSpriteAddress;
        }

        public override string SerializeNodeData()
        {
            return JsonUtility.ToJson(new SerializedData
            {
                HeaderName = HeaderName ?? string.Empty,
                AvatarSpriteAddress = AvatarSpriteAddress ?? string.Empty
            });
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;
            var data = JsonUtility.FromJson<SerializedData>(jsonData);
            HeaderName = data.HeaderName;
            AvatarSpriteAddress = data.AvatarSpriteAddress;
            UpdateUIFromData();
        }

        private void MarkGraphDirty()
        {
            GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
        }
    }
}
#endif