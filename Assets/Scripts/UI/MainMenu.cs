using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Dropdown _modelDropdown;
    [SerializeField] private TMP_Dropdown _modeDropdown;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _exitButton;
    [SerializeField] private GameObject _menuCard;

    [Header("Theme")]
    [SerializeField] private bool _applyPolishedTheme = true;
    [SerializeField] private string _titleText = "KART AI RACING";
    [SerializeField] private string _subtitleText = "DEEP Q-LEARNING TRACK";

    private SettingsPanelUI _settingsPanel;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Audio.AudioSettings.EnsureLoaded();
        UiThemeHelper.EnsureEventSystem();

        // Canvas dışındaki yardımcı/eski MainMenu bileşenlerinin sahnedeki butonlara ikinci kez bağlanmasını önle
        if (GetComponentInParent<Canvas>() == null)
        {
            return;
        }

        FindReferences();

        if (_settingsButton != null && _settingsButton.onClick.GetPersistentEventCount() == 0)
        {
            _settingsButton.onClick.RemoveListener(OpenSettings);
            _settingsButton.onClick.AddListener(OpenSettings);
        }

        if (_applyPolishedTheme && _menuCard == null)
        {
            ApplyPolishedTheme();
        }
    }

    private void Update()
    {
        if (_settingsPanel != null && _settingsPanel.IsOpen)
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _settingsPanel.Close();
            }
        }
    }

    private void FindReferences()
    {
        if (_modelDropdown == null)
            _modelDropdown = FindChildComponent<TMP_Dropdown>("ModelDropdown");
        if (_modeDropdown == null)
            _modeDropdown = FindChildComponent<TMP_Dropdown>("ModeDropdown");
        if (_startButton == null)
            _startButton = FindChildComponent<Button>("startButton");
        if (_settingsButton == null)
            _settingsButton = FindChildComponent<Button>("settingsButton");
        if (_exitButton == null)
            _exitButton = FindChildComponent<Button>("exitButton");
    }

    private T FindChildComponent<T>(string childName) where T : Component
    {
        foreach (T comp in GetComponentsInChildren<T>(true))
        {
            if (comp.gameObject.name == childName)
                return comp;
        }
        return null;
    }

    private void ApplyPolishedTheme()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        var selfRect = transform as RectTransform;
        if (selfRect != null)
        {
            UiThemeHelper.StretchFull(selfRect);
        }

        // Koyu yarım saydam arka plan katmanı (PauseMenu ile aynı atmosfer)
        var backdrop = UiThemeHelper.CreatePanel("MenuBackdrop", transform, new Color(0.05f, 0.07f, 0.10f, 0.84f));
        UiThemeHelper.StretchFull(backdrop);
        backdrop.SetAsFirstSibling();

        // Ortalanmış ana menü kartı (PauseMenu kartıyla birebir aynı palet)
        var card = UiThemeHelper.CreatePanel("MainMenuCard", transform, UiThemeHelper.PanelColor);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(480f, 560f);
        _menuCard = card.gameObject;

        var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 34, 34);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = UiThemeHelper.CreateText("Title", card, _titleText, 36f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        title.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

        var subtitle = UiThemeHelper.CreateText("Subtitle", card, _subtitleText, 14f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        subtitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

        var accentLine = UiThemeHelper.CreatePanel("AccentLine", card, UiThemeHelper.AccentColor);
        accentLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 3f;

        // Dropdown satırları
        if (_modeDropdown != null)
        {
            BuildDropdownRow(card, "MODE", _modeDropdown);
        }

        if (_modelDropdown != null)
        {
            BuildDropdownRow(card, "AI MODEL", _modelDropdown);
        }

        // Küçük boşluk
        var spacer = new GameObject("Spacer", typeof(RectTransform));
        spacer.transform.SetParent(card, false);
        spacer.AddComponent<LayoutElement>().preferredHeight = 6f;

        // Mevcut sahne butonlarını PauseMenu stiline dönüştür (Inspector onClick bağlantıları korunur)
        if (_startButton != null)
        {
            StyleExistingButton(_startButton, card, "Start Race", true);
        }

        if (_settingsButton != null)
        {
            StyleExistingButton(_settingsButton, card, "Settings", false);
        }

        if (_exitButton != null)
        {
            StyleExistingButton(_exitButton, card, "Quit", false);
        }
    }

    private void BuildDropdownRow(Transform parent, string labelText, TMP_Dropdown dropdown)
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

        dropdown.transform.SetParent(row.transform, false);
        var ddLe = dropdown.GetComponent<LayoutElement>();
        if (ddLe == null) ddLe = dropdown.gameObject.AddComponent<LayoutElement>();
        ddLe.flexibleWidth = 1f;
        ddLe.preferredHeight = 44f;

        var ddImg = dropdown.GetComponent<Image>();
        if (ddImg != null)
        {
            ddImg.color = UiThemeHelper.SliderTrackColor;
        }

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
    }

    private void StyleExistingButton(Button button, Transform parent, string labelText, bool isAccent)
    {
        button.transform.SetParent(parent, false);

        var rect = button.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(360f, 52f);
        }

        var le = button.GetComponent<LayoutElement>();
        if (le == null) le = button.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = 52f;
        le.flexibleWidth = 1f;

        var img = button.GetComponent<Image>();
        if (img != null)
        {
            img.color = isAccent ? UiThemeHelper.AccentColor : UiThemeHelper.ButtonNormalColor;
        }

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = isAccent ? new Color(1f, 0.90f, 0.84f, 1f) : UiThemeHelper.ButtonHoverColor;
        colors.pressedColor = isAccent ? new Color(0.85f, 0.72f, 0.64f, 1f) : UiThemeHelper.ButtonPressedColor;
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;

        var tmp = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            tmp.text = labelText;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = isAccent ? Color.white : UiThemeHelper.ButtonTextColor;
            tmp.alignment = TextAlignmentOptions.Center;
        }
    }

    public void OpenSettings()
    {
        if (_settingsPanel == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            Transform host = canvas != null ? canvas.transform : transform;
            _settingsPanel = SettingsPanelUI.Create(host, HandleSettingsClosed);
        }

        if (CanToggleMenuCard())
        {
            _menuCard.SetActive(false);
        }

        _settingsPanel.Open();
    }

    private void HandleSettingsClosed()
    {
        if (_menuCard != null)
        {
            _menuCard.SetActive(true);
        }
    }

    private bool CanToggleMenuCard()
    {
        if (_menuCard == null || _menuCard == gameObject) return false;
        if (_settingsPanel != null && _settingsPanel.transform.IsChildOf(_menuCard.transform)) return false;
        return true;
    }

    public void StartGame()
    {
        string modeText = _modeDropdown != null && _modeDropdown.options.Count > 0
            ? _modeDropdown.options[_modeDropdown.value].text
            : ServerConfig.SelectedMode;

        string modelText = _modelDropdown != null && _modelDropdown.options.Count > 0
            ? _modelDropdown.options[_modelDropdown.value].text
            : ServerConfig.SelectedModel;

        ServerConfig.SetFromDropdownTexts(modeText, modelText);
        Debug.Log($"ServerConfig ayarlandı -> Mode: {ServerConfig.SelectedMode}, Model: {ServerConfig.SelectedModel}");

        SceneManager.LoadScene("track_0");
    }

    public void ExitGame()
    {
        Debug.Log("Quitting Game");

        Application.Quit();
    }
}
