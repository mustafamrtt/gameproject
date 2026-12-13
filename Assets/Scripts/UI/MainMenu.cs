using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _modelDropdown;
    [SerializeField] private TMP_Dropdown _modeDropdown;

    private void Awake()
    {
        if (_modelDropdown == null)
        {
            Transform modelTransform = transform.Find("ModelDropdown");
            if (modelTransform != null)
            {
                _modelDropdown = modelTransform.GetComponent<TMP_Dropdown>();
            }
        }

        if (_modeDropdown == null)
        {
            Transform modeTransform = transform.Find("ModeDropdown");
            if (modeTransform != null)
            {
                _modeDropdown = modeTransform.GetComponent<TMP_Dropdown>();
            }
        }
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

        SceneManager.LoadScene("test_track");
    }

    public void ExitGame()
    {
        Debug.Log("Quitting Game");

        Application.Quit();
    }
}

