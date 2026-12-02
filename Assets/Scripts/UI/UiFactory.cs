using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Builds simple uGUI elements at runtime (HUD, loadout and settings menu), so no scene or
/// prefab has to be edited. Layout reference: 1920 x 1080.
/// </summary>
public static class UiFactory
{
    public static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.1f, 0.94f);
    public static readonly Color ButtonColor = new Color(0.18f, 0.2f, 0.24f, 1f);
    public static readonly Color AccentColor = new Color(1f, 0.78f, 0.2f, 1f);
    public static readonly Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform CreateRect(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5; // UI
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static Image CreateImage(Transform parent, string name, Color color)
    {
        RectTransform rect = CreateRect(parent, name);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    /// <summary>Stretches the rect over its parent (with an optional inset in pixels).</summary>
    public static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    /// <summary>Anchors the rect at one point of its parent.</summary>
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string text, float fontSize, TextAlignmentOptions alignment)
    {
        RectTransform rect = CreateRect(parent, "Text");
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = alignment;
        label.color = TextColor;
        label.enableWordWrapping = true;
        label.raycastTarget = false;
        return label;
    }

    public static Button CreateButton(Transform parent, string text, float fontSize, UnityAction onClick, out TextMeshProUGUI label)
    {
        Image image = CreateImage(parent, "Button", Color.white);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        SetButtonColor(button, ButtonColor);
        if (onClick != null)
        {
            button.onClick.AddListener(onClick);
        }

        label = CreateText(image.transform, text, fontSize, TextAlignmentOptions.Center);
        Stretch(label.rectTransform, 8f);
        return button;
    }

    /// <summary>Normal colour plus clearly visible highlight / selection for mouse and controller.</summary>
    public static void SetButtonColor(Button button, Color normal)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = Color.Lerp(normal, Color.white, 0.25f);
        colors.selectedColor = Color.Lerp(normal, AccentColor, 0.6f);
        colors.pressedColor = Color.Lerp(normal, Color.black, 0.25f);
        colors.disabledColor = new Color(normal.r, normal.g, normal.b, normal.a * 0.4f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
    }

    public static VerticalLayoutGroup AddVerticalLayout(GameObject go, float spacing, int padding)
    {
        VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return layout;
    }

    public static HorizontalLayoutGroup AddHorizontalLayout(GameObject go, float spacing)
    {
        HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        return layout;
    }

    /// <summary>Preferred size inside a layout group. Use -1 to leave a value unset.</summary>
    public static LayoutElement Size(Component component, float preferredWidth, float preferredHeight, float flexibleWidth)
    {
        LayoutElement element = component.gameObject.GetComponent<LayoutElement>();
        if (element == null)
        {
            element = component.gameObject.AddComponent<LayoutElement>();
        }
        element.preferredWidth = preferredWidth;
        element.preferredHeight = preferredHeight;
        element.minHeight = preferredHeight;
        element.flexibleWidth = flexibleWidth;
        return element;
    }

    /// <summary>Takes the element out of controller navigation (e.g. HUD buttons during the match).</summary>
    public static void DisableNavigation(Selectable selectable)
    {
        Navigation navigation = selectable.navigation;
        navigation.mode = Navigation.Mode.None;
        selectable.navigation = navigation;
    }
}
