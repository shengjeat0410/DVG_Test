using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("Pause UI")]
    public GameObject pausePanel;
    public GameObject settingsPanel;
    [SerializeField] private GameObject[] gameplayHud;
    private bool[] previousHudStates;

    [Header("Pause Key")]
    public KeyCode pauseKey = KeyCode.Alpha1;

    [Header("Scene")]
    public string mainMenuScene = "MainMenu";

    [Header("Gameplay Scripts")]
    public PlayerMovement playerMovement;
    public FreeLookCamera freeLookCamera;
    public ObjectPickup objectPickup;
    public FlashlightToggle flashlightToggle;

    [Header("Button Sound Delay")]
    public float transitionDelay = 0.25f;

    public bool IsPaused { get; private set; }

    private bool isTransitioning = false;
    private MonoBehaviour[] gameplayScripts;
    private bool[] previousScriptStates;

    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private float previousTimeScale = 1f;

    private void Start()
    {
        gameplayScripts = new MonoBehaviour[]
        {
            playerMovement,
            freeLookCamera,
            objectPickup,
            flashlightToggle
        };

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);

        IsPaused = false;
    }

    private void Update()
    {
        if (isTransitioning)
            return;

        if (Input.GetKeyDown(pauseKey))
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsPaused || isTransitioning || Time.timeScale == 0f)
            return;

        IsPaused = true;

        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        previousScriptStates =
            new bool[gameplayScripts.Length];

        for (int i = 0; i < gameplayScripts.Length; i++)
        {
            if (gameplayScripts[i] != null)
            {
                previousScriptStates[i] =
                    gameplayScripts[i].enabled;

                gameplayScripts[i].enabled = false;
            }
        }

        if (gameplayHud != null)
        {
            previousHudStates = new bool[gameplayHud.Length];
            for (int i = 0; i < gameplayHud.Length; i++)
            {
                if (gameplayHud[i] == null) continue;
                previousHudStates[i] = gameplayHud[i].activeSelf;
                gameplayHud[i].SetActive(false);
            }
        }

        Time.timeScale = 0f;

        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ResumeGame()
    {
        if (!IsPaused || isTransitioning)
            return;

        IsPaused = false;

        PlayerPrefs.Save();

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);

        if (previousHudStates != null)
        {
            for (int i = 0; i < gameplayHud.Length; i++)
                if (gameplayHud[i] != null)
                    gameplayHud[i].SetActive(previousHudStates[i]);
            previousHudStates = null;
        }

        Time.timeScale = previousTimeScale;

        for (int i = 0; i < gameplayScripts.Length; i++)
        {
            if (gameplayScripts[i] != null)
            {
                gameplayScripts[i].enabled =
                    previousScriptStates[i];
            }
        }

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    public void OpenSettings()
    {
        if (!IsPaused || isTransitioning)
            return;

        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (!IsPaused || isTransitioning)
            return;

        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);

        PlayerPrefs.Save();
    }

    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        LoadScene(mainMenuScene);
    }

    private void LoadScene(string sceneName)
    {
        if (isTransitioning)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning(
                "Scene is not available: " + sceneName
            );

            return;
        }

        isTransitioning = true;

        PlayerPrefs.Save();

        StartCoroutine(LoadSceneWithDelay(sceneName));
    }

    private IEnumerator LoadSceneWithDelay(string sceneName)
    {
        // Wait even when the game is paused
        yield return new WaitForSecondsRealtime(
            transitionDelay
        );

        Time.timeScale = 1f;
        IsPaused = false;

        SceneManager.LoadScene(sceneName);
    }

    private void OnDestroy()
    {
        if (IsPaused)
            Time.timeScale = previousTimeScale;
    }
}