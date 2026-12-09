using UnityEngine;
using System.Collections;
[DefaultExecutionOrder(125)]
public class CatShadowAnimation : MonoBehaviour
{
    [Header("References")]
    public CatShadowMovement movement;
    public Animator animator;
    public Transform catVisual;

    public BoyWhisperAudio boyWhisperAudio;

    [Header("Cat Calling Settings")]
    public CatMeowAudio catMeowAudio;
    public Camera playerCamera;
    public Light flashlight;

    [Min(1)] public int minCallsBeforeMeow = 3;
    [Min(1)] public int maxCallsBeforeMeow = 5;

    [Min(1)] public int minVoiceClipsBeforeMeow = 1;
    [Min(1)] public int maxVoiceClipsBeforeMeow = 2;

    public float minResponseDelay = 0.3f;
    public float maxResponseDelay = 0.8f;

    [Header("Calling Debug")]
    [SerializeField] private bool catVisible;
    [SerializeField] private int currentCalls;
    [SerializeField] private int requiredCalls;
    [SerializeField] private bool waitingForMeow;

    [SerializeField] private int currentVoiceClips;
    [SerializeField] private int requiredVoiceClips;

    [Header("Facing Direction")]
    public float rightFacingY = 90f;
    public float leftFacingY = -90f;

    [Header("Gait Settings")]
    public float referenceWalkSpeed = 0.5f;
    public float referenceFastWalkSpeed = 1f;
    public float referenceRunSpeed = 1.5f;

    [Header("Animation Settings")]
    public float movementThreshold = 0.03f;
    public float speedSmoothness = 12f;
    public float idleDelay = 0.2f;
    public float jumpAnimationSpeed = 1f;

    [Header("Sleeping Settings")]
    public int minWakePresses = 1;
    public int maxWakePresses = 5;

    [SerializeField] private int requiredWakePresses;
    [SerializeField] private int currentWakePresses;
    public bool enableSleeping = true;
    public float sleepDelay = 15f;
    public KeyCode wakeUpKey = KeyCode.Space;

    [Header("Runtime Debug")]
    [SerializeField] private float actualSpeed;
    [SerializeField] private float blendSpeed;
    [SerializeField] private float idleTimer;
    [SerializeField] private int currentGait;
    [SerializeField] private bool wasMoving;
    [SerializeField] private bool isSleeping;
    [SerializeField] private bool isWakingUp;

    public bool IsSleeping => isSleeping;
    public bool IsWakingUp => isWakingUp;
    public bool IsWaitingForMeow => waitingForMeow;
    public bool IsCallingCat => currentCalls > 0 || waitingForMeow;

    public bool BlockMovement =>
        isSleeping || isWakingUp;

    private float stopTimer;
    private float peakSpeed;
    private bool wasJumping;
    private bool wakeAnimationStarted;

    private static readonly int SpeedHash =
        Animator.StringToHash("Speed");

    private static readonly int JumpHash =
        Animator.StringToHash("IsJumping");

    private static readonly int SleepHash =
        Animator.StringToHash("IsSleeping");

    private static readonly int MovingHash =
        Animator.StringToHash("IsMoving");

    private static readonly int StartGaitHash =
        Animator.StringToHash("StartGait");

    private static readonly int StopGaitHash =
        Animator.StringToHash("StopGait");

    void Update()
    {
        catVisible = IsCatVisible();
        bool catInLight = IsCatInLight();

        if (Time.timeScale == 0f || !Input.GetKeyDown(wakeUpKey))
            return;

        if (waitingForMeow)
            return;

        // Cat not in light: call the cat (even if visible on screen).
        if (!catInLight)
        {
            CallCat();
            return;
        }

        // Cat in light and sleeping: wake it up.
        if (isSleeping)
        {
            if (boyWhisperAudio != null)
            {
                boyWhisperAudio.PlayWhisper();
            }

            currentWakePresses++;

            if (currentWakePresses >= requiredWakePresses)
            {
                WakeUp();
            }
        }
    }

