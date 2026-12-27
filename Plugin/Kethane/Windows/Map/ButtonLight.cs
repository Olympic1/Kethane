using KSP.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Kethane.Windows.Map;

/// <summary>
/// Fills the hexagon of the toolbar button with a light that slowly goes up and down. It is drawn here, on top of the
/// icon, which stays as it is.
/// </summary>
internal static class ButtonLight
{
    private static readonly Color color = new Color32(140, 230, 40, 255);

    // seconds from bright to bright
    private const float period = 3;
    private const float minAlpha = 0.15f;

    private const int size = 128;
    // from the middle of the icon to the inner side of its line, as a fraction of the icon
    private const float innerRadius = 0.265f;

    private static RawImage image;

    // every frame
    public static void Update(ApplicationLauncherButton button, bool isOn)
    {
        if (button == null || button.sprite == null) { return; }
        if (image == null)
        {
            if (!isOn) { return; }
            image = create(button.sprite.rectTransform);
        }
        if (image.enabled != isOn) { image.enabled = isOn; }
        if (!isOn) { return; }

        var brightness = (1 + Mathf.Cos(Time.unscaledTime * 2 * Mathf.PI / period)) / 2;
        image.color = new Color(color.r, color.g, color.b, Mathf.Lerp(minAlpha, 1, brightness));
    }

    private static RawImage create(RectTransform icon)
    {
        var light = new GameObject("KethaneButtonLight", typeof(RectTransform)) { layer = icon.gameObject.layer };
        var rect = (RectTransform)light.transform;
        rect.SetParent(icon, false);
        // as large as the icon
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var result = light.AddComponent<RawImage>();
        result.texture = drawHexagon();
        // clicks are for the button
        result.raycastTarget = false;
        return result;
    }

    // white, with corners to the left and right
    private static Texture2D drawHexagon()
    {
        var pixels = new Color32[size * size];
        for (int i = 0; i < pixels.Length; i++)
        {
            var x = Mathf.Abs(i % size + 0.5f - size / 2f);
            var y = Mathf.Abs(i / size + 0.5f - size / 2f);
            // to the nearest of the six sides
            var distance = innerRadius * size - Mathf.Max(y, x * Mathf.Sqrt(3) / 2 + y / 2);
            pixels[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(distance + 0.5f)));
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
