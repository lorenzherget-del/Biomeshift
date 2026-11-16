using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class MenuManager : MonoBehaviour
{
    public static bool IsMenuOpen { get; private set; } = false;

    [Header("Mode")]
    [SerializeField] private bool isMainMenuScene = false;
    [SerializeField] private string gameplaySceneName = "Forest";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("UI Panels")]
    [SerializeField] private GameObject mainPanel;       
    [SerializeField] private GameObject modeSelectPanel; 
    [SerializeField] private GameObject settingsPanel;   

    [Header("Settings Controls")]
    [SerializeField] private Slider sensitivitySlider;
    [SerializeField] private TMP_Text sensitivityValueText;
    [SerializeField] private float minSensitivity = 0.5f;
    [SerializeField] private float maxSensitivity = 12.0f;

    private bool isPaused = false;

    private void Start()
    {
        SetupSensitivitySlider();

        if (isMainMenuScene)
        {
            IsMenuOpen = true;
            isPaused = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ShowMainPanel();
        }
        else
        {
            ResumeGame();
        }
    }

    private void SetupSensitivitySlider()
    {
        if (sensitivitySlider == null) return;

        sensitivitySlider.wholeNumbers = true;
        sensitivitySlider.minValue = Mathf.RoundToInt(minSensitivity * 2f);
        sensitivitySlider.maxValue = Mathf.RoundToInt(maxSensitivity * 2f);

        float savedSens = Mathf.Clamp(GameSettings.MouseSensitivity, minSensitivity, maxSensitivity);
        sensitivitySlider.SetValueWithoutNotify(Mathf.RoundToInt(savedSens * 2f));
        UpdateSensitivityLabel(savedSens);

        sensitivitySlider.onValueChanged.RemoveAllListeners();
        sensitivitySlider.onValueChanged.AddListener(OnSensitivityStepChanged);
    }

    private void Update()
    {
        if (isMainMenuScene) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel != null && settingsPanel.activeSelf)
            {
                ShowMainPanel();
            }
            else if (isPaused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    
    public void StartNormalMode()
    {
        GameSettings.IsHardcoreMode = false;
        IsMenuOpen = false;
        isPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void StartHardcoreMode()
    {
        GameSettings.IsHardcoreMode = true;
        IsMenuOpen = false;
        isPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    
    public void PauseGame()
    {
        isPaused = true;
        IsMenuOpen = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetPauseState(true);
        }

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowMainPanel();
    }

    public void ResumeGame()
    {
        isPaused = false;
        IsMenuOpen = false;

        if (mainPanel != null) mainPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (modeSelectPanel != null) modeSelectPanel.SetActive(false);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetPauseState(false);
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    public void RestartLevel()
    {
        ResumeGame();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetCheckpointProgress();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void LoadMainMenu()
    {
        isPaused = false;
        IsMenuOpen = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetPauseState(false);
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    
    public void ShowMainPanel()
    {
        if (mainPanel != null) mainPanel.SetActive(true);
        if (modeSelectPanel != null) modeSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ShowModeSelect()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (modeSelectPanel != null) modeSelectPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void ShowSettings()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (modeSelectPanel != null) modeSelectPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    
    private void OnSensitivityStepChanged(float stepValue)
    {
        float actualSens = stepValue * 0.5f;
        GameSettings.MouseSensitivity = actualSens;
        UpdateSensitivityLabel(actualSens);
    }

    private void UpdateSensitivityLabel(float value)
    {
        if (sensitivityValueText != null)
        {
            sensitivityValueText.text = value.ToString("0.0");
        }
    }
}