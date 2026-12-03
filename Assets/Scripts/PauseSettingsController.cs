using UnityEngine;
using UnityEngine.UI;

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

    [Header("Volume Curve")]
    public float volumeExponent = 2f;

    private float baseBGMVolume = 1f;
    private float baseSFXVolume = 1f;

    private void Start()
    {
        if (bgmSource != null)
            baseBGMVolume = bgmSource.volume;

        if (sfxSource != null)
            baseSFXVolume = sfxSource.volume;

        // Load shared settings
        float volume = PlayerPrefs.GetFloat("MasterVolume", 1f);
        float bgm = PlayerPrefs.GetFloat("BGMVolume", 1f);
        float sfx = PlayerPrefs.GetFloat("SFXVolume", 1f);
        float sensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 1f);

        // Apply audio settings
        SetVolume(volume);
        SetBGMVolume(bgm);
        SetSFXVolume(sfx);

        // Update sliders
        volumeSlider.SetValueWithoutNotify(volume);
        bgmSlider.SetValueWithoutNotify(bgm);
        sfxSlider.SetValueWithoutNotify(sfx);
        sensitivitySlider.SetValueWithoutNotify(sensitivity);

        // Connect sliders
        volumeSlider.onValueChanged.AddListener(SetVolume);
        bgmSlider.onValueChanged.AddListener(SetBGMVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
    }

    private float ConvertVolume(float value)
    {
        return Mathf.Pow(
            Mathf.Clamp01(value),
            Mathf.Max(0.1f, volumeExponent)
        );
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = ConvertVolume(value);
        PlayerPrefs.SetFloat("MasterVolume", value);
    }

    public void SetBGMVolume(float value)
    {
        if (bgmSource != null)
            bgmSource.volume = baseBGMVolume * ConvertVolume(value);

        PlayerPrefs.SetFloat("BGMVolume", value);
    }

    public void SetSFXVolume(float value)
    {
        if (sfxSource != null)
            sfxSource.volume = baseSFXVolume * ConvertVolume(value);

        PlayerPrefs.SetFloat("SFXVolume", value);
    }

    public void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat("MouseSensitivity", value);
    }
}