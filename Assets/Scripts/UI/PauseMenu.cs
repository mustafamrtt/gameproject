using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [SerializeField] private string _mainMenuSceneName = "MainMenu";

    private Canvas _canvas;
    private GameObject _pauseRoot;
    private GameObject _menuCard;
    private SettingsPanelUI _settingsPanel;

    private void Awake()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        UiThemeHelper.EnsureEventSystem();
        BuildUI();
    }

    private void BuildUI()
    {
        _canvas = UiThemeHelper.CreateOverlayCanvas("PauseMenuCanvas", 200);
        _canvas.transform.SetParent(transform, false);

        var backdrop = UiThemeHelper.CreatePanel("PauseBackdrop", _canvas.transform, UiThemeHelper.BackdropColor);
        UiThemeHelper.StretchFull(backdrop);
        _pauseRoot = backdrop.gameObject;

        var card = UiThemeHelper.CreatePanel("PauseCard", backdrop, UiThemeHelper.PanelColor);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = new Vector2(440f, 470f);
        _menuCard = card.gameObject;

        var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 34, 34);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = UiThemeHelper.CreateText("Title", card, "PAUSED", 38f, UiThemeHelper.PrimaryTextColor, TextAlignmentOptions.Center, FontStyles.Bold);
        var titleLe = title.gameObject.AddComponent<LayoutElement>();
        titleLe.preferredHeight = 48f;

        var accentLine = UiThemeHelper.CreatePanel("AccentLine", card, UiThemeHelper.AccentColor);
        var lineLe = accentLine.gameObject.AddComponent<LayoutElement>();
        lineLe.preferredHeight = 3f;

        var resumeBtn = UiThemeHelper.CreateMenuButton("ResumeButton", card, "Resume", 340f, 52f, true);
        resumeBtn.onClick.AddListener(ResumeGame);

        var restartBtn = UiThemeHelper.CreateMenuButton("RestartButton", card, "Restart Race", 340f, 52f, false);
        restartBtn.onClick.AddListener(RestartRace);

        var settingsBtn = UiThemeHelper.CreateMenuButton("SettingsButton", card, "Settings", 340f, 52f, false);
        settingsBtn.onClick.AddListener(OpenSettings);

        var mainMenuBtn = UiThemeHelper.CreateMenuButton("MainMenuButton", card, "Main Menu", 340f, 52f, false);
        mainMenuBtn.onClick.AddListener(ReturnToMainMenu);

        var quitBtn = UiThemeHelper.CreateMenuButton("QuitButton", card, "Quit", 340f, 52f, false);
        quitBtn.onClick.AddListener(QuitGame);

        _settingsPanel = SettingsPanelUI.Create(_canvas.transform, () =>
        {
            if (_menuCard != null) _menuCard.SetActive(true);
        });

        _pauseRoot.SetActive(false);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (_settingsPanel != null && _settingsPanel.IsOpen)
            {
                _settingsPanel.Close();
            }
            else if (IsPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (_pauseRoot != null) _pauseRoot.SetActive(true);
        if (_menuCard != null) _menuCard.SetActive(true);
    }

    public void ResumeGame()
    {
        if (_settingsPanel != null && _settingsPanel.IsOpen)
        {
            _settingsPanel.Close();
        }

        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (_pauseRoot != null) _pauseRoot.SetActive(false);
    }

    public void OpenSettings()
    {
        if (_menuCard != null) _menuCard.SetActive(false);
        _settingsPanel?.Open();
    }

    public void RestartRace()
    {
        ResumeGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        ResumeGame();

        var launcher = FindFirstObjectByType<PythonServerLauncher>();
        if (launcher != null)
        {
            launcher.StopServer();
        }

        SceneManager.LoadScene(_mainMenuSceneName);
    }

    public void QuitGame()
    {
        ResumeGame();
        Debug.Log("Quitting Game");
        Application.Quit();
    }

    private void OnDestroy()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
