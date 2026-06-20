using UnityEditor;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.UIElements;

public class OptionNodeImage : OptionNode
{
    public Sprite ImageSprite { get; set; }
    public ObjectField imageField;

    public void SyncFromUI() => ImageSprite = imageField?.value as Sprite ?? ImageSprite;

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Option (Image)";

        // ������� ��������� � ����� ����
        if (responseTextField != null)
        {
            mainContainer.Remove(responseTextField);
            responseTextField = null;
            ResponseText = string.Empty;
        }
        if (audioField != null)
        {
            mainContainer.Remove(audioField);
            audioField = null;
            AudioClip = null;
        }

        // ���� ��� �������
        imageField = new ObjectField("Image Sprite");
        imageField.objectType = typeof(Sprite);
        imageField.RegisterValueChangedCallback(evt =>
        {
            ImageSprite = evt.newValue as Sprite;
        });
        mainContainer.Add(imageField);

        styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("OptionNodeImage"));
    }

    // === ���������: ������������ ������ ���� ===
    [System.Serializable]
    private class OptionNodeImageSerializedData
    {
        public string ImageSpriteGuid;
    }

    public override string SerializeNodeData()
    {
        string spriteGuid = string.Empty;
        if (ImageSprite != null)
        {
            string path = AssetDatabase.GetAssetPath(ImageSprite);
            if (!string.IsNullOrEmpty(path))
            {
                spriteGuid = AssetDatabase.AssetPathToGUID(path);
            }
        }

        var data = new OptionNodeImageSerializedData
        {
            ImageSpriteGuid = spriteGuid
        };

        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        if (string.IsNullOrEmpty(jsonData)) return;

        var data = JsonUtility.FromJson<OptionNodeImageSerializedData>(jsonData);

        // �������� ������� �� GUID
        ImageSprite = null;
        if (!string.IsNullOrEmpty(data.ImageSpriteGuid))
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(data.ImageSpriteGuid);
            if (!string.IsNullOrEmpty(assetPath))
            {
                ImageSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            }
        }

        // ���������� UI ����
        if (imageField != null)
        {
            imageField.SetValueWithoutNotify(ImageSprite);
        }
    }
}