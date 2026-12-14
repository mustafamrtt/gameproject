using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class UiThemeHelper
{
    public static readonly Color BackdropColor = new(0.05f, 0.07f, 0.10f, 0.78f);
    public static readonly Color PanelColor = new(0.11f, 0.14f, 0.19f, 0.94f);
    public static readonly Color CardColor = new(0.08f, 0.10f, 0.14f, 0.84f);
    public static readonly Color AccentColor = new(0.95f, 0.42f, 0.14f, 1f);
    public static readonly Color ButtonNormalColor = new(0.96f, 0.96f, 0.96f, 1f);
    public static readonly Color ButtonHoverColor = new(0.86f, 0.90f, 0.96f, 1f);
    public static readonly Color ButtonPressedColor = new(0.75f, 0.80f, 0.88f, 1f);
    public static readonly Color ButtonTextColor = new(0.12f, 0.14f, 0.18f, 1f);
    public static readonly Color PrimaryTextColor = new(0.97f, 0.98f, 1f, 1f);
    public static readonly Color SecondaryTextColor = new(0.74f, 0.78f, 0.85f, 1f);
    public static readonly Color HighlightRowColor = new(0.95f, 0.42f, 0.14f, 0.28f);
    public static readonly Color SliderTrackColor = new(0.22f, 0.26f, 0.34f, 1f);

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        var esObj = new GameObject("EventSystem");
        esObj.AddComponent<EventSystem>();
        esObj.AddComponent<InputSystemUIInputModule>();
    }

    public static Canvas CreateOverlayCanvas(string name, int sortingOrder)
    {
        var canvasObj = new GameObject(name);
        return AttachOverlayCanvas(canvasObj, sortingOrder);
    }

    public static Canvas AttachOverlayCanvas(GameObject target, int sortingOrder)
    {
        var canvas = target.GetComponent<Canvas>();
        if (canvas == null) canvas = target.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        var scaler = target.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = target.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        if (target.GetComponent<GraphicRaycaster>() == null)
        {
            target.AddComponent<GraphicRaycaster>();
        }
        return canvas;
    }

    public static RectTransform CreatePanel(string name, Transform parent, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var img = obj.GetComponent<Image>();
        img.color = color;
        return obj.GetComponent<RectTransform>();
    }

    public static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        FontStyles style = FontStyles.Normal)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
        {
            tmp.font = TMP_Settings.defaultFontAsset;
        }
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        return tmp;
    }

    public static Button CreateMenuButton(
        string name,
        Transform parent,
        string label,
        float width = 320f,
        float height = 54f,
        bool isAccent = false)
    {
        var btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);

        var rect = btnObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, height);

        var le = btnObj.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = height;

        var img = btnObj.GetComponent<Image>();
        img.color = isAccent ? AccentColor : ButtonNormalColor;

        var btn = btnObj.GetComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = isAccent ? new Color(1f, 0.90f, 0.84f, 1f) : ButtonHoverColor;
        colors.pressedColor = isAccent ? new Color(0.85f, 0.72f, 0.64f, 1f) : ButtonPressedColor;
        colors.selectedColor = colors.highlightedColor;
        btn.colors = colors;

        var text = CreateText(
            "Label",
            btnObj.transform,
            label,
            24f,
            isAccent ? Color.white : ButtonTextColor,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );
        StretchFull(text.rectTransform);
        return btn;
    }

    public static Slider CreateLabeledSlider(
        string name,
        Transform parent,
        string labelText,
        float initialValue,
        out TextMeshProUGUI valueLabel)
    {
        var row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.preferredHeight = 56f;

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var title = CreateText("Title", row.transform, labelText, 20f, PrimaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        var titleLe = title.gameObject.AddComponent<LayoutElement>();
        titleLe.preferredWidth = 195f;
        titleLe.preferredHeight = 36f;

        var sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(row.transform, false);
        var sliderLe = sliderObj.AddComponent<LayoutElement>();
        sliderLe.flexibleWidth = 1f;
        sliderLe.preferredHeight = 28f;

        var bg = CreatePanel("Background", sliderObj.transform, SliderTrackColor);
        bg.anchorMin = new Vector2(0f, 0.35f);
        bg.anchorMax = new Vector2(1f, 0.65f);
        bg.offsetMin = Vector2.zero;
        bg.offsetMax = Vector2.zero;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObj.transform, false);
        var fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = new Vector2(0f, 0.35f);
        fillAreaRect.anchorMax = new Vector2(1f, 0.65f);
        fillAreaRect.offsetMin = Vector2.zero;
        fillAreaRect.offsetMax = Vector2.zero;

        var fill = CreatePanel("Fill", fillArea.transform, AccentColor);
        StretchFull(fill);

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderObj.transform, false);
        StretchFull(handleArea.GetComponent<RectTransform>());

        var handle = CreatePanel("Handle", handleArea.transform, Color.white);
        handle.sizeDelta = new Vector2(20f, 26f);

        var slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(initialValue);

        valueLabel = CreateText(
            "Value",
            row.transform,
            $"{Mathf.RoundToInt(initialValue * 100f)}%",
            19f,
            SecondaryTextColor,
            TextAlignmentOptions.Right,
            FontStyles.Bold
        );
        var valLe = valueLabel.gameObject.AddComponent<LayoutElement>();
        valLe.preferredWidth = 64f;
        valLe.preferredHeight = 36f;

        return slider;
    }

    public static Button CreateToggleRow(
        string name,
        Transform parent,
        string labelText,
        string initialStateText,
        out TextMeshProUGUI stateLabel)
    {
        var row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rowLe = row.AddComponent<LayoutElement>();
        rowLe.preferredHeight = 48f;

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var title = CreateText("Title", row.transform, labelText, 20f, PrimaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        var titleLe = title.gameObject.AddComponent<LayoutElement>();
        titleLe.flexibleWidth = 1f;
        titleLe.preferredHeight = 36f;

        var btn = CreateMenuButton("ToggleButton", row.transform, initialStateText, 145f, 40f, false);
        stateLabel = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (stateLabel != null)
        {
            stateLabel.fontSize = 18f;
        }
        return btn;
    }
}
