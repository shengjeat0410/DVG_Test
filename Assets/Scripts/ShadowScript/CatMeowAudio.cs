using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class CatMeowAudio : MonoBehaviour
{
    [Header("Meow Audio Pool")]
    public AudioClip[] meowClips;

    [Header("Audio Settings")]
    [Range(0f, 1f)]
    public float volume = 1f;

    private AudioSource audioSource;
    private AudioClip lastClip;

    public bool IsPlaying =>
    audioSource != null && audioSource.isPlaying;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f;
        audioSource.dopplerLevel = 0f;
    }

    public void PlayMeow()
    {
        if (audioSource.isPlaying)
            return;

        if (meowClips == null || meowClips.Length == 0)
            return;

        AudioClip selectedClip = null;
        int validCount = 0;

        foreach (AudioClip clip in meowClips)
        {
            if (clip == null || clip == lastClip)
                continue;

            validCount++;

            if (Random.Range(0, validCount) == 0)
                selectedClip = clip;
        }

        if (selectedClip == null)
            selectedClip = lastClip;

        if (selectedClip == null)
            return;

        audioSource.clip = selectedClip;
        audioSource.volume = volume;
        audioSource.Play();

        lastClip = selectedClip;
    }
}