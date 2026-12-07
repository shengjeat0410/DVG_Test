
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultSystem : MonoBehaviour
{
    [Header("References")]
    public TimerSystem timerSystem;
    public GameObject timerCanvas;
    public GameObject resultPanel;

    [Header("Result UI")]
    public TMP_Text titleText;
    public TMP_Text gradeText;
    public TMP_Text descriptionText;
    public TMP_Text remainingTimeText;

    [Header("Continue UI")]
    public GameObject continueText;
    public GameObject restartButton;
    public GameObject mainMenuButton;
    public float continueDelay = 1.5f;

    [Header("Result Colors")]
    public Color aPlusColor =
        new Color32(232, 205, 133, 255);

    public Color passColor =
        new Color32(148, 211, 174, 255);

    public Color failedColor =
        new Color32(233, 139, 139, 255);

    [Header("Disable On Result")]
    public MonoBehaviour[] scriptsToDisable;

    [Header("Scene Settings")]
    public string mainMenuScene = "MainMenu";
    public string endingScene = "EndingCutscene";

    [Header("Runtime Debug")]
    [SerializeField] private bool specialItemCollected;
    [SerializeField] private bool gameEnded;
    [SerializeField] private bool levelSucceeded;
    [SerializeField] private bool waitingForContinue;

    private float resultElapsedTime;
    private bool isLoadingScene;

    public bool GameEnded => gameEnded;

    void Awake()
    {
        gameEnded = false;
        specialItemCollected = false;
        levelSucceeded = false;
        waitingForContinue = false;
        isLoadingScene = false;

        if (resultPanel != null)
            resultPanel.SetActive(false);
    }

    void Update()
    {
        if (!gameEnded ||
            !waitingForContinue ||
            isLoadingScene)
            return;

        resultElapsedTime += Time.unscaledDeltaTime;

        if (resultElapsedTime < continueDelay)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            ContinueResult();
        }
    }

    // ============================
    // SPECIAL ITEM COLLECTION
    // ============================

    public void CollectSpecialItem()
    {
        if (gameEnded)
            return;

        specialItemCollected = true;

        Debug.Log("Special Item Collected!");
    }

    // ============================
    // LEVEL COMPLETE
    // ============================

    public void CompleteLevel()
    {
        if (gameEnded)
            return;

        if (timerSystem != null &&
            timerSystem.RemainingTime <= 0f)
        {
            FailLevel();
            return;
        }

        levelSucceeded = true;

        if (specialItemCollected)
        {
            ShowResult(
                "LEVEL COMPLETE",
                "A+",
                "Special Item Collected!",
                aPlusColor
            );
        }
        else
        {
            ShowResult(
                "LEVEL COMPLETE",
                "PASS",
                "Successfully Completed!",
                passColor
            );
        }
    }

    // ============================
    // LEVEL FAILED
    // ============================

    public void FailLevel()
    {
        if (gameEnded)
            return;

        levelSucceeded = false;

        ShowResult(
            "TIME'S UP",
            "FAILED",
            "Better Luck Next Time!",
            failedColor
        );
    }

    // ============================
    // SHOW RESULT SCREEN
    // ============================

    void ShowResult(
        string title,
        string grade,
        string description,
        Color resultColor)
    {
        if (gameEnded)
            return;

        gameEnded = true;

        float remaining = 0f;

        if (timerSystem != null)
        {
            remaining = timerSystem.RemainingTime;
            timerSystem.StopTimer();
        }

        int totalSeconds =
            Mathf.CeilToInt(Mathf.Max(0f, remaining));

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        // Update result UI.

        if (titleText != null)
            titleText.text = title;

        if (gradeText != null)
        {
            gradeText.text = grade;
            gradeText.color = resultColor;
        }

        if (descriptionText != null)
        {
            descriptionText.text = description;
            descriptionText.color = resultColor;
        }

        if (remainingTimeText != null)
        {
            remainingTimeText.text =
                $"Time Remaining: {minutes:00}:{seconds:00}";
        }

        // Hide gameplay timer.

        if (timerCanvas != null)
            timerCanvas.SetActive(false);

        // Disable player controls.

        if (scriptsToDisable != null)
        {
            foreach (MonoBehaviour script in scriptsToDisable)
            {
                if (script != null && script != this)
                    script.enabled = false;
            }
        }

        // Always show both buttons.

        if (restartButton != null)
            restartButton.SetActive(true);

        if (mainMenuButton != null)
            mainMenuButton.SetActive(true);

        // Only successful results can continue.

        if (continueText != null)
            continueText.SetActive(levelSucceeded);

        resultElapsedTime = 0f;
        waitingForContinue = levelSucceeded;

        // Show result panel.

        if (resultPanel != null)
            resultPanel.SetActive(true);

        // Pause the game.

        Time.timeScale = 0f;

        // Unlock and display cursor.

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log("Level Result: " + grade);
    }

    // ============================
    // CONTINUE TO ENDING
    // ============================

    public void ContinueResult()
    {
        if (!gameEnded ||
            !waitingForContinue ||
            !levelSucceeded ||
            isLoadingScene)
            return;

        if (resultElapsedTime < continueDelay)
            return;

        LoadScene(endingScene);
    }

    // ============================
    // RESTART LEVEL
    // ============================

    public void RestartLevel()
    {
        LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    // ============================
    // RETURN TO MAIN MENU
    // ============================

    public void ReturnToMainMenu()
    {
        LoadScene(mainMenuScene);
    }

    // ============================
    // SCENE LOADING
    // ============================

    void LoadScene(string sceneName)
    {
        if (isLoadingScene)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "Scene is not available: " + sceneName
            );

            return;
        }

        isLoadingScene = true;
        waitingForContinue = false;

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }
}
