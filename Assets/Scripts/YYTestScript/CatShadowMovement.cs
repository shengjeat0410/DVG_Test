using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class CatShadowMovement : MonoBehaviour
{
    [Header("References")]
    public Light flashlight;
    public Transform shadowPlane;
    public PolygonCollider2D windowBoundary;
    public PolygonCollider2D otherWindowBoundary;
    public CatShadowAnimation catAnimation;

    [Header("Movement Settings")]
    public float walkSpeed = 0.5f;
    public float fastWalkSpeed = 1f;
    public float runSpeed = 1.5f;

    public float fastWalkDistance = 2f;
    public float runDistance = 3f; public float startDistance = 0.8f;
    public float stopDistance = 0.05f;

    private bool isChasing = false; public float movementDelay = 0.2f;
    public float acceleration = 4f;
    public float deceleration = 6f;
    public float followStrength = 4f;

    private Vector3 smoothedTarget;
    private Vector3 targetVelocity;
    private bool targetInitialized;
    private float currentFollowSpeed;

    [Header("Initial Platform Settings")]
    public ShadowProjection initialSupportingShadow;

    [Range(0f, 1f)]
    public float initialPlatformPosition = 0.5f;

    private bool initialPlatformAssigned = false;

    [Header("Shadow Attachment")]
    public LayerMask shadowLayer;
    public float supportSearchDistance = 1f;
    public float maxStepUp = 0.1f;
    public float maxStepDown = 0.1f;
    public float edgeMargin = 0.05f;
    public float surfaceOffset = 0.01f;
    [Min(0f)]
    public float overheadClearance = 0.3f;

    [Header("Jump Settings")]
    public float maxJumpDistance = 2f;
    public float maxJumpHeight = 1.5f;
    public float maxDropHeight = 1.5f;
    public float jumpArcHeight = 0.8f;
    public float jumpDuration = 0.6f;
    public float landingMargin = 0.05f;

    [Header("Platform Connection Settings")]
    [Min(0f)]
    public float walkConnectionTolerance = 0.02f;

    [Min(0f)]
    public float jumpConnectionTolerance = 0.15f; public float jumpCooldown = 0.25f;

    [Header("Jump Intention")]
    public float jumpAimRadius = 0.35f;
    public float jumpAimHoldTime = 0.2f;
    public float minimumJumpHeightDifference = 0.2f;

    [Range(5, 50)]
    public int landingSearchSamples = 20;

    [Header("Falling Settings")]
    public float fallGravity = 12f;
    public float maxFallSpeed = 8f;
    public float airMoveSpeed = 3f;
    public float recoverySearchDistance = 2f;
    public float maxFallTime = 2f;

    [Header("Cat Shadow Appearance")]
    public Color shadowColor =
        new Color32(16, 24, 39, 255);

    [Range(0f, 0.99f)]
    public float solidAreaRatio = 0.75f;

    [Header("Runtime Debug")]
    [SerializeField] private ShadowProjection supportingShadow;
    [SerializeField] private ShadowProjection jumpTargetShadow;
    [SerializeField] private ShadowProjection pendingJumpShadow;
    [SerializeField] private ShadowProjection recoveryShadow;

    [SerializeField] private float pendingJumpTime;
    [SerializeField] private bool isJumping;
    [SerializeField] private bool isFalling;
    [SerializeField] private bool insideLight;
    [SerializeField] private float desiredSpeed;
    [SerializeField] private float distanceToLight;
    [SerializeField] private string currentState = "Idle";

    public string CurrentState => currentState;
    public bool IsJumping => isJumping || isFalling;
    public float CurrentMoveSpeed { get; private set; }
    public float FacingDirection { get; private set; } = 1f;
    [Header("Window Transition")]
    [SerializeField] private bool isTransitioning;

    private Vector3 transitionTarget;
    private float transitionSpeed;
    private bool waitingForWindowAim;
    private ShadowProjection transitionPlatform;

    public bool TransitionSucceeded { get; private set; }
    public void WaitForWindowAim()
    {
        waitingForWindowAim = true;

        isChasing = false;

        ResetFollowSpeed();
        ResetTargetTracking();
        ResetJumpIntention();
    }

    public bool IsTransitioning => isTransitioning;
    public ShadowProjection SupportingShadow => supportingShadow;

    public void WalkToTransitionPoint(
    Transform target,
    float speed,
    ShadowProjection platform = null)
    {
        TransitionSucceeded = false;

        if (target == null)
            return;

        transitionPlatform = platform != null
            ? platform
            : supportingShadow;

        if (!IsValidPlatform(transitionPlatform))
            return;

        isTransitioning = true;
        transitionTarget = target.position;
        transitionSpeed = Mathf.Max(0.01f, speed);

        isJumping = false;
        isFalling = false;
        isChasing = false;

        supportingShadow = transitionPlatform;

        ResetFollowSpeed();
        ResetTargetTracking();
        ResetJumpIntention();
    }

    void UpdateTransitionMovement()
    {
        CurrentMoveSpeed = 0f;

        if (!IsValidPlatform(transitionPlatform))
        {
            currentState = "Waiting For Transition Shadow";
            return;
        }

        Vector2 currentPosition = GetPlanePosition();

        Vector3 localTarget =
            shadowPlane.InverseTransformPoint(
                transitionTarget
            );

        float margin = Mathf.Min(
     edgeMargin,
     transitionPlatform.ShadowWidth * 0.25f
 );

        float targetX = Mathf.Clamp(
            localTarget.x,
            transitionPlatform.MinX + margin,
            transitionPlatform.MaxX - margin
        );

        float nextX = Mathf.MoveTowards(
            currentPosition.x,
            targetX,
            transitionSpeed * Time.deltaTime
        );

        nextX = Mathf.Clamp(
            nextX,
            transitionPlatform.MinX,
            transitionPlatform.MaxX
        );

        if (!transitionPlatform.TryGetSurfaceY(
            nextX,
            out float surfaceY))
        {
            currentState = "Waiting For Transition Surface";
            return;
        }

        Vector2 surfacePoint =
            new Vector2(nextX, surfaceY);

        Vector2 nextPosition =
            SurfaceToCatPosition(surfacePoint);

        float movementX =
            nextX - currentPosition.x;

        if (Mathf.Abs(movementX) > 0.00001f)
        {
            FacingDirection = Mathf.Sign(movementX);
        }

        CurrentMoveSpeed =
            Mathf.Abs(movementX) /
            Mathf.Max(Time.deltaTime, 0.0001f);

        supportingShadow = transitionPlatform;

        normalizedX =
            supportingShadow.GetNormalizedX(nextX);

        MoveCat(nextPosition);
        SaveSafePosition();

        currentState = "Window Transition";

        if (Mathf.Abs(nextX - targetX) < 0.001f)
        {
            isTransitioning = false;
            TransitionSucceeded = true;
            CurrentMoveSpeed = 0f;
        }
    }

    private Rigidbody2D rb;
    private Collider2D catCollider;

    private float normalizedX;
    private float feetOffset;

    private Vector2 jumpStart;
    private float jumpTargetNormalizedX;
    private float jumpElapsed;
    private float nextJumpTime;

    private float fallVelocity;
    private float fallElapsed;
    private float recoveryNormalizedX;

    private ShadowProjection lastSafeShadow;
    private float lastSafeNormalizedX;
    private Vector2 lastSafePosition;

    // ==========================================
    // INITIALIZATION
    // ==========================================

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        catCollider = GetComponent<Collider2D>();

        if (catAnimation == null)
        {
            catAnimation = GetComponent<CatShadowAnimation>();
        }

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = false;
        rb.interpolation = RigidbodyInterpolation2D.None;

        BoxCollider2D box = catCollider as BoxCollider2D;

        if (box != null)
        {
            feetOffset =
                (box.size.y * 0.5f - box.offset.y)
                * Mathf.Abs(transform.lossyScale.y);
        }
        else
        {
            feetOffset = 0.12f;
        }

        if (shadowPlane != null && !UsesWorldXY())
        {
            rb.simulated = false;
        }

        lastSafePosition = GetPlanePosition();
    }

    // ==========================================
    // MAIN UPDATE
    // ==========================================

    void LateUpdate()
    {
        CurrentMoveSpeed = 0f;

        if (isTransitioning)
        {
            UpdateTransitionMovement();
            return;
        }

        if (flashlight == null || shadowPlane == null)
        {
            ResetFollowSpeed();
            FreezeCat();

            currentState = "Missing References";
            return;
        }

        insideLight =
            IsPointInsideLight(transform.position);

        // Flashlight completely switched off.
        if (!flashlight.isActiveAndEnabled)
        {
            isChasing = false;
            ResetTargetTracking();
            ResetFollowSpeed();

            if (isJumping || isFalling)
            {
                ResetToLastSafePosition();
            }

            ResetJumpIntention();
            FreezeCat();

            currentState = "Light Off";
            return;
        }

        if (!IsWithinShadowControlRange())
        {
            isChasing = false;

            ResetFollowSpeed();
            ResetTargetTracking();
            ResetJumpIntention();

            FreezeCat();

            if (isJumping || isFalling)
            {
                ResetToLastSafePosition();
                return;
            }

            currentState = "Outside Control Range";
            return;
        }
        // Update the delayed flashlight target,
        // including while jumping or falling.
        bool hasTarget = GetFlashlightTarget(
            out Vector3 target
        );

        if (waitingForWindowAim)
        {
            // Stay attached to the entry platform
            // while waiting for the player.
            if (IsValidPlatform(supportingShadow))
            {
                if (supportingShadow.TryGetSurfacePoint(
                    normalizedX,
                    out Vector2 waitingSurface))
                {
                    MoveCat(
                        SurfaceToCatPosition(waitingSurface)
                    );

                    SaveSafePosition();
                }
            }

            if (!hasTarget)
            {
                ResetFollowSpeed();
                FreezeCat();

                currentState = "Waiting For Window Aim";
                return;
            }

            waitingForWindowAim = false;
        }

        if (hasTarget)
        {
            target = UpdateSmoothedTarget(target);
        }
        else
        {
            ResetTargetTracking();
        }

        // Falling continues outside the light.
        if (isFalling)
        {
            ResetFollowSpeed();
            UpdateFall();
            return;
        }

        // Jumping continues outside the light.
        if (isJumping)
        {
            ResetFollowSpeed();
            UpdateJump();
            return;
        }

        // Find supporting shadow.
        if (!IsValidPlatform(supportingShadow))
        {
            if (!FindSupportingShadow())
            {
                ResetFollowSpeed();
                FreezeCat();
                ResetJumpIntention();

                currentState = "No Support";
                return;
            }
        }
        if (!hasTarget)
        {
            isChasing = false;

            ResetFollowSpeed();
            ResetTargetTracking();
            ResetJumpIntention();

            distanceToLight = 0f;

            FreezeCat();

            currentState = "Aiming Outside Window";
            return;
        }

        // Follow the supporting shadow.
        if (!supportingShadow.TryGetSurfacePoint(
            normalizedX,
            out Vector2 attachmentPoint))
        {
            BeginFall();
            return;
        }


        Vector2 attachedPosition =
            SurfaceToCatPosition(attachmentPoint);

        MoveCat(attachedPosition);
        SaveSafePosition();

        insideLight =
            IsPointInsideLight(transform.position);

        // ==========================================
        // SLEEPING AND WAKING MOVEMENT LOCK
        // ==========================================

        if (catAnimation != null &&
            catAnimation.BlockMovement)
        {
            isChasing = false;

            ResetFollowSpeed();
            ResetTargetTracking();
            ResetJumpIntention();

            distanceToLight = 0f;

            FreezeCat();

            currentState = catAnimation.IsSleeping
                ? "Sleeping"
                : "Waking Up";

            return;
        }

        currentState = insideLight
            ? "Idle"
            : "Seeking Light";

       

        // Check intentional jumping.
        if (Time.time >= nextJumpTime)
        {
            if (TryStartJump(
                target,
                attachmentPoint))
            {
                ResetFollowSpeed();
                return;
            }

            if (pendingJumpShadow != null)
            {
                ResetFollowSpeed();

                currentState = "Aiming To Jump";
                return;
            }
        }
        else
        {
            ResetJumpIntention();
        }

        // Chase the flashlight.
        UpdateChaseMovement(
            target,
            attachmentPoint,
            attachedPosition
        );
    }

    // ==========================================
    // SMOOTH FLASHLIGHT TARGET
    // ==========================================

    Vector3 UpdateSmoothedTarget(Vector3 target)
    {
        if (!targetInitialized)
        {
            smoothedTarget = target;
            targetVelocity = Vector3.zero;
            targetInitialized = true;
        }

        if (movementDelay <= 0f)
        {
            smoothedTarget = target;
            targetVelocity = Vector3.zero;
        }
        else
        {
            smoothedTarget = Vector3.SmoothDamp(
                smoothedTarget,
                target,
                ref targetVelocity,
                movementDelay
            );
        }

        return smoothedTarget;
    }

    void ResetTargetTracking()
    {
        targetInitialized = false;
        targetVelocity = Vector3.zero;
    }

    // ==========================================
    // DYNAMIC CHASE MOVEMENT
    // ==========================================

    void UpdateChaseMovement(
        Vector3 target,
        Vector2 attachmentPoint,
        Vector2 attachedPosition)
    {
        float difference =
            target.x - attachedPosition.x;

        distanceToLight = Mathf.Abs(difference);

        float stoppingDistance =
            Mathf.Max(0f, stopDistance);

        float maximumSpeed =
            Mathf.Max(0f, runSpeed);

        // Start chasing only when the light moves
        // beyond the acceptable idle distance.
        if (!isChasing)
        {
            if (distanceToLight > startDistance ||
                !insideLight)
            {
                isChasing = true;
            }
            else
            {
                ResetFollowSpeed();
                currentState = "Idle";
                return;
            }
        }

        // Once chasing, continue towards the centre
        // even after entering the acceptable idle area.
        if (isChasing &&
            distanceToLight <= stoppingDistance)
        {
            isChasing = false;

            ResetFollowSpeed();

            currentState = insideLight
                ? "Idle"
                : "Waiting For Light";

            return;
        }

        float gaitSpeed;

        if (distanceToLight >= runDistance)
        {
            gaitSpeed = runSpeed;
        }
        else if (distanceToLight >= fastWalkDistance)
        {
            gaitSpeed = fastWalkSpeed;
        }
        else
        {
            gaitSpeed = walkSpeed;
        }

        desiredSpeed = Mathf.Min(
            gaitSpeed,
            Mathf.Max(0f, distanceToLight - stoppingDistance)
            * followStrength
        );

        // If left outside the light,
        // chase at maximum running speed.
        if (!insideLight)
        {
            desiredSpeed = maximumSpeed;
        }

        // Smooth acceleration and deceleration.
        float changeRate =
            desiredSpeed > currentFollowSpeed
            ? acceleration
            : deceleration;

        currentFollowSpeed = Mathf.MoveTowards(
            currentFollowSpeed,
            desiredSpeed,
            Mathf.Max(0f, changeRate) * Time.deltaTime
        );

        currentFollowSpeed = Mathf.Clamp(
            currentFollowSpeed,
            0f,
            maximumSpeed
        );

        // Stop at the edge of the stopping zone
        // instead of overshooting the target.
        float destinationX =
            target.x -
            Mathf.Sign(difference) * stoppingDistance;

        float candidateX = Mathf.MoveTowards(
            attachedPosition.x,
            destinationX,
            currentFollowSpeed * Time.deltaTime
        );

        if (Mathf.Abs(
            candidateX - attachedPosition.x) < 0.00001f)
        {
            currentState = insideLight
                ? "Idle"
                : "Seeking Light";

            return;
        }

        // Only move across valid shadow surfaces.
        if (TryWalk(
            candidateX,
            attachmentPoint.y,
            target,
            out Vector2 walkingPosition))
        {
            float movementX =
                walkingPosition.x -
                attachedPosition.x;

            if (Mathf.Abs(movementX) > 0.00001f)
            {
                FacingDirection =
                    Mathf.Sign(movementX);

                // Actual movement relative to
                // the supporting shadow.
                CurrentMoveSpeed =
                    Mathf.Abs(movementX) /
                    Mathf.Max(Time.deltaTime, 0.0001f);
            }

            MoveCat(walkingPosition);
            SaveSafePosition();

            if (!insideLight)
            {
                currentState = "Seeking Light";
            }
            else if (CurrentMoveSpeed >= maximumSpeed * 0.6f)
            {
                currentState = "Running";
            }
            else
            {
                currentState = "Walking";
            }
        }
        else
        {
            // Do not accumulate movement speed
            // against a blocked platform edge.
            ResetFollowSpeed();

            currentState = "At Edge";
        }
    }

    void ResetFollowSpeed()
    {
        currentFollowSpeed = 0f;
        desiredSpeed = 0f;
        CurrentMoveSpeed = 0f;
    }

    // ==========================================
    // FLASHLIGHT TARGET
    // ==========================================



    bool IsInsideWindow(
        PolygonCollider2D boundary,
        Vector3 worldPoint)
    {
        if (boundary == null)
            return false;

        Vector3 localPoint =
            boundary.transform.InverseTransformPoint(worldPoint);

        Vector2 point =
            new Vector2(localPoint.x, localPoint.y)
            - boundary.offset;

        for (int path = 0; path < boundary.pathCount; path++)
        {
            Vector2[] polygon = boundary.GetPath(path);
            bool inside = false;

            for (int i = 0, j = polygon.Length - 1;
                 i < polygon.Length;
                 j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];

                if ((a.y > point.y) != (b.y > point.y))
                {
                    float intersectionX =
                        (b.x - a.x) * (point.y - a.y)
                        / (b.y - a.y) + a.x;

                    if (point.x < intersectionX)
                        inside = !inside;
                }
            }

            if (inside)
                return true;
        }

        return false;
    }

    bool TryGetWindowHit(
        PolygonCollider2D boundary,
        Ray lightRay,
        out float distance)
    {
        distance = 0f;

        if (boundary == null)
            return false;

        Plane windowPlane = new Plane(
            boundary.transform.forward,
            boundary.transform.position
        );

        if (!windowPlane.Raycast(lightRay, out distance))
            return false;

        if (distance > flashlight.range)
            return false;

        Vector3 hitPoint = lightRay.GetPoint(distance);

        return IsInsideWindow(boundary, hitPoint);
    }

    public bool GetFlashlightTarget(out Vector3 target)
    {
        target = Vector3.zero;

        if (flashlight == null ||
            shadowPlane == null ||
            windowBoundary == null ||
            !flashlight.isActiveAndEnabled)
        {
            return false;
        }

        Ray lightRay = new Ray(
            flashlight.transform.position,
            flashlight.transform.forward
        );

        // Check the current window.
        if (!TryGetWindowHit(
            windowBoundary,
            lightRay,
            out float currentDistance))
        {
            return false;
        }

        // Check whether the other window is closer.
        if (TryGetWindowHit(
            otherWindowBoundary,
            lightRay,
            out float otherDistance))
        {
            if (otherDistance < currentDistance)
                return false;
        }

        Vector3 worldTarget =
            lightRay.GetPoint(currentDistance);

        target = shadowPlane.InverseTransformPoint(
            worldTarget
        );

        return true;
    }



    // ==========================================
    // INITIAL PLATFORM ATTACHMENT
    // ==========================================

    bool FindSupportingShadow()
    {
        // Assign the specified starting platform once.
        if (!initialPlatformAssigned &&
            initialSupportingShadow != null)
        {
            if (!IsValidPlatform(initialSupportingShadow))
                return false;

            if (!initialSupportingShadow.TryGetSurfacePoint(
                initialPlatformPosition,
                out Vector2 initialSurface))
            {
                return false;
            }

            supportingShadow = initialSupportingShadow;
            normalizedX = initialPlatformPosition;

            MoveCat(SurfaceToCatPosition(initialSurface));

            initialPlatformAssigned = true;

            SaveSafePosition();

            return true;
        }

        Vector2 planePosition = GetPlanePosition();

        float currentX = planePosition.x;

        float feetY =
            planePosition.y - feetOffset;

        float closestDistance =
            float.PositiveInfinity;

        ShadowProjection bestShadow = null;

        foreach (ShadowProjection shadow in
                 ShadowProjection.ActiveShadows)
        {
            if (!IsValidPlatform(shadow))
                continue;

            if (!shadow.TryGetSurfaceY(
                currentX,
                out float surfaceY))
            {
                continue;
            }

            float distance =
                Mathf.Abs(surfaceY - feetY);

            if (distance > supportSearchDistance)
                continue;

            Vector2 surfacePoint =
                new Vector2(currentX, surfaceY);

            if (IsSurfaceBlocked(
                shadow,
                surfacePoint))
            {
                continue;
            }

            if (distance < closestDistance)
            {
                closestDistance = distance;
                bestShadow = shadow;
            }
        }

        if (bestShadow == null)
            return false;

        supportingShadow = bestShadow;

        normalizedX =
            supportingShadow.GetNormalizedX(currentX);

        return true;
    }

    // ==========================================
    // WALKING AND RUNNING
    // ==========================================

    bool TryWalk(
        float candidateX,
        float currentSurfaceY,
        Vector3 flashlightTarget,
        out Vector2 walkingPosition)
    {
        walkingPosition = Vector2.zero;

        // Prefer the current platform.
        if (TryGetWalkPosition(
            supportingShadow,
            candidateX,
            currentSurfaceY,
            out walkingPosition))
        {
            normalizedX =
                supportingShadow.GetNormalizedX(
                    candidateX
                );

            return true;
        }

        ShadowProjection bestShadow = null;
        Vector2 bestPosition = Vector2.zero;

        float bestScore =
            float.PositiveInfinity;

        Vector2 aimPoint = new Vector2(
            flashlightTarget.x,
            flashlightTarget.y
        );

        // Search connected platforms.
        foreach (ShadowProjection shadow in
                 ShadowProjection.ActiveShadows)
        {
            if (!IsValidPlatform(shadow))
                continue;

            if (shadow == supportingShadow)
                continue;

            if (!supportingShadow.IsConnectedTo(
             shadow, walkConnectionTolerance))
            {
                continue;
            }

            if (!TryGetWalkPosition(
                shadow,
                candidateX,
                currentSurfaceY,
                out Vector2 candidatePosition))
            {
                continue;
            }

            float score = Vector2.Distance(
                aimPoint,
                candidatePosition
            );

            if (score < bestScore)
            {
                bestScore = score;
                bestShadow = shadow;
                bestPosition = candidatePosition;
            }
        }

        if (bestShadow == null)
            return false;

        supportingShadow = bestShadow;

        normalizedX =
            supportingShadow.GetNormalizedX(candidateX);

        walkingPosition = bestPosition;

        return true;
    }

    bool TryGetWalkPosition(
        ShadowProjection shadow,
        float candidateX,
        float currentSurfaceY,
        out Vector2 walkingPosition)
    {
        walkingPosition = Vector2.zero;

        if (!IsValidPlatform(shadow))
            return false;

        float margin = Mathf.Min(
            edgeMargin,
            shadow.ShadowWidth * 0.25f
        );

        if (candidateX < shadow.MinX + margin ||
            candidateX > shadow.MaxX - margin)
        {
            return false;
        }

        if (!shadow.TryGetSurfaceY(
            candidateX,
            out float surfaceY))
        {
            return false;
        }

        float heightDifference =
            surfaceY - currentSurfaceY;

        if (heightDifference > maxStepUp ||
            heightDifference < -maxStepDown)
        {
            return false;
        }

        Vector2 surfacePoint =
            new Vector2(candidateX, surfaceY);

        // Walking outside the light is allowed.
        walkingPosition =
            SurfaceToCatPosition(surfacePoint);

        return true;
    }

    // ==========================================
    // INTENTIONAL JUMP DETECTION
    // ==========================================

    bool TryStartJump(
     Vector3 flashlightTarget,
     Vector2 currentSurface)
    {
        // Cat must be illuminated before jumping.
        if (!IsPointInsideLight(transform.position) ||
            !IsWithinShadowControlRange())
        {
            ResetJumpIntention();
            return false;
        }

        ShadowProjection bestShadow = null;

        Vector2 bestLandingPoint =
            Vector2.zero;

        float bestScore =
            float.PositiveInfinity;

        Vector2 aimPoint = new Vector2(
            flashlightTarget.x,
            flashlightTarget.y
        );

        float currentAimDistance =
            Vector2.Distance(
                aimPoint,
                SurfaceToCatPosition(currentSurface)
            );

        foreach (ShadowProjection shadow in
                 ShadowProjection.ActiveShadows)
        {
            if (!IsValidPlatform(shadow))
                continue;

            if (shadow == supportingShadow)
                continue;

            // Allow jumping across small gaps.
            if (!supportingShadow.IsConnectedTo(
                shadow,
                jumpConnectionTolerance))
            {
                continue;
            }

            float margin = Mathf.Min(
                landingMargin,
                shadow.ShadowWidth * 0.25f
            );

            float left = shadow.MinX + margin;
            float right = shadow.MaxX - margin;

            int samples = Mathf.Max(
                2,
                landingSearchSamples
            );

            for (int i = 0; i <= samples + 1; i++)
            {
                float landingX;

                if (i == samples + 1)
                {
                    landingX = Mathf.Clamp(
                        flashlightTarget.x,
                        left,
                        right
                    );
                }
                else
                {
                    landingX = Mathf.Lerp(
                        left,
                        right,
                        (float)i / samples
                    );
                }

                if (!shadow.TryGetSurfaceY(
                    landingX,
                    out float landingY))
                {
                    continue;
                }

                Vector2 landingPoint =
                    new Vector2(
                        landingX,
                        landingY
                    );

                float horizontalDistance =
                    Mathf.Abs(
                        landingX - currentSurface.x
                    );

                float heightDifference =
                    landingY - currentSurface.y;

                if (horizontalDistance >
                    maxJumpDistance)
                {
                    continue;
                }

                if (heightDifference >
                    maxJumpHeight)
                {
                    continue;
                }

                if (heightDifference <
                    -maxDropHeight)
                {
                    continue;
                }

                bool platformsTouch =
                    supportingShadow.IsConnectedTo(shadow, 0.001f);

                bool similarHeight =
                    Mathf.Abs(heightDifference) <
                        minimumJumpHeightDifference ||
                         (heightDifference <= maxStepUp &&
                             heightDifference >= -maxStepDown);

                // Prefer walking when platforms touch
                // and have a similar surface height.
                if (platformsTouch && similarHeight)
                {
                    continue;
                }

                if (IsSurfaceBlocked(
                    shadow,
                    landingPoint))
                {
                    continue;
                }

                Vector2 landingPosition =
                    SurfaceToCatPosition(landingPoint);

                // A new intentional jump requires
                // an illuminated destination.
                if (!IsPointInsideLight(
                        ToWorld(landingPoint)) ||
                    !IsPointInsideLight(
                        ToWorld(landingPosition)))
                {
                    continue;
                }

                float aimDistance =
                    Vector2.Distance(
                        aimPoint,
                        landingPosition
                    );

                if (aimDistance > jumpAimRadius)
                    continue;

                if (aimDistance >= currentAimDistance)
                    continue;

                float score =
                    aimDistance +
                    horizontalDistance * 0.05f;

                if (score < bestScore)
                {
                    bestScore = score;
                    bestShadow = shadow;
                    bestLandingPoint = landingPoint;
                }
            }
        }

        if (bestShadow == null)
        {
            ResetJumpIntention();
            return false;
        }

        if (pendingJumpShadow != bestShadow)
        {
            pendingJumpShadow = bestShadow;
            pendingJumpTime = 0f;
        }

        pendingJumpTime += Time.deltaTime;

        currentState = "Aiming To Jump";

        if (pendingJumpTime < jumpAimHoldTime)
            return false;

        BeginJump(
            bestShadow,
            bestLandingPoint
        );

        ResetJumpIntention();

        return true;
    }

    void ResetJumpIntention()
    {
        pendingJumpShadow = null;
        pendingJumpTime = 0f;
    }

    // ==========================================
    // BLOCKED SURFACE DETECTION
    // ==========================================

    bool IsSurfaceBlocked(
     ShadowProjection targetShadow,
     Vector2 surfacePoint)
    {
        foreach (ShadowProjection other in
                 ShadowProjection.ActiveShadows)
        {
            if (other == targetShadow ||
                !IsValidPlatform(other))
            {
                continue;
            }

            if (other.TryGetSurfaceY(
                surfacePoint.x,
                out float otherY))
            {
                float heightDifference =
                    otherY - surfacePoint.y;

                if (heightDifference > 0.05f &&
                    heightDifference < overheadClearance)
                {
                    return true;
                }
            }
        }

        return false;
    }

    // ==========================================
    // BEGIN JUMP
    // ==========================================

    void BeginJump(
        ShadowProjection targetShadow,
        Vector2 landingPoint)
    {
        SaveSafePosition();
        ResetFollowSpeed();

        jumpStart = GetPlanePosition();

        jumpTargetShadow = targetShadow;

        jumpTargetNormalizedX =
            targetShadow.GetNormalizedX(
                landingPoint.x
            );

        jumpElapsed = 0f;

        isJumping = true;
        isFalling = false;

        float direction =
            landingPoint.x - jumpStart.x;

        if (Mathf.Abs(direction) > 0.001f)
        {
            FacingDirection =
                Mathf.Sign(direction);
        }

        currentState = "Jumping";
    }

    // ==========================================
    // UPDATE JUMP
    // ==========================================

    void UpdateJump()
    {
        if (!TryGetValidLanding(
            jumpTargetShadow,
            jumpTargetNormalizedX,
            out Vector2 landingPosition))
        {
            BeginFall();
            return;
        }

        float duration =
            Mathf.Max(0.01f, jumpDuration);

        jumpElapsed += Time.deltaTime;

        float t = Mathf.Clamp01(
            jumpElapsed / duration
        );

        Vector2 nextPosition = Vector2.Lerp(
            jumpStart,
            landingPosition,
            t
        );

        nextPosition.y +=
            4f * jumpArcHeight * t * (1f - t);

        // Continue jumping even when the
        // flashlight moves away.
        MoveCat(nextPosition);

        currentState = "Jumping";

        if (t >= 1f)
        {
            FinishLanding(
                jumpTargetShadow,
                jumpTargetNormalizedX,
                landingPosition
            );
        }
    }

    bool TryGetValidLanding(
        ShadowProjection shadow,
        float landingNormalizedX,
        out Vector2 landingPosition)
    {
        landingPosition = Vector2.zero;

        if (!IsValidPlatform(shadow))
            return false;

        if (!shadow.TryGetSurfacePoint(
            landingNormalizedX,
            out Vector2 surfacePoint))
        {
            return false;
        }

        if (IsSurfaceBlocked(
            shadow,
            surfacePoint))
        {
            return false;
        }

        landingPosition =
            SurfaceToCatPosition(surfacePoint);

        float horizontalDistance =
            Mathf.Abs(
                landingPosition.x - jumpStart.x
            );

        float heightDifference =
            landingPosition.y - jumpStart.y;

        if (horizontalDistance > maxJumpDistance ||
            heightDifference > maxJumpHeight ||
            heightDifference < -maxDropHeight)
        {
            return false;
        }

        // Landing outside the light is allowed.
        return true;
    }

    // ==========================================
    // FALLING
    // ==========================================

    void BeginFall()
    {
        ResetFollowSpeed();

        isJumping = false;
        isFalling = true;

        fallVelocity = 0f;
        fallElapsed = 0f;

        jumpTargetShadow = null;
        recoveryShadow = null;

        ResetJumpIntention();

        FindRecoveryPlatform();

        currentState = "Falling";
    }

    void UpdateFall()
    {
        fallElapsed += Time.deltaTime;

        if (fallElapsed > maxFallTime)
        {
            ResetToLastSafePosition();
            return;
        }

        Vector2 currentPosition = GetPlanePosition();

        // Revalidate moving recovery platforms.
        if (!TryGetRecoveryPosition(
            out Vector2 recoveryPosition))
        {
            FindRecoveryPlatform();
        }

        float nextX = currentPosition.x;

        if (TryGetRecoveryPosition(
            out recoveryPosition))
        {
            nextX = Mathf.MoveTowards(
                currentPosition.x,
                recoveryPosition.x,
                airMoveSpeed * Time.deltaTime
            );
        }

        fallVelocity = Mathf.Min(
            fallVelocity +
            fallGravity * Time.deltaTime,
            maxFallSpeed
        );

        float nextY =
            currentPosition.y -
            fallVelocity * Time.deltaTime;

        Vector2 nextPosition =
            new Vector2(nextX, nextY);

        if (TryFindCrossedSurface(
            currentPosition,
            nextPosition,
            out ShadowProjection landingShadow,
            out Vector2 landingPosition))
        {
            FinishLanding(
                landingShadow,
                landingShadow.GetNormalizedX(
                    landingPosition.x
                ),
                landingPosition
            );

            return;
        }

        MoveCat(nextPosition);

        currentState = "Falling";
    }

    // ==========================================
    // RECOVERY PLATFORM SEARCH
    // ==========================================

    void FindRecoveryPlatform()
    {
        recoveryShadow = null;

        Vector2 currentPosition = GetPlanePosition();

        float bestScore =
            float.PositiveInfinity;

        foreach (ShadowProjection shadow in
                 ShadowProjection.ActiveShadows)
        {
            if (!IsValidPlatform(shadow))
                continue;

            float margin = Mathf.Min(
                landingMargin,
                shadow.ShadowWidth * 0.25f
            );

            float left = shadow.MinX + margin;
            float right = shadow.MaxX - margin;

            int samples = Mathf.Max(
                2,
                landingSearchSamples
            );

            for (int i = 0; i <= samples + 1; i++)
            {
                float x;

                if (i == samples + 1)
                {
                    x = Mathf.Clamp(
                        currentPosition.x,
                        left,
                        right
                    );
                }
                else
                {
                    x = Mathf.Lerp(
                        left,
                        right,
                        (float)i / samples
                    );
                }

                if (!shadow.TryGetSurfaceY(
                    x,
                    out float y))
                {
                    continue;
                }

                Vector2 surfacePoint =
                    new Vector2(x, y);

                if (IsSurfaceBlocked(
                    shadow,
                    surfacePoint))
                {
                    continue;
                }

                Vector2 candidate =
                    SurfaceToCatPosition(
                        surfacePoint
                    );

                float horizontalDistance =
                    Mathf.Abs(
                        candidate.x -
                        currentPosition.x
                    );

                float verticalDistance =
                    currentPosition.y -
                    candidate.y;

                // Recovery must be below the cat.
                if (verticalDistance < 0f)
                    continue;

                if (horizontalDistance >
                    recoverySearchDistance)
                {
                    continue;
                }

                float gravity =
                    Mathf.Max(0.01f, fallGravity);

                float speedLimit =
                    Mathf.Max(0.01f, maxFallSpeed);

                float initialSpeed =
                    Mathf.Min(fallVelocity, speedLimit);

                float timeToMaxSpeed =
                    (speedLimit - initialSpeed) /
                    gravity;

                float distanceToMaxSpeed =
                    initialSpeed * timeToMaxSpeed +
                    0.5f * gravity *
                    timeToMaxSpeed * timeToMaxSpeed;

                float timeAvailable;

                if (verticalDistance <=
                    distanceToMaxSpeed)
                {
                    timeAvailable =
                        (
                            Mathf.Sqrt(
                                initialSpeed *
                                initialSpeed +
                                2f * gravity *
                                verticalDistance
                            ) - initialSpeed
                        ) / gravity;
                }
                else
                {
                    timeAvailable =
                        timeToMaxSpeed +
                        (verticalDistance -
                         distanceToMaxSpeed) /
                        speedLimit;
                }

                float reachableDistance =
                    airMoveSpeed * timeAvailable;

                if (horizontalDistance >
                    reachableDistance + 0.02f)
                {
                    continue;
                }

                float score = Vector2.Distance(
                    currentPosition,
                    candidate
                );

                // Prefer the original platform
                // when distances are nearly equal.
                if (shadow == lastSafeShadow)
                {
                    score -= 0.05f;
                }

                if (score < bestScore)
                {
                    bestScore = score;

                    recoveryShadow = shadow;

                    recoveryNormalizedX =
                        shadow.GetNormalizedX(x);
                }
            }
        }
    }

    bool TryGetRecoveryPosition(
        out Vector2 recoveryPosition)
    {
        recoveryPosition = Vector2.zero;

        if (!IsValidPlatform(recoveryShadow))
            return false;

        if (!recoveryShadow.TryGetSurfacePoint(
            recoveryNormalizedX,
            out Vector2 surfacePoint))
        {
            return false;
        }

        if (IsSurfaceBlocked(
            recoveryShadow,
            surfacePoint))
        {
            return false;
        }

        recoveryPosition =
            SurfaceToCatPosition(surfacePoint);

        if (recoveryPosition.y >
            GetPlanePosition().y + 0.01f)
        {
            return false;
        }

        if (Mathf.Abs(
            recoveryPosition.x - GetPlanePosition().x
            ) > recoverySearchDistance)
        {
            return false;
        }

        return true;
    }

    // ==========================================
    // FALLING LANDING DETECTION
    // ==========================================

    bool TryFindCrossedSurface(
        Vector2 previousPosition,
        Vector2 nextPosition,
        out ShadowProjection landingShadow,
        out Vector2 landingPosition)
    {
        landingShadow = null;
        landingPosition = Vector2.zero;

        float highestSurface =
            float.NegativeInfinity;

        foreach (ShadowProjection shadow in
                 ShadowProjection.ActiveShadows)
        {
            if (!IsValidPlatform(shadow))
                continue;

            if (!shadow.TryGetSurfaceY(
                nextPosition.x,
                out float surfaceY))
            {
                continue;
            }

            Vector2 surfacePoint =
                new Vector2(
                    nextPosition.x,
                    surfaceY
                );

            if (IsSurfaceBlocked(
                shadow,
                surfacePoint))
            {
                continue;
            }

            Vector2 candidate =
                SurfaceToCatPosition(surfacePoint);

            bool crossedSurface =
                previousPosition.y >=
                    candidate.y - 0.01f &&
                nextPosition.y <= candidate.y;

            if (!crossedSurface)
                continue;

            if (candidate.y > highestSurface)
            {
                highestSurface = candidate.y;
                landingShadow = shadow;
                landingPosition = candidate;
            }
        }

        return landingShadow != null;
    }

    // ==========================================
    // FINISH LANDING
    // ==========================================

    void FinishLanding(
        ShadowProjection shadow,
        float landingNormalizedX,
        Vector2 landingPosition)
    {
        supportingShadow = shadow;

        normalizedX = landingNormalizedX;

        jumpTargetShadow = null;
        recoveryShadow = null;

        isJumping = false;
        isFalling = false;

        jumpElapsed = 0f;
        fallElapsed = 0f;
        fallVelocity = 0f;

        ResetFollowSpeed();
        ResetJumpIntention();

        nextJumpTime =
            Time.time + jumpCooldown;

        MoveCat(landingPosition);
        SaveSafePosition();

        currentState = "Landed";
    }

    // ==========================================
    // SAFE POSITION
    // ==========================================

    void SaveSafePosition()
    {
        if (!IsValidPlatform(supportingShadow))
            return;

        lastSafeShadow = supportingShadow;

        lastSafeNormalizedX = normalizedX;

        lastSafePosition = GetPlanePosition();
    }

    void ResetToLastSafePosition()
    {
        ResetFollowSpeed();

        isJumping = false;
        isFalling = false;

        jumpTargetShadow = null;
        recoveryShadow = null;

        jumpElapsed = 0f;
        fallElapsed = 0f;
        fallVelocity = 0f;

        ResetJumpIntention();

        nextJumpTime =
            Time.time + jumpCooldown;

        // Prefer the current position of
        // the last safe platform.
        if (IsValidPlatform(lastSafeShadow) &&
            lastSafeShadow.TryGetSurfacePoint(
                lastSafeNormalizedX,
                out Vector2 surfacePoint) &&
            !IsSurfaceBlocked(
                lastSafeShadow,
                surfacePoint))
        {
            supportingShadow = lastSafeShadow;

            normalizedX = lastSafeNormalizedX;

            MoveCat(
                SurfaceToCatPosition(surfacePoint)
            );

            SaveSafePosition();
        }
        else
        {
            supportingShadow = null;

            MoveCat(lastSafePosition);
        }

        currentState = "Recovered";
    }

    // ==========================================
    // PLATFORM VALIDATION
    // ==========================================

    bool IsValidPlatform(ShadowProjection shadow)
    {
        if (shadow == null ||
            !shadow.HasValidShadow ||
            shadow.flashlight != flashlight)
        {
            return false;
        }

        if (shadowPlane == null)
            return false;

        if (!shadow.transform.IsChildOf(
            shadowPlane))
        {
            return false;
        }

        return (shadowLayer.value &
            (1 << shadow.gameObject.layer)) != 0;
    }

    // ==========================================
    // LIGHT DETECTION
    // ==========================================

    bool IsPointInsideLight(Vector3 point)
    {
        if (flashlight == null ||
            !flashlight.isActiveAndEnabled)
        {
            return false;
        }

        Vector3 toPoint =
            point -
            flashlight.transform.position;

        if (toPoint.magnitude >
            flashlight.range)
        {
            return false;
        }

        float angle = Vector3.Angle(
            flashlight.transform.forward,
            toPoint
        );

        return angle <=
            flashlight.spotAngle * 0.5f;
    }

    // ==========================================
    // POSITION HELPERS
    // ==========================================
    Vector2 GetPlanePosition()
    {
        Vector3 localPosition =
            shadowPlane.InverseTransformPoint(
                transform.position
            );

        return new Vector2(
            localPosition.x,
            localPosition.y
        );
    }

    bool UsesWorldXY()
    {
        return Vector3.Dot(
            shadowPlane.forward,
            Vector3.forward
        ) > 0.999f;
    }
    Vector2 SurfaceToCatPosition(Vector2 surface)
    {
        return new Vector2(
            surface.x,
            surface.y +
            feetOffset +
            surfaceOffset
        );
    }

    Vector3 ToWorld(Vector2 position)
    {
        return shadowPlane.TransformPoint(
            new Vector3(
                position.x,
                position.y,
                0f
            )
        );
    }

    void MoveCat(Vector2 position)
    {
        Vector3 worldPosition = ToWorld(position);

        if (rb.simulated && UsesWorldXY())
        {
            rb.position = new Vector2(
                worldPosition.x,
                worldPosition.y
            );
        }

        transform.position = worldPosition;

        FreezeCat();
    }

    void FreezeCat()
    {
        if (rb == null || !rb.simulated)
            return;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }
    bool IsWithinShadowControlRange()
    {
        if (flashlight == null)
            return false;

        FlashlightToggle settings =
            flashlight.GetComponent<FlashlightToggle>();

        if (settings == null)
            return false;

        float distance = Vector3.Distance(
            flashlight.transform.position,
            transform.position
        );

        float effectiveRange =
            settings.shadowControlRange -
            settings.shadowFadeDistance * 0.5f;

        return distance <= effectiveRange;
    }

    public bool AttachToTransitionPlatform(
    ShadowProjection platform,
    Transform marker)
    {
        if (!IsValidPlatform(platform) ||
            marker == null)
        {
            return false;
        }

        Vector3 localMarker =
            shadowPlane.InverseTransformPoint(
                marker.position
            );

        float margin = Mathf.Min(
            edgeMargin,
            platform.ShadowWidth * 0.25f
         );

        float x = Mathf.Clamp(
            localMarker.x,
            platform.MinX + margin,
            platform.MaxX - margin
        );

        if (!platform.TryGetSurfaceY(
            x,
            out float surfaceY))
        {
            return false;
        }

        supportingShadow = platform;

        normalizedX = platform.GetNormalizedX(x);

        initialPlatformAssigned = true;

        isJumping = false;
        isFalling = false;
        isChasing = false;

        MoveCat(
            SurfaceToCatPosition(
                new Vector2(x, surfaceY)
            )
        );

        SaveSafePosition();

        return true;
    }
}