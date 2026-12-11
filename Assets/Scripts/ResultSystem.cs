using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class ResultSystem : MonoBehaviour
{
    public enum StarType { None = 0, Gold = 1, Diamond = 2 }

    [Header("References")]
    public TimerSystem timerSystem;
    public GameObject timerCanvas;
    public GameObject resultPanel;

    [Header("Result UI")]
    public TMP_Text titleText;
    public Image starImage;
    public TMP_Text gradeText;
    public TMP_Text descriptionText;
    public TMP_Text remainingTimeText;
    [SerializeField] private TMP_Text gemCountText;
    [SerializeField] private CourtyardGemHunt gemHunt;

    [Header("Star Sprites")]
    public Sprite goldStarSprite;
    public Sprite diamondStarSprite;
    public Sprite failedStarSprite;

    [Header("Star Image Size")]
    public Vector2 starImageSize = new Vector2(100f, 112f);

    [Header("Personal Best UI")]
    public GameObject newPersonalBestText;

    [Header("Continue UI")]
    public GameObject continueText;
    public GameObject restartButton;
    public GameObject mainMenuButton;
    public float continueDelay = 1.5f;

    [Header("Grade Sounds")]
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup gradeSfxMixer;
    [SerializeField] private AudioClip aPlusSound;
    [SerializeField] private AudioClip passSound;
    [SerializeField] private AudioClip failedSound;

    [Header("Grade Music")]
    [SerializeField] private AudioSource gameplayBgm;
    [SerializeField] private UnityEngine.Audio.AudioMixerGroup resultBgmMixer;
    [SerializeField] private AudioClip aPlusMusic;
    [SerializeField] private AudioClip passMusic;
    [SerializeField] private AudioClip failedMusic;
    private AudioSource resultMusicSource;
    private AudioSource gradeSoundSource;

    [Header("Result Colors")]
    public Color goldColor =
        new Color32(232, 205, 133, 255);

    public Color diamondColor =
        new Color32(180, 230, 255, 255);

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
    private bool fading;
    private float fadeOpacity;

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

        // Hide Personal Best notification by default.
        if (newPersonalBestText != null)
            newPersonalBestText.SetActive(false);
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

    public void CompleteLevelWithFade()
    {
        if (!gameEnded && !fading)
            StartCoroutine(FadeToResult());
    }

    private IEnumerator FadeToResult()
    {
        if (timerSystem != null &&
            timerSystem.RemainingTime <= 0f)
        {
            FailLevel();
            yield break;
        }

        fading = true;

        if (timerSystem != null)
            timerSystem.StopTimer();

        Time.timeScale = 0f;

        yield return FadeBlack(0f, 1f, 0.65f);

        CompleteLevel();

        yield return FadeBlack(1f, 0f, 0.65f);

        fading = false;
    }

    private IEnumerator FadeBlack(
        float start,
        float end,
        float duration)
    {
        fadeOpacity = start;

        for (float elapsed = 0f;
             elapsed < duration;
             elapsed += Time.unscaledDeltaTime)
        {
            fadeOpacity = Mathf.Lerp(
                start,
                end,
                Mathf.SmoothStep(
                    0f,
                    1f,
                    elapsed / duration
                )
            );

            yield return null;
        }

        fadeOpacity = end;
    }

    private void OnGUI()
    {
        if (fadeOpacity <= 0f ||
            Event.current.type != EventType.Repaint)
            return;

        Color previous = GUI.color;
        int previousDepth = GUI.depth;

        GUI.depth = -1000;

        GUI.color = new Color(
            0f, 0f, 0f, fadeOpacity
        );

        GUI.DrawTexture(
            new Rect(
                0f,
                0f,
                Screen.width,
                Screen.height
            ),
            Texture2D.whiteTexture
        );

        GUI.color = previous;
        GUI.depth = previousDepth;
    }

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

        StarType star;
        string title, description;
        Color resultColor;

        if (gemHunt != null && gemHunt.TotalCount > 0 &&
            gemHunt.CollectedCount >= gemHunt.TotalCount)
        {
            star = StarType.Diamond;
            title = "LEVEL COMPLETE";
            description = "Every gem collected!";
            resultColor = diamondColor;
        }
        else
        {
            star = StarType.Gold;
            title = "LEVEL COMPLETE";
            description = "Paper delivered!";
            resultColor = goldColor;
        }

        ShowResult(title, star, description, resultColor);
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
            StarType.None,
            "Uh-oh... Mom's home!",
            failedColor
        );
    }

    // ============================
    // SHOW RESULT SCREEN
    // ============================

    private void PlayGradeAudio(StarType star)
    {
        if (gameplayBgm != null)
            gameplayBgm.Pause();

        AudioClip cue = star switch
        {
            StarType.Diamond => aPlusSound,
            StarType.Gold => passSound,
            StarType.None => failedSound,
            _ => null
        };

        AudioClip music = star switch
        {
            StarType.Diamond => aPlusMusic,
            StarType.Gold => passMusic,
            StarType.None => failedMusic,
            _ => null
        };

        double startTime = AudioSettings.dspTime + 0.1;
        if (cue != null)
        {
            gradeSoundSource = gameObject.AddComponent<AudioSource>();
            gradeSoundSource.playOnAwake = false;
            gradeSoundSource.outputAudioMixerGroup = gradeSfxMixer;
            gradeSoundSource.clip = cue;
            gradeSoundSource.PlayScheduled(startTime);
            startTime += (double)cue.samples / cue.frequency;
        }

        if (music == null)
            return;

        resultMusicSource = gameObject.AddComponent<AudioSource>();
        resultMusicSource.playOnAwake = false;
        resultMusicSource.outputAudioMixerGroup = resultBgmMixer;
        resultMusicSource.clip = music;
        resultMusicSource.loop = true;
        resultMusicSource.volume = 0.3f;
        resultMusicSource.PlayScheduled(startTime);
    }

    private static string StarToIcon(StarType star)
    {
        return star switch
        {
            StarType.Diamond => "◆",
            StarType.Gold => "★",
            _ => "—"
        };
    }

    private static string StarToDescription(StarType star)
    {
        return star switch
        {
            StarType.Diamond => "Every gem collected!",
            StarType.Gold => "Paper delivered!",
            _ => "Uh-oh... Mom's home!"
        };
    }

    void ShowResult(
        string title,
        StarType star,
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

        // ============================
        // SAVE PERSONAL BEST
        // ============================

        bool newRecord = false;

        if (levelSucceeded)
        {
            int collectedGems = gemHunt != null
                ? gemHunt.CollectedCount
                : -1;

            int recordTime = timerSystem != null
                ? totalSeconds
                : -1;

            newRecord = PersonalBestManager.SaveResult(
                star,
                collectedGems,
                recordTime
            );
        }

        // ============================
        // PERSONAL BEST NOTIFICATION
        // ============================

        if (newPersonalBestText != null)
        {
            newPersonalBestText.SetActive(newRecord);
        }

        // ============================
        // UPDATE RESULT UI
        // ============================

        if (titleText != null)
            titleText.text = title;

        // Star display: prefer Image with sprites, fallback to TMP_Text with Unicode
        if (starImage != null)
        {
            Sprite starSprite = star switch
            {
                StarType.Diamond => diamondStarSprite,
                StarType.Gold => goldStarSprite,
                StarType.None => failedStarSprite,
                _ => null
            };

            if (starSprite != null)
            {
                starImage.sprite = starSprite;
                starImage.color = Color.white;
                starImage.enabled = true;
                starImage.rectTransform.sizeDelta = starImageSize;
            }
            else
            {
                starImage.enabled = false;
            }
        }

        if (gradeText != null)
        {
            // Fallback text display (shown if no starImage or no sprites assigned)
            bool showFallback = starImage == null ||
                               (star == StarType.Diamond && diamondStarSprite == null) ||
                               (star == StarType.Gold && goldStarSprite == null) ||
                               (star == StarType.None && failedStarSprite == null);

            gradeText.gameObject.SetActive(showFallback);
            if (showFallback)
            {
                gradeText.text = StarToIcon(star);
                gradeText.color = resultColor;
            }
        }

        // Particles: search from starImage (primary) or gradeText (fallback)
        var particles =
            (starImage ? starImage.transform : gradeText?.transform)?.GetComponentInChildren<GradeParticles>(true);

        if (particles != null)
        {
            particles.SetStarType(star);
            particles.gameObject.SetActive(star != StarType.None);
        }

        if (descriptionText != null)
        {
            descriptionText.text = description;
            descriptionText.color = resultColor;
        }

        if (remainingTimeText != null)
        {
            remainingTimeText.text =
                $"Time left  {minutes:00}:{seconds:00}";
        }

        if (gemCountText != null)
        {
            gemCountText.gameObject.SetActive(
                gemHunt != null
            );

            if (gemHunt != null)
            {
                gemCountText.text =
                    $"Gems collected  {gemHunt.CollectedCount} / {gemHunt.TotalCount}";
            }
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

        PlayGradeAudio(star);
        Debug.Log("Level Result: " + star);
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

        if (gradeSoundSource != null)
            gradeSoundSource.Stop();
        if (resultMusicSource != null)
            resultMusicSource.Stop();

        SceneManager.LoadScene(sceneName);
    }
}