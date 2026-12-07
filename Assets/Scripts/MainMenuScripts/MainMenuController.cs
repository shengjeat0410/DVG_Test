
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;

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

        continueButton.interactable =
            !string.IsNullOrEmpty(savedScene) &&
            Application.CanStreamedLevelBeLoaded(savedScene);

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
            LoadSceneWithDelay(gameSceneName)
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
        string sceneName)
    {
        isTransitioning = true;

        yield return new WaitForSecondsRealtime(
            transitionDelay);

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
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
