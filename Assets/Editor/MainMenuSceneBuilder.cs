using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuSceneBuilder
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Tools/Build MainMenu Scene")]
    public static void BuildMainMenuScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObj.GetComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.gameObject.AddComponent<GraphicRaycaster>();

        EnsureEventSystem();

        // Mevcut MainMenu objesi içindeki dropdown'ları (Template + Scrollbar dahil) koruyup yeniden kullan
        TMP_Dropdown existingModeDd = FindDropdownByName(canvas.transform, "ModeDropdown");
        TMP_Dropdown existingModelDd = FindDropdownByName(canvas.transform, "ModelDropdown");

        Transform tempHolder = new GameObject("__TempDropdownHolder").transform;
        if (existingModeDd != null) existingModeDd.transform.SetParent(tempHolder, false);
        if (existingModelDd != null) existingModelDd.transform.SetParent(tempHolder, false);

        // Eski MainMenu objesini temizle (Background korunur)
        Transform oldMenu = canvas.transform.Find("MainMenu");
        if (oldMenu != null)
        {
            Object.DestroyImmediate(oldMenu.gameObject);
        }

        // Yeni temiz MainMenu kökü
        var menuObj = new GameObject("MainMenu", typeof(RectTransform));
        menuObj.transform.SetParent(canvas.transform, false);
        var menuRect = menuObj.GetComponent<RectTransform>();
        UiThemeHelper.StretchFull(menuRect);
        var mainMenu = menuObj.AddComponent<MainMenu>();

        // Koyu yarım saydam arka plan katmanı
        var backdrop = UiThemeHelper.CreatePanel("MenuBackdrop", menuObj.transform, new Color(0.05f, 0.07f, 0.10f, 0.84f));
        UiThemeHelper.StretchFull(backdrop);

        // Ortalanmış ana menü kartı (PauseMenu ile birebir aynı stil)
        var card = UiThemeHelper.CreatePanel("MainMenuCard", menuObj.transform, UiThemeHelper.PanelColor);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta = new Vector2(480f, 560f);

        var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 34, 34);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = UiThemeHelper.CreateText("Title", card, "KART AI RACING", 36f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

        var subtitle = UiThemeHelper.CreateText("Subtitle", card, "DEEP Q-LEARNING TRACK", 14f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        subtitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

        var accentLine = UiThemeHelper.CreatePanel("AccentLine", card, UiThemeHelper.AccentColor);
        accentLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 3f;

        TMP_Dropdown modeDropdown = BuildDropdownRow(card, "MODE", "ModeDropdown", existingModeDd, new[] { "Test", "Training" });
        TMP_Dropdown modelDropdown = BuildDropdownRow(card, "AI MODEL", "ModelDropdown", existingModelDd, new[] { "UNTRAINED", "TRAINED" });

        Object.DestroyImmediate(tempHolder.gameObject);

        var spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.transform.SetParent(card, false);
        spacer.AddComponent<LayoutElement>().preferredHeight = 6f;

        Button startBtn = UiThemeHelper.CreateMenuButton("startButton", card, "Start Race", 360f, 52f, true);
        Button settingsBtn = UiThemeHelper.CreateMenuButton("settingsButton", card, "Settings", 360f, 52f, false);
        Button exitBtn = UiThemeHelper.CreateMenuButton("exitButton", card, "Quit", 360f, 52f, false);

        UnityEventTools.AddPersistentListener(startBtn.onClick, mainMenu.StartGame);
        UnityEventTools.AddPersistentListener(settingsBtn.onClick, mainMenu.OpenSettings);
        UnityEventTools.AddPersistentListener(exitBtn.onClick, mainMenu.ExitGame);

        // Inspector referanslarını doğrudan bağla ve runtime yeniden-oluşturmayı kapat
        var so = new SerializedObject(mainMenu);
        so.FindProperty("_modeDropdown").objectReferenceValue = modeDropdown;
        so.FindProperty("_modelDropdown").objectReferenceValue = modelDropdown;
        so.FindProperty("_startButton").objectReferenceValue = startBtn;
        so.FindProperty("_settingsButton").objectReferenceValue = settingsBtn;
        so.FindProperty("_exitButton").objectReferenceValue = exitBtn;
        so.FindProperty("_menuCard").objectReferenceValue = card.gameObject;
        so.FindProperty("_applyPolishedTheme").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[MainMenuSceneBuilder] MainMenu.unity sahnesi PauseMenu tarzında güncellendi ve kaydedildi!");
    }

    private static TMP_Dropdown FindDropdownByName(Transform root, string targetName)
    {
        foreach (var dd in root.GetComponentsInChildren<TMP_Dropdown>(true))
        {
            if (dd.gameObject.name == targetName)
                return dd;
        }
        return null;
    }

    private static TMP_Dropdown BuildDropdownRow(
        Transform parent,
        string labelText,
        string dropdownName,
        TMP_Dropdown existing,
        string[] defaultOptions)
    {
        var row = new GameObject($"{labelText}_Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        row.AddComponent<LayoutElement>().preferredHeight = 48f;

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        var label = UiThemeHelper.CreateText("Label", row.transform, labelText, 16f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        label.gameObject.AddComponent<LayoutElement>().preferredWidth = 110f;

        TMP_Dropdown dropdown = existing;
        if (dropdown == null)
        {
            dropdown = CreateFreshDropdown(dropdownName, row.transform, defaultOptions);
        }
        else
        {
            dropdown.gameObject.name = dropdownName;
            dropdown.transform.SetParent(row.transform, false);
        }

        var ddLe = dropdown.GetComponent<LayoutElement>();
        if (ddLe == null) ddLe = dropdown.gameObject.AddComponent<LayoutElement>();
        ddLe.flexibleWidth = 1f;
        ddLe.preferredHeight = 44f;

        var ddImg = dropdown.GetComponent<Image>();
        if (ddImg != null) ddImg.color = UiThemeHelper.SliderTrackColor;

        var colors = dropdown.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.2f, 1f);
        colors.pressedColor = new Color(0.9f, 0.9f, 0.95f, 1f);
        dropdown.colors = colors;

        if (dropdown.captionText != null)
        {
            dropdown.captionText.color = UiThemeHelper.PrimaryTextColor;
            dropdown.captionText.fontSize = 18f;
            dropdown.captionText.fontStyle = FontStyles.Bold;
        }

        if (dropdown.itemText != null)
        {
            dropdown.itemText.color = UiThemeHelper.ButtonTextColor;
            dropdown.itemText.fontSize = 17f;
        }

        return dropdown;
    }

    private static TMP_Dropdown CreateFreshDropdown(string name, Transform parent, string[] options)
    {
        var ddObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_Dropdown));
        ddObj.transform.SetParent(parent, false);
        var dropdown = ddObj.GetComponent<TMP_Dropdown>();

        var caption = UiThemeHelper.CreateText("Label", ddObj.transform, options[0], 18f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        caption.rectTransform.anchorMin = Vector2.zero;
        caption.rectTransform.anchorMax = Vector2.one;
        caption.rectTransform.offsetMin = new Vector2(14f, 4f);
        caption.rectTransform.offsetMax = new Vector2(-34f, -4f);
        dropdown.captionText = caption;

        var template = UiThemeHelper.CreatePanel("Template", ddObj.transform, Color.white);
        template.anchorMin = new Vector2(0f, 0f);
        template.anchorMax = new Vector2(1f, 0f);
        template.pivot = new Vector2(0.5f, 1f);
        template.anchoredPosition = new Vector2(0f, -2f);
        template.sizeDelta = new Vector2(0f, 120f);
        var scrollRect = template.gameObject.AddComponent<ScrollRect>();

        var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(template, false);
        var vpRect = viewport.GetComponent<RectTransform>();
        UiThemeHelper.StretchFull(vpRect);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        var content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(0f, 36f);

        var item = new GameObject("Item", typeof(RectTransform), typeof(Toggle));
        item.transform.SetParent(content.transform, false);
        var itemRect = item.GetComponent<RectTransform>();
        itemRect.anchorMin = new Vector2(0f, 0.5f);
        itemRect.anchorMax = new Vector2(1f, 0.5f);
        itemRect.sizeDelta = new Vector2(0f, 36f);

        var itemBg = UiThemeHelper.CreatePanel("Item Background", item.transform, new Color(0.95f, 0.96f, 0.98f, 1f));
        UiThemeHelper.StretchFull(itemBg);

        var itemLabel = UiThemeHelper.CreateText("Item Label", item.transform, "Option", 17f, UiThemeHelper.ButtonTextColor, TextAlignmentOptions.Left, FontStyles.Normal);
        itemLabel.rectTransform.anchorMin = Vector2.zero;
        itemLabel.rectTransform.anchorMax = Vector2.one;
        itemLabel.rectTransform.offsetMin = new Vector2(14f, 2f);
        itemLabel.rectTransform.offsetMax = new Vector2(-14f, -2f);

        var toggle = item.GetComponent<Toggle>();
        toggle.targetGraphic = itemBg.GetComponent<Image>();
        toggle.isOn = true;

        scrollRect.viewport = vpRect;
        scrollRect.content = contentRect;
        scrollRect.horizontal = false;

        dropdown.template = template;
        dropdown.itemText = itemLabel;
        dropdown.options = new List<TMP_Dropdown.OptionData>();
        foreach (string opt in options)
            dropdown.options.Add(new TMP_Dropdown.OptionData(opt));
        dropdown.value = 0;
        dropdown.RefreshShownValue();

        template.gameObject.SetActive(false);
        return dropdown;
    }

    private static void EnsureEventSystem()
    {
        var es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();
        }
    }
}
