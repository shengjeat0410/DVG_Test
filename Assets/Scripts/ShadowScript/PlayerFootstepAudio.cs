using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerFootstepAudio : MonoBehaviour
{
    [Header("References")]
    public CharacterController controller;
    public PlayerMovement playerMovement;

    [Header("Footstep Audio Pools")]
    public AudioClip[] grassClips;
    public AudioClip[] concreteClips;
    public AudioClip[] woodClips;

    [Header("Footstep Settings")]
    public float walkStepDistance = 1.8f;
    public float crouchStepDistance = 1.3f;

    [Range(0f, 1f)]
    public float walkVolume = 0.6f;

    [Range(0f, 1f)]
    public float crouchVolume = 0.25f;

    [Header("Surface Volume Multipliers")]
    [Range(0f, 1f)] public float grassVolume = 1f;
    [Range(0f, 1f)] public float concreteVolume = 1f;
    [Range(0f, 1f)] public float woodVolume = 1f;

    [Header("Pitch Variation")]
    public float minPitch = 0.95f;
    public float maxPitch = 1.05f;

    [Header("Ground Detection")]
    public LayerMask groundLayer = ~0;
    public float groundCheckDistance = 0.5f;

    public FootstepSurfaceType defaultSurface =
        FootstepSurfaceType.Grass;

    [Header("Runtime Debug")]
    [SerializeField] private FootstepSurfaceType currentSurface;
    [SerializeField] private float currentSpeed;
    [SerializeField] private float accumulatedDistance;

    private AudioSource audioSource;
    private AudioClip lastClip;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();

        if (controller == null)
            controller = GetComponentInParent<CharacterController>();

        if (playerMovement == null)
            playerMovement = GetComponentInParent<PlayerMovement>();

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.dopplerLevel = 0f;
    }

    void LateUpdate()
    {
        if (controller == null)
            return;

        Vector3 velocity = controller.velocity;

        velocity.y = 0f;

        currentSpeed = velocity.magnitude;

        if (!controller.isGrounded || currentSpeed < 0.1f)
        {
            accumulatedDistance = 0f;
            return;
        }

        DetectSurface();

        bool crouching =
            playerMovement != null &&
            playerMovement.isCrouching;

        float stepDistance = crouching
            ? crouchStepDistance
            : walkStepDistance;

        accumulatedDistance +=
            currentSpeed * Time.deltaTime;

        if (accumulatedDistance >= stepDistance)
        {
            PlayFootstep(crouching);
            accumulatedDistance = 0f;
        }
    }

    void DetectSurface()
    {
        Vector3 origin = controller.bounds.center;

        origin.y = controller.bounds.min.y + 0.2f;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            groundCheckDistance + 0.2f,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        currentSurface = defaultSurface;

        float closestDistance = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            // Ignore the player's own colliders.
            if (hit.transform == controller.transform ||
                hit.transform.IsChildOf(controller.transform))
                continue;

            if (hit.distance >= closestDistance)
                continue;

            closestDistance = hit.distance;

            FootstepSurface surface =
                hit.collider.GetComponentInParent<FootstepSurface>();

            currentSurface = surface != null
                ? surface.surfaceType
                : defaultSurface;
        }
    }

    void PlayFootstep(bool crouching)
    {
        AudioClip[] clips;

        switch (currentSurface)
        {
            case FootstepSurfaceType.Concrete:
                clips = concreteClips;
                break;

            case FootstepSurfaceType.Wood:
                clips = woodClips;
                break;

            default:
                clips = grassClips;
                break;
        }

        if (clips == null || clips.Length == 0)
            return;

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
            return;

        audioSource.pitch = Random.Range(
            minPitch,
            maxPitch
        );

        float surfaceVolume = 1f;

        switch (currentSurface)
        {
            case FootstepSurfaceType.Grass:
                surfaceVolume = grassVolume;
                break;

            case FootstepSurfaceType.Concrete:
                surfaceVolume = concreteVolume;
                break;

            case FootstepSurfaceType.Wood:
                surfaceVolume = woodVolume;
                break;
        }

        audioSource.volume = surfaceVolume *
            (crouching ? crouchVolume : walkVolume);

        audioSource.clip = selectedClip;
        audioSource.Play();

        lastClip = selectedClip;
    }
}