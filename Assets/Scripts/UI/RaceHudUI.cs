using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameAudioSettings = Audio.AudioSettings;

public class RaceHudUI : MonoBehaviour
{
    private const float MaxDisplaySpeedMps = 36f;
    private const int MaxLeaderboardRows = 6;

    private RaceManager _raceManager;
    private CheckpointTracker _trackedTracker;
    private Rigidbody _trackedRb;
    private CarController _trackedCar;
    private bool _trackingPlayer;

    private Canvas _canvas;
    private RectTransform _safeAreaRoot;
    private Rect _lastSafeArea;
    private Vector2Int _lastScreenSize;
    private TextMeshProUGUI _positionText;
    private TextMeshProUGUI _positionTotalText;
    private TextMeshProUGUI _lapText;
    private TextMeshProUGUI _checkpointText;
    private TextMeshProUGUI _timerText;
    private TextMeshProUGUI _speedValueText;
    private TextMeshProUGUI _speedUnitText;
    private RectTransform _speedBarFillRect;
    private TextMeshProUGUI _skillBadgeText;
    private Image _skillBadgeBg;

    private readonly List<LeaderboardRow> _leaderboardRows = new();
    private float _nextLookupTime;

    private struct LeaderboardRow
    {
        public GameObject Root;
        public Image Background;
        public TextMeshProUGUI RankText;
        public TextMeshProUGUI NameText;
        public TextMeshProUGUI LapText;
        public TextMeshProUGUI TimeText;
    }

    private void Awake()
    {
        GameAudioSettings.EnsureLoaded();
        BuildHUD();
    }

    private void BuildHUD()
    {
        _canvas = UiThemeHelper.AttachOverlayCanvas(gameObject, 50);

        var safeObj = new GameObject("SafeAreaRoot", typeof(RectTransform));
        safeObj.transform.SetParent(_canvas.transform, false);
        _safeAreaRoot = safeObj.GetComponent<RectTransform>();
        ApplySafeArea();

        BuildTopLeftCard();
        BuildTopCenterTimer();
        BuildTopRightLeaderboard();
        BuildBottomLeftSkillCard();
        BuildBottomRightSpeedometer();
    }

