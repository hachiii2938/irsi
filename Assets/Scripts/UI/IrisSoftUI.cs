using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Shared soft Y2K pastel helpers matching the Figma IRIS UI.
/// </summary>
public static class IrisSoftUI
{
    public static readonly Color Ink = new Color(0.16f, 0.23f, 0.28f, 1f);
    public static readonly Color SoftInk = new Color(0.40f, 0.45f, 0.52f, 1f);
    public static readonly Color White = Color.white;
    public static readonly Color PanelFill = new Color(1f, 1f, 1f, 0.82f);
    public static readonly Color SoftPink = new Color(0.95f, 0.55f, 0.70f, 1f);
    public static readonly Color SoftSky = new Color(0.45f, 0.72f, 0.95f, 1f);
    public static readonly Color SoftMint = new Color(0.45f, 0.82f, 0.72f, 1f);
    public static readonly Color SoftPeach = new Color(1f, 0.75f, 0.65f, 1f);
    public static readonly Color SoftLilac = new Color(0.75f, 0.65f, 0.95f, 1f);
    public static readonly Color SoftLemon = new Color(0.98f, 0.85f, 0.40f, 1f);
    public static readonly Color SoftCoral = new Color(0.95f, 0.45f, 0.50f, 1f);
    public static readonly Color SoftBlue = new Color(0.40f, 0.55f, 0.90f, 1f);
    public static readonly Color OverlayDim = new Color(0.12f, 0.14f, 0.18f, 0.32f);
    public static readonly Color BgGradientTop = new Color(1f, 0.96f, 0.94f, 1f);

    private static TMP_FontAsset _cachedFont;

    public static TMP_FontAsset Font()
    {
        if (_cachedFont != null) return _cachedFont;

        try
        {
            var embedded = Resources.Load<UnityEngine.Font>("Fonts/STHeitiMedium");
            if (embedded != null)
            {
                _cachedFont = TMP_FontAsset.CreateFontAsset(embedded);
                if (_cachedFont != null) return _cachedFont;
            }

            var osFont = UnityEngine.Font.CreateDynamicFontFromOSFont(
                new[] { "STHeiti", "Heiti TC", "PingFang TC", "Arial Unicode MS" }, 48);
            if (osFont != null)
            {
                _cachedFont = TMP_FontAsset.CreateFontAsset(osFont);
                if (_cachedFont != null) return _cachedFont;
            }
        }
        catch
        {
            // Fall through to LiberationSans.
        }

        _cachedFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        return _cachedFont;
    }

    public static Sprite LoadUiSprite(string resourceName)
    {
        var sprite = Resources.Load<Sprite>("UI/" + resourceName);
        if (sprite != null) return sprite;

        var tex = Resources.Load<Texture2D>("UI/" + resourceName);
        if (tex == null) return null;
        try
        {
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }
        catch
        {
            return null;
        }
    }

    public static Image FullScreenImage(Transform parent, string name, Color color, bool raycast = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    public static Image SoftBlob(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Label(
        Transform parent,
        string name,
        string text,
        float size,
        Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(900, size * 1.5f);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        var font = Font();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = FontStyles.Bold;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button SoftPillButton(Transform parent, string name, string text, Vector2 size, Color fill)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.color = fill;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.3f, 0.35f, 0.45f, 0.18f);
        shadow.effectDistance = new Vector2(0, -6);

        var label = Label(go.transform, "Text", text, Mathf.Clamp(size.y * 0.36f, 18f, 28f), Ink);
        var lr = label.rectTransform;
        lr.anchorMin = Vector2.zero;
        lr.anchorMax = Vector2.one;
        lr.offsetMin = lr.offsetMax = Vector2.zero;

        SoftButtonFeedback.AttachTo(btn);
        return btn;
    }

    public static Button InvisibleHit(Transform parent, string name, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = new Color(1, 1, 1, 0.01f);
        img.raycastTarget = true;
        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        SoftButtonFeedback.AttachTo(btn);
        return btn;
    }

    public static GameObject SoftCard(Transform parent, string name, Vector2 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = PanelFill;
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.3f, 0.35f, 0.45f, 0.18f);
        shadow.effectDistance = new Vector2(0, -12);
        return go;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static void DestroyNamed(params string[] names)
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas != null)
        {
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                var child = canvas.transform.GetChild(i);
                for (int n = 0; n < names.Length; n++)
                {
                    if (child != null && child.name == names[n])
                        Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        for (int i = 0; i < names.Length; i++)
        {
            var active = GameObject.Find(names[i]);
            while (active != null)
            {
                Object.DestroyImmediate(active);
                active = GameObject.Find(names[i]);
            }
        }
    }
}
