using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// ��������������� ����� ��� ���������� �������������� � ��������.
    /// ���������� CPU-based ��������� �������� ��� ������������� � UI Toolkit.
    /// </summary>
    public static class SpriteColorCorrection
    {
        /// <summary>
        /// ��������� �������������� � ������� � ���������� ����� ������.
        /// </summary>
        public static Sprite ApplyColorCorrection(Sprite originalSprite, float hue, float saturation, float brightness)
        {
            if (!NeedsColorCorrection(hue, saturation, brightness) || originalSprite == null)
                return originalSprite;

            Texture2D originalTexture = originalSprite.texture;

            // ����������� �������� ���� ������� � ��������
            if (originalTexture == null || !originalTexture.isReadable)
            {
                Debug.LogWarning($"[SpriteColorCorrection] Texture '{originalTexture?.name}' is not readable. Enable Read/Write in import settings.");
                return originalSprite;
            }

            // ������� ����� ��������
            Texture2D newTexture = new Texture2D(originalTexture.width, originalTexture.height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave // ����� �� ��������� �� ��������� �����
            };

            Color[] pixels = originalTexture.GetPixels();
            Color[] newPixels = new Color[pixels.Length];
            float hueNormalized = hue / 360f;

            for (int i = 0; i < pixels.Length; i++)
            {
                Color pixel = pixels[i];
                // ���������� ��������� ���������� ������� ��� �����������
                if (pixel.a < 0.01f)
                {
                    newPixels[i] = pixel;
                    continue;
                }

                Color.RGBToHSV(pixel, out float h, out float s, out float v);

                h = (h + hueNormalized + 1f) % 1f;
                s = Mathf.Clamp01(s * (1f + saturation));
                v = Mathf.Clamp01(v + brightness);

                Color newColor = Color.HSVToRGB(h, s, v);
                newColor.a = pixel.a;
                newPixels[i] = newColor;
            }

            newTexture.SetPixels(newPixels);
            newTexture.Apply();

            Sprite newSprite = Sprite.Create(newTexture, originalSprite.rect, originalSprite.pivot, originalSprite.pixelsPerUnit);
            newSprite.name = $"{originalSprite.name}_cc";
            return newSprite;
        }

        /// <summary>
        /// ���������, ��������� �� ��������� (�����������)
        /// </summary>
        public static bool NeedsColorCorrection(float hue, float saturation, float brightness)
        {
            return Mathf.Abs(hue) > 0.01f || Mathf.Abs(saturation) > 0.01f || Mathf.Abs(brightness) > 0.01f;
        }
    }
}