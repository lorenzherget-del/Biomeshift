using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayableDirector))]
public class CutsceneEndToMenu : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private bool loadAutomaticallyOnStop = true;

    private PlayableDirector director;
    private bool isLoading = false;
    private bool isQuitting = false;

    private void Awake()
    {
        director = GetComponent<PlayableDirector>();
    }

    private void OnEnable()
    {
        if (director != null)
            director.stopped += OnCutsceneStopped;
    }

    private void OnDisable()
    {
        if (director != null)
            director.stopped -= OnCutsceneStopped;
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnCutsceneStopped(PlayableDirector stoppedDirector)
    {
        if (loadAutomaticallyOnStop && !isQuitting && stoppedDirector == director)
        {
            LoadMainMenu();
        }
    }

    public void LoadMainMenu()
    {
        if (isLoading) return;
        isLoading = true;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Debug.LogError($"Szene '{mainMenuSceneName}' ist noch nicht in den Build Profiles (Scene List) eingetragen!");
            isLoading = false;
        }
    }
}
