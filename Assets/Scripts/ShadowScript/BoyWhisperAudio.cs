using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BoyWhisperAudio : MonoBehaviour
{
    [Header("Wake Up Audio Pool")]
    public AudioClip[] whisperClips;

    [Header("Cat Calling Audio Pool")]
    public AudioClip[] callingClips;

    [Header("Audio Settings")]
    [Range(0f, 1f)]
    public float volume = 0.8f;
    [Header("Voice Cooldown")]
    [Min(0f)] public float whisperCooldown = 1.5f;
    [Min(0f)] public float callingCooldown = 2.5f;

    private float nextVoiceTime;
    private float currentCooldown;
    private bool wasPlaying;

    private AudioSource audioSource;
    private AudioClip lastWhisper;
    private AudioClip lastCall;

    public bool IsPlaying =>
        audioSource != null && audioSource.isPlaying;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    void Update()
    {
        bool playing = IsPlaying;

        if (wasPlaying && !playing)
        {
            nextVoiceTime = Time.time + currentCooldown;
        }

        wasPlaying = playing;
    }

    public void PlayWhisper()
    {
        if (Time.time < nextVoiceTime)
            return;

        if (PlayRandomClip(whisperClips, ref lastWhisper))
        {
            currentCooldown = whisperCooldown;
            wasPlaying = true;
        }
    }

    public bool PlayCall()
    {
        if (Time.time < nextVoiceTime)
            return false;

        if (PlayRandomClip(callingClips, ref lastCall))
        {
            currentCooldown = callingCooldown;
            wasPlaying = true;
            return true;
        }

        return false;
    }

    private bool PlayRandomClip(
        AudioClip[] clips,
        ref AudioClip lastClip)
    {
        if (audioSource == null || audioSource.isPlaying)
            return false;

        if (clips == null || clips.Length == 0)
            return false;

        AudioClip selectedClip = null;
        AudioClip fallbackClip = null;

        int validCount = 0;

        foreach (AudioClip clip in clips)
        {
            if (clip == null)
                continue;

            fallbackClip = clip;

            if (clip == lastClip)
                continue;

            validCount++;

            if (Random.Range(0, validCount) == 0)
                selectedClip = clip;
        }

        if (selectedClip == null)
            selectedClip = fallbackClip;

        if (selectedClip == null)
            return false;

        audioSource.clip = selectedClip;
        audioSource.volume = volume;
        audioSource.Play();

        lastClip = selectedClip;

        return true;
    }
}