
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using UnityEngine.Video;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    [Header("Game Scene")]
    public string gameSceneName = "CompleteLevel";

    [Header("Main Menu UI")]
    public Button continueButton;

    [Header("Settings UI")]
    public GameObject settingsPanel;
    public Slider volumeSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;
    public Slider sensitivitySlider;

    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Volume Curve")]
    public float volumeExponent = 2f;

    [Header("Button Sound Delay")]
    public float transitionDelay = 0.25f;

    [SerializeField] private VideoClip introClip;
    [SerializeField] private TextMeshProUGUI openingDialogueTemplate;
    private const string IntroWatchedKey = "IntroCutsceneWatched";
    [SerializeField] private GameObject resetDialog;
    [SerializeField] private Button resetProgressButton;
    [SerializeField] private Button confirmResetButton;
    [SerializeField] private Button cancelResetButton;
    private RawImage resetBlur;
    private RenderTexture resetBlurTexture;
    private readonly System.Collections.Generic.List<GameObject> hiddenSettingsButtons = new();
    private Coroutine resetCapture;

    private const string SaveKey = "SavedScene";
    private bool isTransitioning = false;

    private void Start()
    {
        // Avoid applying master volume twice.
        AudioListener.volume = 1f;

        // Load saved settings.
        float volume = PlayerPrefs.GetFloat(
            "MasterVolume", 1f);

        float bgm = PlayerPrefs.GetFloat(
            "BGMVolume", 1f);

        float sfx = PlayerPrefs.GetFloat(
            "SFXVolume", 1f);

        float sensitivity = PlayerPrefs.GetFloat(
            "MouseSensitivity", 1f);

        // Apply saved Audio Mixer settings.
        ApplyMixerVolume("Master", volume);
        ApplyMixerVolume("BGM", bgm);
        ApplyMixerVolume("SFX", sfx);

        // Update sliders.
        volumeSlider.SetValueWithoutNotify(volume);
        bgmSlider.SetValueWithoutNotify(bgm);
        sfxSlider.SetValueWithoutNotify(sfx);
        sensitivitySlider.SetValueWithoutNotify(sensitivity);

        // Connect sliders.
        volumeSlider.onValueChanged.AddListener(SetVolume);
        bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

        // Hide Settings Panel.
        settingsPanel.SetActive(false);

        // Check saved game.
        string savedScene =
            PlayerPrefs.GetString(SaveKey, "");

        if (continueButton != null)
            continueButton.interactable =
            !string.IsNullOrEmpty(savedScene) &&
            Application.CanStreamedLevelBeLoaded(savedScene);

        if (resetDialog == null)
            CreateResetControls();

        resetBlur = resetDialog.GetComponentInChildren<RawImage>(true);
        resetProgressButton.onClick.AddListener(OpenResetDialog);
        confirmResetButton.onClick.AddListener(ConfirmReset);
        cancelResetButton.onClick.AddListener(CloseResetDialog);

        // Show cursor in Main Menu.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Convert slider value into a volume curve.
    private float ConvertVolume(float value)
    {
        return Mathf.Pow(
            Mathf.Clamp01(value),
            Mathf.Max(0.1f, volumeExponent)
        );
    }

    // Apply volume to an exposed Audio Mixer parameter.
    private void ApplyMixerVolume(
        string parameter,
        float value)
    {
        if (audioMixer == null)
            return;

        float linearVolume = ConvertVolume(value);

        float decibels = linearVolume <= 0.0001f
            ? -80f
            : Mathf.Clamp(
                20f * Mathf.Log10(linearVolume),
                -80f,
                0f
            );

        if (!audioMixer.SetFloat(parameter, decibels))
        {
            Debug.LogWarning(
                "Audio Mixer parameter not found: " +
                parameter
            );
        }
    }

    public void NewGame()
    {
        if (isTransitioning)
            return;

        if (!Application.CanStreamedLevelBeLoaded(
            gameSceneName))
        {
            Debug.LogWarning(
                "Game scene is not available!");
            return;
        }

        // Create or overwrite saved progress.
        PlayerPrefs.SetString(SaveKey, gameSceneName);
        PlayerPrefs.Save();

        StartCoroutine(
            LoadSceneWithDelay(gameSceneName, isNewGame: true)
        );
    }

    public void ContinueGame()
    {
        if (isTransitioning)
            return;

        string savedScene =
            PlayerPrefs.GetString(SaveKey, "");

        if (string.IsNullOrEmpty(savedScene) ||
            !Application.CanStreamedLevelBeLoaded(savedScene))
        {
            Debug.LogWarning(
                "No valid saved game found!");
            return;
        }

        StartCoroutine(
            LoadSceneWithDelay(savedScene)
        );
    }

    private IEnumerator LoadSceneWithDelay(
        string sceneName, bool isNewGame = false)
    {
        isTransitioning = true;

        yield return new WaitForSecondsRealtime(
            transitionDelay);

        if (isNewGame)
        {
            if (PlayerPrefs.GetInt(IntroWatchedKey, 0) == 0)
                yield return PlayIntro();
            else
                TutorialManager.MarkTutorialSeen();

            IntroGameplayTransition.Begin(sceneName, openingDialogueTemplate);
            yield break;
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }

#if UNITY_EDITOR
    [ContextMenu("Build Opening Dialogue in Scene")]
    private void BuildOpeningDialogueInScene()
    {
        if (Application.isPlaying || openingDialogueTemplate != null || settingsPanel == null)
            return;

        var canvas = settingsPanel.GetComponentInParent<Canvas>(true);
        if (canvas == null)
            return;

        UnityEditor.Undo.RecordObject(this, "Build Opening Dialogue");
        openingDialogueTemplate = IntroGameplayTransition.CreateDefaultLabel(canvas.transform);
        openingDialogueTemplate.gameObject.SetActive(false);
        UnityEditor.Undo.RegisterCreatedObjectUndo(openingDialogueTemplate.gameObject, "Build Opening Dialogue");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif

    private IEnumerator PlayIntro()
    {
        if (introClip == null)
            introClip = Resources.Load<VideoClip>("IntroWithAudio");

        if (introClip == null)
        {
            Debug.LogWarning("Intro video is missing.");
            yield break;
        }

        var overlay = new GameObject("Intro Cutscene", typeof(Canvas), typeof(GraphicRaycaster),
            typeof(CanvasGroup), typeof(VideoPlayer), typeof(AudioSource));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var group = overlay.GetComponent<CanvasGroup>();
        group.alpha = 0;
        var background = AddImage(overlay.transform, "Black Background", Color.black);
        var videoObject = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        videoObject.transform.SetParent(background.transform, false);
        var screen = videoObject.GetComponent<RawImage>();
        screen.enabled = false;
        var aspect = videoObject.GetComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = (float)introClip.width / Mathf.Max(1f, introClip.height);

        var audio = overlay.GetComponent<AudioSource>();
        audio.playOnAwake = false;
        if (sfxSource != null)
            audio.outputAudioMixerGroup = sfxSource.outputAudioMixerGroup;

        var player = overlay.GetComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.clip = introClip;
        player.renderMode = VideoRenderMode.APIOnly;
        player.audioOutputMode = VideoAudioOutputMode.AudioSource;
        if (introClip.audioTrackCount > 0)
        {
            player.controlledAudioTrackCount = 1;
            player.EnableAudioTrack(0, true);
            player.SetTargetAudioSource(0, audio);
        }

        bool finished = false;
        bool failed = false;

        player.loopPointReached += _ => finished = true;
        player.errorReceived += (_, message) =>
        {
            failed = true;
            Debug.LogWarning("Intro playback failed: " + message);
        };

        player.Prepare();
        float deadline = Time.realtimeSinceStartup + 15f;
        while (!player.isPrepared && !failed && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (!player.isPrepared || failed)
        {
            Destroy(overlay);
            yield break;
        }

        bool wasMuted = bgmSource != null && bgmSource.mute;
        if (bgmSource != null)
            bgmSource.mute = true;

        player.Play();
        float start = Time.realtimeSinceStartup;
        float playbackDeadline = start + (float)introClip.length + 15f;
        while (!finished && !failed && Time.realtimeSinceStartup < playbackDeadline)
        {
            screen.texture = player.texture;
            screen.enabled = screen.texture != null;
            group.alpha = Mathf.Clamp01((Time.realtimeSinceStartup - start) / 0.6f);
            yield return null;
        }

        if (finished && !failed)
        {
            var fade = AddImage(overlay.transform, "Fade to Black", Color.clear);
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0, 0, 0, t / 0.6f);
                yield return null;
            }
            fade.color = Color.black;
            PlayerPrefs.SetInt(IntroWatchedKey, 1);
            PlayerPrefs.Save();
            yield return null;
        }

        if (bgmSource != null)
            bgmSource.mute = wasMuted;
        Destroy(overlay);
    }

    private void CreateResetControls()
    {
        resetProgressButton = AddMenuButton(settingsPanel.transform, "Reset Progress", new Vector2(0.82f, 0.15f));

        var backdrop = AddImage(settingsPanel.transform, "Reset Confirmation", new Color(0, 0, 0, 0.45f));
        resetDialog = backdrop.gameObject;

        var blur = new GameObject("Blurred Background", typeof(RectTransform), typeof(RawImage));
        blur.transform.SetParent(backdrop.transform, false);
        resetBlur = blur.GetComponent<RawImage>();
        resetBlur.raycastTarget = false;
        resetBlur.color = new Color(0.72f, 0.72f, 0.72f);
        resetBlur.rectTransform.anchorMin = Vector2.zero;
        resetBlur.rectTransform.anchorMax = Vector2.one;
        resetBlur.rectTransform.offsetMin = resetBlur.rectTransform.offsetMax = Vector2.zero;

        var panel = AddImage(backdrop.transform, "Confirmation Panel", new Color(0.10f, 0.16f, 0.26f));
        var panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.2f, 0.30f);
        panelRect.anchorMax = new Vector2(0.8f, 0.70f);

        var message = new GameObject("Message", typeof(RectTransform), typeof(TextMeshProUGUI));
        message.transform.SetParent(panelRect, false);
        var label = message.GetComponent<TextMeshProUGUI>();
        label.text = "Reset the intro and clear your personal best?";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 30;
        label.raycastTarget = false;
        RectTransform messageRect = label.rectTransform;
        messageRect.anchorMin = new Vector2(0.08f, 0.43f);
        messageRect.anchorMax = new Vector2(0.92f, 0.92f);
        messageRect.offsetMin = messageRect.offsetMax = Vector2.zero;

        confirmResetButton = AddMenuButton(panelRect, "Confirm", new Vector2(0.27f, 0.24f));
        cancelResetButton = AddMenuButton(panelRect, "Cancel", new Vector2(0.73f, 0.24f));
        resetDialog.SetActive(false);
    }

#if UNITY_EDITOR
    [ContextMenu("Build Reset UI in Scene")]
    private void BuildResetUIInScene()
    {
        if (Application.isPlaying || settingsPanel == null || resetDialog != null)
            return;

        UnityEditor.Undo.RecordObject(this, "Build Reset UI");
        CreateResetControls();
        UnityEditor.Undo.RegisterCreatedObjectUndo(resetProgressButton.gameObject, "Build Reset UI");
        UnityEditor.Undo.RegisterCreatedObjectUndo(resetDialog, "Build Reset UI");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif

    private void ConfirmReset()
    {
        PlayerPrefs.DeleteKey(IntroWatchedKey);
        TutorialManager.ResetTutorial();
        PersonalBestManager.ClearRecords();
        CloseResetDialog();
    }

    private void OpenResetDialog()
    {
        if (resetCapture != null || resetDialog.activeSelf)
            return;

        foreach (var button in settingsPanel.GetComponentsInChildren<Button>())
        {
            if (button.gameObject.activeInHierarchy)
                hiddenSettingsButtons.Add(button.gameObject);
        }

        foreach (var button in hiddenSettingsButtons)
            button.SetActive(false);

        resetCapture = StartCoroutine(CaptureResetBackground());
    }

    private IEnumerator CaptureResetBackground()
    {
        yield return new WaitForEndOfFrame();

        var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        if (screenshot != null)
        {
            // Bilinear downsampling softens the captured settings screen.
            screenshot.filterMode = FilterMode.Bilinear;
            resetBlurTexture = new RenderTexture(Mathf.Max(1, screenshot.width / 20),
                Mathf.Max(1, screenshot.height / 20), 0);
            resetBlurTexture.filterMode = FilterMode.Bilinear;
            Graphics.Blit(screenshot, resetBlurTexture);
            Destroy(screenshot);
        }

        resetBlur.texture = resetBlurTexture;
        resetBlur.enabled = resetBlurTexture != null;
        resetDialog.SetActive(true);
        resetCapture = null;
    }

    private void CloseResetDialog()
    {
        if (resetCapture != null)
        {
            StopCoroutine(resetCapture);
            resetCapture = null;
        }

        resetDialog.SetActive(false);
        foreach (var button in hiddenSettingsButtons)
            button.SetActive(true);
        hiddenSettingsButtons.Clear();
        ReleaseResetBackground();
    }

    private void ReleaseResetBackground()
    {
        if (resetBlurTexture == null)
            return;

        resetBlurTexture.Release();
        Destroy(resetBlurTexture);
        resetBlurTexture = null;
    }

    private void OnDestroy()
    {
        ReleaseResetBackground();
    }
    private static Image AddImage(Transform parent, string name, Color color)
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(parent, false);
        var graphic = item.GetComponent<Image>();
        graphic.color = color;
        var rect = graphic.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return graphic;
    }

    private static Button AddMenuButton(Transform parent, string title, Vector2 anchor)
    {
        var graphic = AddImage(parent, title, new Color(0.16f, 0.24f, 0.38f));
        var rect = graphic.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(220, 48);
        var button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;

        var textObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(rect, false);
        var label = textObject.GetComponent<TextMeshProUGUI>();
        label.text = title;
        label.fontSize = 25;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        return button;
    }
    public void OpenSettings()
    {
        if (isTransitioning)
            return;

        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (isTransitioning)
            return;

        CloseResetDialog();
        settingsPanel.SetActive(false);

        PlayerPrefs.Save();
    }

    // Master Volume
    public void SetVolume(float value)
    {
        ApplyMixerVolume("Master", value);

        PlayerPrefs.SetFloat(
            "MasterVolume", value);
    }

    // BGM Volume
    public void SetBGMVolume(float value)
    {
        ApplyMixerVolume("BGM", value);

        PlayerPrefs.SetFloat(
            "BGMVolume", value);
    }

    // SFX Volume
    public void SetSFXVolume(float value)
    {
        ApplyMixerVolume("SFX", value);

        PlayerPrefs.SetFloat(
            "SFXVolume", value);
    }

    // Mouse Sensitivity
    public void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat(
            "MouseSensitivity", value);
    }

    public void ExitGame()
    {
        if (isTransitioning)
            return;

        PlayerPrefs.Save();

        StartCoroutine(ExitWithDelay());
    }

    private IEnumerator ExitWithDelay()
    {
        isTransitioning = true;

        yield return new WaitForSecondsRealtime(
            transitionDelay);

        Debug.Log("Exiting game...");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
