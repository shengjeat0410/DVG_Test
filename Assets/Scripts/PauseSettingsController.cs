
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class PauseSettingsController : MonoBehaviour
{
    [Header("Settings Sliders")]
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

    private void Start()
    {
        // Avoid applying master volume twice.
        AudioListener.volume = 1f;

        // Load shared settings.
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
    }

    // Convert slider value into a volume curve.
    private float ConvertVolume(float value)
    {
        return Mathf.Pow(
            Mathf.Clamp01(value),
            Mathf.Max(0.1f, volumeExponent)
        );
    }

    // Control Audio Mixer volume.
    private void ApplyMixerVolume(
        string parameter,
        float value)
    {
        if (audioMixer == null)
        {
            Debug.LogWarning("Audio Mixer is not assigned!");
            return;
        }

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

    // Master Volume
    public void SetVolume(float value)
    {
        ApplyMixerVolume("Master", value);

        PlayerPrefs.SetFloat("MasterVolume", value);
        PlayerPrefs.Save();
    }

    // BGM Volume
    public void SetBGMVolume(float value)
    {
        ApplyMixerVolume("BGM", value);

        PlayerPrefs.SetFloat("BGMVolume", value);
        PlayerPrefs.Save();
    }

    // SFX Volume
    public void SetSFXVolume(float value)
    {
        ApplyMixerVolume("SFX", value);

        PlayerPrefs.SetFloat("SFXVolume", value);
        PlayerPrefs.Save();
    }

    // Mouse Sensitivity
    public void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
        PlayerPrefs.Save();
    }
}
