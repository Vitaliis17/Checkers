using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class GameHud
{
    private readonly Canvas _canvas;
    private readonly List<Graphic> _elements = new List<Graphic>();
    private Sprite _rounded;
    private int _next;

    public GameHud(Transform parent, string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        root.transform.SetParent(parent, false);
        _canvas = root.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = order;
    }

    public void Begin()
    {
        _canvas.enabled = true;
        _next = 0;
    }

    public void End()
    {
        for (int i = _next; i < _elements.Count; i++)
            _elements[i].gameObject.SetActive(false);
    }

    public void Hide() => _canvas.enabled = false;

    public void Dispose()
    {
        Object.Destroy(_canvas.gameObject);
        if (_rounded != null)
        {
            Object.Destroy(_rounded.texture);
            Object.Destroy(_rounded);
        }
    }

    public Image Fill(Rect rect, Color color, float radius)
    {
        Image image = Get<Image>(rect);
        image.color = color;
        image.sprite = radius > 0f ? (_rounded ??= CreateRoundedSprite()) : null;
        image.type = radius > 0f ? Image.Type.Sliced : Image.Type.Simple;
        if (radius > 0f)
            image.pixelsPerUnitMultiplier = 16f / radius;
        return image;
    }

    public TextMeshProUGUI Label(Rect rect, string text, float size, bool bold = true,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        TextWrappingModes wrapping = TextWrappingModes.NoWrap)
    {
        TextMeshProUGUI label = Get<TextMeshProUGUI>(rect);
        if (label.font != TMP_Settings.defaultFontAsset)
            label.font = TMP_Settings.defaultFontAsset;
        label.color = Color.white;
        label.richText = false;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = alignment;
        label.textWrappingMode = wrapping;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    public static void Place(RectTransform transform, Rect rect)
    {
        transform.anchoredPosition = new Vector2(rect.x, -rect.y);
        transform.sizeDelta = rect.size;
    }

    private T Get<T>(Rect rect) where T : Graphic
    {
        // Keep the draw order while reusing labels and backgrounds across frames.
        int index = _next;
        while (index < _elements.Count && !(_elements[index] is T))
            index++;

        if (index == _elements.Count)
        {
            var child = new GameObject(typeof(T).Name, typeof(RectTransform));
            child.transform.SetParent(_canvas.transform, false);
            T graphic = child.AddComponent<T>();
            graphic.raycastTarget = false;
            RectTransform transform = graphic.rectTransform;
            transform.anchorMin = transform.anchorMax = transform.pivot = new Vector2(0f, 1f);
            _elements.Add(graphic);
        }

        T element = (T)_elements[index];
        if (index != _next)
        {
            _elements.RemoveAt(index);
            _elements.Insert(_next, element);
            element.transform.SetSiblingIndex(_next);
        }

        _next++;
        Place(element.rectTransform, rect);
        element.gameObject.SetActive(true);
        return element;
    }

    private static Sprite CreateRoundedSprite()
    {
        const int radius = 16;
        const int size = radius * 2 + 2;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size / 2f) - 1f);
                float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size / 2f) - 1f);
                float alpha = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}