    private void ApplySafeArea()
    {
        if (_safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;

        Rect safe = Screen.safeArea;
        _lastSafeArea = safe;
        _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        Vector2 anchorMin = safe.position;
        Vector2 anchorMax = safe.position + safe.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        _safeAreaRoot.anchorMin = anchorMin;
        _safeAreaRoot.anchorMax = anchorMax;
        _safeAreaRoot.offsetMin = Vector2.zero;
        _safeAreaRoot.offsetMax = Vector2.zero;
    }

    private void BuildTopLeftCard()
    {
        var card = UiThemeHelper.CreatePanel("PositionLapCard", _safeAreaRoot, UiThemeHelper.CardColor);
        card.anchorMin = new Vector2(0f, 1f);
        card.anchorMax = new Vector2(0f, 1f);
        card.pivot = new Vector2(0f, 1f);
        card.anchoredPosition = new Vector2(28f, -24f);
        card.sizeDelta = new Vector2(270f, 136f);

        var accent = UiThemeHelper.CreatePanel("Accent", card, UiThemeHelper.AccentColor);
        accent.anchorMin = new Vector2(0f, 0f);
        accent.anchorMax = new Vector2(0f, 1f);
        accent.pivot = new Vector2(0f, 0.5f);
        accent.sizeDelta = new Vector2(5f, 0f);
        accent.anchoredPosition = Vector2.zero;

        _positionText = UiThemeHelper.CreateText("PosValue", card, "1st", 46f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        _positionText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _positionText.rectTransform.anchorMax = new Vector2(0f, 1f);
        _positionText.rectTransform.pivot = new Vector2(0f, 1f);
        _positionText.rectTransform.anchoredPosition = new Vector2(20f, -10f);
        _positionText.rectTransform.sizeDelta = new Vector2(120f, 54f);

        _positionTotalText = UiThemeHelper.CreateText("PosTotal", card, "/ 1", 22f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        _positionTotalText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _positionTotalText.rectTransform.anchorMax = new Vector2(0f, 1f);
        _positionTotalText.rectTransform.pivot = new Vector2(0f, 1f);
        _positionTotalText.rectTransform.anchoredPosition = new Vector2(138f, -28f);
        _positionTotalText.rectTransform.sizeDelta = new Vector2(110f, 34f);

        _lapText = UiThemeHelper.CreateText("LapText", card, "LAP 1", 24f, UiThemeHelper.AccentColor, TextAlignmentOptions.Left, FontStyles.Bold);
        _lapText.rectTransform.anchorMin = new Vector2(0f, 0f);
        _lapText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _lapText.rectTransform.pivot = new Vector2(0.5f, 0f);
        _lapText.rectTransform.offsetMin = new Vector2(20f, 38f);
        _lapText.rectTransform.offsetMax = new Vector2(-16f, 68f);

        _checkpointText = UiThemeHelper.CreateText("CpText", card, "CP 0 / 0", 17f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Left, FontStyles.Normal);
        _checkpointText.rectTransform.anchorMin = new Vector2(0f, 0f);
        _checkpointText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _checkpointText.rectTransform.pivot = new Vector2(0.5f, 0f);
        _checkpointText.rectTransform.offsetMin = new Vector2(20f, 12f);
        _checkpointText.rectTransform.offsetMax = new Vector2(-16f, 36f);
    }

    private void BuildTopCenterTimer()
    {
        var card = UiThemeHelper.CreatePanel("TimerCard", _safeAreaRoot, UiThemeHelper.CardColor);
        card.anchorMin = new Vector2(0.5f, 1f);
        card.anchorMax = new Vector2(0.5f, 1f);
        card.pivot = new Vector2(0.5f, 1f);
        card.anchoredPosition = new Vector2(0f, -24f);
        card.sizeDelta = new Vector2(230f, 66f);

        var label = UiThemeHelper.CreateText("TimerLabel", card, "TIME", 13f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        label.rectTransform.anchorMin = new Vector2(0f, 1f);
        label.rectTransform.anchorMax = new Vector2(1f, 1f);
        label.rectTransform.pivot = new Vector2(0.5f, 1f);
        label.rectTransform.offsetMin = new Vector2(8f, -24f);
        label.rectTransform.offsetMax = new Vector2(-8f, -6f);

        _timerText = UiThemeHelper.CreateText("TimerValue", card, "00:00.00", 30f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        _timerText.rectTransform.anchorMin = new Vector2(0f, 0f);
        _timerText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _timerText.rectTransform.pivot = new Vector2(0.5f, 0f);
        _timerText.rectTransform.offsetMin = new Vector2(8f, 6f);
        _timerText.rectTransform.offsetMax = new Vector2(-8f, 42f);
    }

    private void BuildTopRightLeaderboard()
    {
        var card = UiThemeHelper.CreatePanel("LeaderboardCard", _safeAreaRoot, UiThemeHelper.CardColor);
        card.anchorMin = new Vector2(1f, 1f);
        card.anchorMax = new Vector2(1f, 1f);
        card.pivot = new Vector2(1f, 1f);
        card.anchoredPosition = new Vector2(-28f, -24f);
        card.sizeDelta = new Vector2(360f, 44f + MaxLeaderboardRows * 32f + 16f);

        var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 10, 10);
        vlg.spacing = 4f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var header = UiThemeHelper.CreateText("Header", card, "STANDINGS", 16f, UiThemeHelper.AccentColor, TextAlignmentOptions.Left, FontStyles.Bold);
        var headerLe = header.gameObject.AddComponent<LayoutElement>();
        headerLe.preferredHeight = 24f;

        for (int i = 0; i < MaxLeaderboardRows; i++)
        {
            var rowPanel = UiThemeHelper.CreatePanel($"Row_{i}", card, new Color(1f, 1f, 1f, 0.04f));
            var rowLe = rowPanel.gameObject.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 28f;

            var hlg = rowPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 0, 0);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var rankTxt = UiThemeHelper.CreateText("Rank", rowPanel, "", 16f, UiThemeHelper.AccentColor, TextAlignmentOptions.Left, FontStyles.Bold);
            rankTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;

            var nameTxt = UiThemeHelper.CreateText("Name", rowPanel, "", 15f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Left, FontStyles.Normal);
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            nameTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var lapTxt = UiThemeHelper.CreateText("Lap", rowPanel, "", 15f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Right, FontStyles.Bold);
            lapTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 54f;

            var timeTxt = UiThemeHelper.CreateText("Time", rowPanel, "", 15f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Right, FontStyles.Normal);
            timeTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 76f;

            rowPanel.gameObject.SetActive(false);

            _leaderboardRows.Add(new LeaderboardRow
            {
                Root = rowPanel.gameObject,
                Background = rowPanel.GetComponent<Image>(),
                RankText = rankTxt,
                NameText = nameTxt,
                LapText = lapTxt,
                TimeText = timeTxt
            });
        }
    }

    private void BuildBottomLeftSkillCard()
    {
        var card = UiThemeHelper.CreatePanel("SkillCard", _safeAreaRoot, UiThemeHelper.CardColor);
        card.anchorMin = new Vector2(0f, 0f);
        card.anchorMax = new Vector2(0f, 0f);
        card.pivot = new Vector2(0f, 0f);
        card.anchoredPosition = new Vector2(28f, 24f);
        card.sizeDelta = new Vector2(230f, 82f);
        _skillBadgeBg = card.GetComponent<Image>();

        var label = UiThemeHelper.CreateText("SkillLabel", card, "ACTIVE SKILL", 13f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        label.rectTransform.anchorMin = new Vector2(0f, 1f);
        label.rectTransform.anchorMax = new Vector2(1f, 1f);
        label.rectTransform.pivot = new Vector2(0.5f, 1f);
        label.rectTransform.offsetMin = new Vector2(16f, -28f);
        label.rectTransform.offsetMax = new Vector2(-16f, -10f);

        _skillBadgeText = UiThemeHelper.CreateText("SkillValue", card, "NONE", 24f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Left, FontStyles.Bold);
        _skillBadgeText.rectTransform.anchorMin = new Vector2(0f, 0f);
        _skillBadgeText.rectTransform.anchorMax = new Vector2(1f, 0f);
        _skillBadgeText.rectTransform.pivot = new Vector2(0.5f, 0f);
        _skillBadgeText.rectTransform.offsetMin = new Vector2(16f, 24f);
        _skillBadgeText.rectTransform.offsetMax = new Vector2(-16f, 54f);

        var hint = UiThemeHelper.CreateText("PauseHint", card, "[ESC] Pause", 13f, UiThemeHelper.SecondaryTextColor, TextAlignmentOptions.Left, FontStyles.Normal);
        hint.rectTransform.anchorMin = new Vector2(0f, 0f);
        hint.rectTransform.anchorMax = new Vector2(1f, 0f);
        hint.rectTransform.pivot = new Vector2(0.5f, 0f);
        hint.rectTransform.offsetMin = new Vector2(16f, 6f);
        hint.rectTransform.offsetMax = new Vector2(-16f, 24f);
    }

    private void BuildBottomRightSpeedometer()
    {
        var card = UiThemeHelper.CreatePanel("SpeedCard", _safeAreaRoot, UiThemeHelper.CardColor);
        card.anchorMin = new Vector2(1f, 0f);
        card.anchorMax = new Vector2(1f, 0f);
        card.pivot = new Vector2(1f, 0f);
        card.anchoredPosition = new Vector2(-28f, 24f);
        card.sizeDelta = new Vector2(250f, 108f);

        _speedValueText = UiThemeHelper.CreateText("SpeedValue", card, "0", 52f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Right, FontStyles.Bold);
        _speedValueText.rectTransform.anchorMin = new Vector2(0f, 1f);
        _speedValueText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _speedValueText.rectTransform.pivot = new Vector2(0.5f, 1f);
        _speedValueText.rectTransform.offsetMin = new Vector2(14f, -70f);
        _speedValueText.rectTransform.offsetMax = new Vector2(-82f, -10f);

        _speedUnitText = UiThemeHelper.CreateText("SpeedUnit", card, "KM/H", 18f, UiThemeHelper.AccentColor, TextAlignmentOptions.Left, FontStyles.Bold);
        _speedUnitText.rectTransform.anchorMin = new Vector2(1f, 1f);
        _speedUnitText.rectTransform.anchorMax = new Vector2(1f, 1f);
        _speedUnitText.rectTransform.pivot = new Vector2(1f, 1f);
        _speedUnitText.rectTransform.anchoredPosition = new Vector2(-14f, -38f);
        _speedUnitText.rectTransform.sizeDelta = new Vector2(62f, 26f);

        var track = UiThemeHelper.CreatePanel("SpeedBarTrack", card, UiThemeHelper.SliderTrackColor);
        track.anchorMin = new Vector2(0f, 0f);
        track.anchorMax = new Vector2(1f, 0f);
        track.pivot = new Vector2(0.5f, 0f);
        track.offsetMin = new Vector2(16f, 16f);
        track.offsetMax = new Vector2(-16f, 28f);

        var fill = UiThemeHelper.CreatePanel("SpeedBarFill", track, UiThemeHelper.AccentColor);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        _speedBarFillRect = fill;
    }

    private void Update()
    {
        if (Screen.safeArea != _lastSafeArea || Screen.width != _lastScreenSize.x || Screen.height != _lastScreenSize.y)
        {
            ApplySafeArea();
        }

        if (Time.unscaledTime >= _nextLookupTime)
        {
            ResolveReferences();
            _nextLookupTime = Time.unscaledTime + 0.5f;
        }

        UpdateRaceStats();
        UpdateSpeedAndSkill();
    }

    private void ResolveReferences()
    {
        if (_raceManager == null)
        {
            _raceManager = FindFirstObjectByType<RaceManager>();
        }

        if (_trackedTracker == null || !_trackingPlayer)
        {
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                _trackedTracker = player.GetComponent<CheckpointTracker>();
                _trackedRb = player.GetComponent<Rigidbody>();
                _trackedCar = player.GetComponent<CarController>();
                _trackingPlayer = true;
                return;
            }
        }

        if (_trackedTracker == null && _raceManager != null && _raceManager.Standings.Count > 0)
        {
            var leader = _raceManager.Standings[0].Tracker;
            if (leader != null)
            {
                _trackedTracker = leader;
                _trackedRb = leader.GetComponent<Rigidbody>();
                _trackedCar = leader.GetComponent<CarController>();
                _trackingPlayer = false;
            }
        }
    }

    private void UpdateRaceStats()
    {
        if (_raceManager == null) return;

        var standings = _raceManager.Standings;
        int totalCount = standings.Count;
        int rank = 1;
        float raceTime = 0f;
        int lap = 0;

        for (int i = 0; i < totalCount; i++)
        {
            var entry = standings[i];
            if (_trackedTracker != null && entry.Tracker == _trackedTracker)
            {
                rank = i + 1;
                raceTime = entry.Time;
                lap = entry.Lap;
                break;
            }
        }

        if (_trackedTracker == null && totalCount > 0)
        {
            raceTime = standings[0].Time;
            lap = standings[0].Lap;
        }

        if (_positionText != null) _positionText.text = FormatOrdinal(rank);
        if (_positionTotalText != null) _positionTotalText.text = $"/ {Mathf.Max(1, totalCount)}";
        if (_lapText != null) _lapText.text = $"LAP {lap + 1}";

        int totalCps = GameManager.Instance != null && GameManager.Instance.Checkpoints != null
            ? GameManager.Instance.Checkpoints.Count
            : 0;
        int currCp = _trackedTracker != null ? _trackedTracker.CurrentCheckpointIndex : 0;
        if (_checkpointText != null) _checkpointText.text = totalCps > 0 ? $"CP {currCp + 1} / {totalCps}" : "CP -";

        if (_timerText != null) _timerText.text = FormatTime(raceTime);

        for (int i = 0; i < _leaderboardRows.Count; i++)
        {
            var row = _leaderboardRows[i];
            if (i < totalCount)
            {
                var entry = standings[i];
                bool isTracked = _trackedTracker != null && entry.Tracker == _trackedTracker;

                row.Root.SetActive(true);
                row.Background.color = isTracked ? UiThemeHelper.HighlightRowColor : new Color(1f, 1f, 1f, 0.04f);
                row.RankText.text = $"#{i + 1}";
                row.NameText.text = isTracked && _trackingPlayer ? "YOU" : entry.DisplayName;
                row.LapText.text = $"L{entry.Lap + 1}";
                row.TimeText.text = FormatTime(entry.Time);
            }
            else
            {
                row.Root.SetActive(false);
            }
        }
    }

    private void UpdateSpeedAndSkill()
    {
        float speedMps = _trackedRb != null ? _trackedRb.linearVelocity.magnitude : 0f;
        bool useKmh = GameAudioSettings.SpeedUnitKmh;
        float displaySpeed = useKmh ? speedMps * 3.6f : speedMps * 2.23694f;

        if (_speedValueText != null) _speedValueText.text = Mathf.RoundToInt(displaySpeed).ToString();
        if (_speedUnitText != null) _speedUnitText.text = useKmh ? "KM/H" : "MPH";
        if (_speedBarFillRect != null)
        {
            _speedBarFillRect.anchorMax = new Vector2(Mathf.Clamp01(speedMps / MaxDisplaySpeedMps), 1f);
        }

        if (_skillBadgeText == null) return;

        if (_trackedCar != null && _trackedCar.IsLaserReady)
        {
            _skillBadgeText.text = "LASER READY";
            _skillBadgeText.color = new Color(0.35f, 0.85f, 1f, 1f);
        }
        else if (_trackedCar != null && _trackedCar.IsBombReady)
        {
            _skillBadgeText.text = "BOMB READY";
            _skillBadgeText.color = new Color(1f, 0.55f, 0.25f, 1f);
        }
        else if (_trackedCar != null && _trackedCar.IsOilReady)
        {
            _skillBadgeText.text = "OIL READY";
            _skillBadgeText.color = new Color(0.85f, 0.80f, 0.35f, 1f);
        }
        else
        {
            _skillBadgeText.text = "NONE";
            _skillBadgeText.color = UiThemeHelper.SecondaryTextColor;
        }
    }

    private static string FormatOrdinal(int rank)
    {
        int mod100 = rank % 100;
        if (mod100 >= 11 && mod100 <= 13) return $"{rank}th";
        return (rank % 10) switch
        {
            1 => $"{rank}st",
            2 => $"{rank}nd",
            3 => $"{rank}rd",
            _ => $"{rank}th"
        };
    }

    private static string FormatTime(float seconds)
    {
        if (seconds < 0f) seconds = 0f;
        int mins = Mathf.FloorToInt(seconds / 60f);
        float secs = seconds % 60f;
        return $"{mins:00}:{secs:00.00}";
    }
}