    public bool IsCatInLight()
    {
        if (flashlight == null || !flashlight.isActiveAndEnabled)
            return false;

        Vector3 catPosition = transform.position;
        Vector3 direction = catPosition - flashlight.transform.position;

        if (direction.magnitude > flashlight.range)
            return false;

        float angle = Vector3.Angle(flashlight.transform.forward, direction);
        return angle <= flashlight.spotAngle * 0.5f;
    }

    bool IsCatVisible()
    {
        if (playerCamera == null || flashlight == null)
            return false;

        if (!flashlight.isActiveAndEnabled)
            return false;

        Vector3 catPosition = transform.position;

        // Check flashlight distance.
        FlashlightToggle settings =
            flashlight.GetComponentInParent<FlashlightToggle>();

        float range = flashlight.range;

        if (settings != null)
        {
            range = Mathf.Min(
                range,
                settings.shadowControlRange
            );
        }

        Vector3 direction =
            catPosition - flashlight.transform.position;

        if (direction.magnitude > range)
            return false;

        // Check flashlight cone.
        float angle = Vector3.Angle(
            flashlight.transform.forward,
            direction
        );

        if (angle > flashlight.spotAngle * 0.5f)
            return false;

        // Check player camera view.
        Vector3 viewport =
            playerCamera.WorldToViewportPoint(catPosition);

        return viewport.z > 0f &&
               viewport.x >= 0f &&
               viewport.x <= 1f &&
               viewport.y >= 0f &&
               viewport.y <= 1f;
    }

    void CallCat()
    {
        if (boyWhisperAudio == null ||
            catMeowAudio == null ||
            waitingForMeow)
            return;

        if (requiredCalls <= 0)
        {
            requiredCalls = Random.Range(
                minCallsBeforeMeow,
                maxCallsBeforeMeow + 1
            );

            requiredVoiceClips = Random.Range(
                minVoiceClipsBeforeMeow,
                maxVoiceClipsBeforeMeow + 1
            );
        }

        // Every Space press counts.
        currentCalls++;

        // Only play the required number of voice clips.
        if (currentVoiceClips < requiredVoiceClips)
        {
            if (boyWhisperAudio.PlayCall())
            {
                currentVoiceClips++;
            }
        }

        // Both requirements must be fulfilled.
        if (currentCalls >= requiredCalls &&
            currentVoiceClips >= requiredVoiceClips)
        {
            StartCoroutine(CatResponse());
        }
    }

    IEnumerator CatResponse()
    {
        waitingForMeow = true;

        // Wait until the boy finishes speaking.
        yield return new WaitUntil(
            () => !boyWhisperAudio.IsPlaying
        );

        // Natural response delay.
        yield return new WaitForSeconds(
            Random.Range(
                minResponseDelay,
                maxResponseDelay
            )
        );

        // Play the cat's response.
        if (catMeowAudio != null)
        {
            catMeowAudio.PlayMeow();

            // Wait until the meow finishes.
            yield return new WaitUntil(
                () => catMeowAudio == null ||
                      !catMeowAudio.IsPlaying
            );
        }

        // Reset only after the meow finishes.
        currentCalls = 0;
        requiredCalls = 0;

        currentVoiceClips = 0;
        requiredVoiceClips = 0;

        waitingForMeow = false;
    }

