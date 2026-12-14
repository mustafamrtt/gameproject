using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameAudioSettings = Audio.AudioSettings;

public class SettingsPanelUI : MonoBehaviour
{
    private GameObject _root;
    private Slider _masterSlider;
    private Slider _engineSlider;
    private Slider _skillSlider;
    private TextMeshProUGUI _masterValueText;
    private TextMeshProUGUI _engineValueText;
    private TextMeshProUGUI _skillValueText;
    private TextMeshProUGUI _muteButtonText;
    private TextMeshProUGUI _unitButtonText;
    private Action _onClose;

    public bool IsOpen => _root != null && _root.activeSelf;

    public static SettingsPanelUI Create(Transform parent, Action onClose)
    {
        var host = new GameObject("SettingsPanelController");
        host.transform.SetParent(parent, false);
        var panel = host.AddComponent<SettingsPanelUI>();
        panel.Initialize(parent, onClose);
        return panel;
    }

    private void Initialize(Transform parent, Action onClose)
    {
        _onClose = onClose;
        GameAudioSettings.EnsureLoaded();

        var backdrop = UiThemeHelper.CreatePanel("SettingsBackdrop", parent, UiThemeHelper.BackdropColor);
        UiThemeHelper.StretchFull(backdrop);
        _root = backdrop.gameObject;

        var card = UiThemeHelper.CreatePanel("SettingsCard", backdrop, UiThemeHelper.PanelColor);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(620f, 540f);

        var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(38, 38, 32, 32);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = UiThemeHelper.CreateText("Title", card, "SETTINGS", 36f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        var titleLe = title.gameObject.AddComponent<LayoutElement>();
        titleLe.preferredHeight = 48f;

        var accentLine = UiThemeHelper.CreatePanel("AccentLine", card, UiThemeHelper.AccentColor);
        var lineLe = accentLine.gameObject.AddComponent<LayoutElement>();
        lineLe.preferredHeight = 3f;

        _masterSlider = UiThemeHelper.CreateLabeledSlider("MasterVolumeRow", card, "Master Volume", GameAudioSettings.MasterVolume, out _masterValueText);
        _masterSlider.onValueChanged.AddListener(v =>
        {
            GameAudioSettings.MasterVolume = v;
            RefreshLabels();
        });

        _engineSlider = UiThemeHelper.CreateLabeledSlider("EngineVolumeRow", card, "Engine Volume", GameAudioSettings.EngineVolume, out _engineValueText);
        _engineSlider.onValueChanged.AddListener(v =>
        {
            GameAudioSettings.EngineVolume = v;
            RefreshLabels();
        });

        _skillSlider = UiThemeHelper.CreateLabeledSlider("SkillVolumeRow", card, "Skill / SFX", GameAudioSettings.SkillVolume, out _skillValueText);
        _skillSlider.onValueChanged.AddListener(v =>
        {
            GameAudioSettings.SkillVolume = v;
            RefreshLabels();
        });

        var muteBtn = UiThemeHelper.CreateToggleRow("MuteRow", card, "Mute All Audio", "", out _muteButtonText);
        muteBtn.onClick.AddListener(() =>
        {
            GameAudioSettings.IsMuted = !GameAudioSettings.IsMuted;
            RefreshLabels();
        });

        var unitBtn = UiThemeHelper.CreateToggleRow("SpeedUnitRow", card, "Speed Unit", "", out _unitButtonText);
        unitBtn.onClick.AddListener(() =>
        {
            GameAudioSettings.SpeedUnitKmh = !GameAudioSettings.SpeedUnitKmh;
            RefreshLabels();
        });

        var footer = new GameObject("FooterButtons", typeof(RectTransform));
        footer.transform.SetParent(card, false);
        var footerLe = footer.AddComponent<LayoutElement>();
        footerLe.preferredHeight = 56f;
        var hlg = footer.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;

        var resetBtn = UiThemeHelper.CreateMenuButton("ResetButton", footer.transform, "Reset Defaults", 240f, 48f, false);
        resetBtn.onClick.AddListener(() =>
        {
            GameAudioSettings.ResetDefaults();
            SyncFromSettings();
        });

        var backBtn = UiThemeHelper.CreateMenuButton("BackButton", footer.transform, "Back", 240f, 48f, true);
        backBtn.onClick.AddListener(Close);

        SyncFromSettings();
        _root.SetActive(false);
    }

    public void Open()
    {
        if (_root == null) return;
        SyncFromSettings();
        _root.transform.SetAsLastSibling();
        _root.SetActive(true);
    }

    public void Close()
    {
        if (_root == null) return;
        GameAudioSettings.Save();
        _root.SetActive(false);
        _onClose?.Invoke();
    }

    private void SyncFromSettings()
    {
        if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(GameAudioSettings.MasterVolume);
        if (_engineSlider != null) _engineSlider.SetValueWithoutNotify(GameAudioSettings.EngineVolume);
        if (_skillSlider != null) _skillSlider.SetValueWithoutNotify(GameAudioSettings.SkillVolume);
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        if (_masterValueText != null) _masterValueText.text = $"{Mathf.RoundToInt(GameAudioSettings.MasterVolume * 100f)}%";
        if (_engineValueText != null) _engineValueText.text = $"{Mathf.RoundToInt(GameAudioSettings.EngineVolume * 100f)}%";
        if (_skillValueText != null) _skillValueText.text = $"{Mathf.RoundToInt(GameAudioSettings.SkillVolume * 100f)}%";
        if (_muteButtonText != null) _muteButtonText.text = GameAudioSettings.IsMuted ? "MUTED" : "ON";
        if (_unitButtonText != null) _unitButtonText.text = GameAudioSettings.SpeedUnitKmh ? "KM/H" : "MPH";
    }
}