    void OnDisable()
    {
        StopAllCoroutines();

        waitingForMeow = false;

        currentCalls = 0;
        requiredCalls = 0;

        currentVoiceClips = 0;
        requiredVoiceClips = 0;
    }
    void LateUpdate()
    {
        if (movement == null ||
            animator == null ||
            catVisual == null)
        {
            return;
        }

        // Freeze animation when flashlight is off.
        if (movement.CurrentState == "Light Off")
        {
            animator.speed = 0f;
            return;
        }

        animator.speed = 1f;

        actualSpeed = movement.CurrentMoveSpeed;

        bool jumping = movement.IsJumping;

        bool moving =
            actualSpeed > movementThreshold;

        // =====================================
        // JUMPING / FALLING
        // =====================================

        if (jumping)
        {
            isSleeping = false;
            isWakingUp = false;
            wakeAnimationStarted = false;

            animator.speed = jumpAnimationSpeed;

            animator.SetBool(JumpHash, true);
            animator.SetBool(MovingHash, false);
            animator.SetBool(SleepHash, false);

            animator.SetInteger(StartGaitHash, 0);
            animator.SetInteger(StopGaitHash, 0);

            idleTimer = 0f;
            stopTimer = 0f;
            peakSpeed = 0f;
            blendSpeed = 0f;

            wasMoving = false;
            wasJumping = true;

            animator.SetFloat(SpeedHash, 0f);

            UpdateFacing();
            return;
        }

        animator.SetBool(JumpHash, false);

        // =====================================
        // SLEEPING
        // =====================================

        if (isSleeping)
        {
            animator.SetBool(SleepHash, true);
            animator.SetBool(MovingHash, false);

            animator.SetFloat(SpeedHash, 0f);

            animator.SetInteger(StartGaitHash, 0);
            animator.SetInteger(StopGaitHash, 0);

            blendSpeed = 0f;
            wasMoving = false;

            return;
        }

        // =====================================
        // WAKING UP
        // =====================================

        if (isWakingUp)
        {
            animator.SetBool(SleepHash, false);
            animator.SetBool(MovingHash, false);

            animator.SetFloat(SpeedHash, 0f);

            animator.SetInteger(StartGaitHash, 0);
            animator.SetInteger(StopGaitHash, 0);

            AnimatorStateInfo state =
                animator.GetCurrentAnimatorStateInfo(0);

            if (state.IsName("Base Layer.Sleep_End"))
            {
                wakeAnimationStarted = true;
            }

            if (wakeAnimationStarted &&
                IsInLocomotion() &&
                !animator.IsInTransition(0))
            {
                isWakingUp = false;
                wakeAnimationStarted = false;

                idleTimer = 0f;
                stopTimer = 0f;
                blendSpeed = 0f;
                wasMoving = false;
            }

            return;
        }

        // =====================================
        // NORMAL MOVEMENT
        // =====================================

        animator.SetBool(MovingHash, moving);
        animator.SetBool(SleepHash, false);

        // Reset transition requests once consumed.
        if (!IsInLocomotion() ||
            animator.IsInTransition(0))
        {
            animator.SetInteger(StartGaitHash, 0);
            animator.SetInteger(StopGaitHash, 0);
        }

        if (wasJumping)
        {
            wasMoving = moving;
            wasJumping = false;
        }

        if (moving)
        {
            idleTimer = 0f;
            stopTimer = 0f;

            animator.SetInteger(StopGaitHash, 0);

            currentGait = GetGait(actualSpeed);

            peakSpeed = Mathf.Max(
                peakSpeed,
                actualSpeed
            );

            // Play starting animation once.
            if (!wasMoving &&
                IsInLocomotion() &&
                !animator.IsInTransition(0))
            {
                animator.SetInteger(
                    StartGaitHash,
                    currentGait
                );
            }

            wasMoving = true;

            UpdateFacing();
        }
        else
        {
            stopTimer += Time.deltaTime;

            // Count only genuine idle time.
            if (movement.CurrentState == "Idle")
            {
                idleTimer += Time.deltaTime;
            }
            else
            {
                idleTimer = 0f;
            }

            animator.SetInteger(StartGaitHash, 0);

            if (wasMoving)
            {
                if (IsInLocomotion() &&
                    !animator.IsInTransition(0))
                {
                    animator.SetInteger(
                        StopGaitHash,
                        currentGait
                    );
                }

                wasMoving = false;
                peakSpeed = 0f;
            }
        }

        // =====================================
        // CONTINUOUS BLEND TREE
        // =====================================

        float targetBlendSpeed;

        if (moving)
        {
            targetBlendSpeed =
                GetBlendSpeed(actualSpeed);
        }
        else
        {
            targetBlendSpeed = 0f;

            animator.SetInteger(StartGaitHash, 0);

            if (movement.CurrentState == "Outside Control Range")
            {
                animator.SetInteger(StopGaitHash, 0);
            }
        }

        blendSpeed = Mathf.Lerp(
            blendSpeed,
            targetBlendSpeed,
            1f - Mathf.Exp(
                -speedSmoothness * Time.deltaTime
            )
        );

        if (!moving && blendSpeed < 0.005f)
        {
            blendSpeed = 0f;
        }

        animator.SetFloat(
            SpeedHash,
            blendSpeed
        );

        // =====================================
        // START SLEEPING
        // =====================================

        bool shouldSleep =
            enableSleeping &&
            !moving &&
            !wasMoving &&
            movement.CurrentState == "Idle" &&
            idleTimer >= sleepDelay &&
            IsInLocomotion() &&
            !animator.IsInTransition(0);

        if (shouldSleep)
        {
            StartSleeping();
        }
    }

    // =========================================
    // SLEEP CONTROL
    // =========================================

    void StartSleeping()
    {
        requiredWakePresses = Random.Range(
    minWakePresses,
    maxWakePresses + 1
);

        currentWakePresses = 0;
        isSleeping = true;
        isWakingUp = false;
        wakeAnimationStarted = false;

        wasMoving = false;
        blendSpeed = 0f;
        stopTimer = 0f;
        peakSpeed = 0f;

        animator.SetBool(SleepHash, true);
        animator.SetBool(MovingHash, false);

        animator.SetFloat(SpeedHash, 0f);

        animator.SetInteger(StartGaitHash, 0);
        animator.SetInteger(StopGaitHash, 0);
    }

    void WakeUp()
    {
        isSleeping = false;
        isWakingUp = true;
        wakeAnimationStarted = false;

        idleTimer = 0f;
        stopTimer = 0f;
        blendSpeed = 0f;

        animator.SetBool(SleepHash, false);
        animator.SetBool(MovingHash, false);

        animator.SetFloat(SpeedHash, 0f);
    }

    // =========================================
    // GAIT SELECTION
    // =========================================

    int GetGait(float speed)
    {
        float fastWalkThreshold =
            (referenceWalkSpeed +
             referenceFastWalkSpeed) * 0.5f;

        float runThreshold =
            (referenceFastWalkSpeed +
             referenceRunSpeed) * 0.5f;

        if (speed >= runThreshold)
        {
            return 3;
        }

        if (speed >= fastWalkThreshold)
        {
            return 2;
        }

        return 1;
    }

    // =========================================
    // MAP ACTUAL SPEED TO BLEND TREE
    // =========================================

    float GetBlendSpeed(float speed)
    {
        if (speed <= referenceWalkSpeed)
        {
            return Mathf.Lerp(
                0f,
                0.5f,
                speed / Mathf.Max(
                    0.01f,
                    referenceWalkSpeed
                )
            );
        }

        if (speed <= referenceFastWalkSpeed)
        {
            return Mathf.Lerp(
                0.5f,
                1f,
                Mathf.InverseLerp(
                    referenceWalkSpeed,
                    referenceFastWalkSpeed,
                    speed
                )
            );
        }

        return Mathf.Lerp(
            1f,
            1.5f,
            Mathf.InverseLerp(
                referenceFastWalkSpeed,
                referenceRunSpeed,
                speed
            )
        );
    }

    // =========================================
    // ANIMATOR STATE CHECK
    // =========================================

    bool IsInLocomotion()
    {
        return animator
            .GetCurrentAnimatorStateInfo(0)
            .IsName("Base Layer.Locomotion");
    }

    // =========================================
    // FACING DIRECTION
    // =========================================

    void UpdateFacing()
    {
        float rotationY =
            movement.FacingDirection > 0f
            ? rightFacingY
            : leftFacingY;

        catVisual.localRotation =
            Quaternion.Euler(
                0f,
                rotationY,
                0f
            );
    }
}