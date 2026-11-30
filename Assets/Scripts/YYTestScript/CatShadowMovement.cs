
using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class CatShadowMovement : MonoBehaviour
{
    [Header("References")]
    public Light flashlight;
    public Transform shadowPlane;

    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float stopDistance = 0.3f;

    [Header("Shadow Attachment")]
    public LayerMask shadowLayer;
    public float supportSearchDistance = 1f;
    public float maxStepUp = 0.1f;
    public float maxStepDown = 0.1f;
    public float edgeMargin = 0.05f;
    public float surfaceOffset = 0.01f;

    [Header("Jump Settings")]
    public float maxJumpDistance = 2f;
    public float maxJumpHeight = 1.5f;
    public float maxDropHeight = 1.5f;
    public float jumpArcHeight = 0.8f;
    public float jumpDuration = 0.6f;
    public float landingMargin = 0.05f;
    public float connectionTolerance = 0.001f;
    public float jumpCooldown = 0.25f;

    [Header("Jump Intention")]
    public float jumpAimRadius = 0.35f;
    public float jumpAimHoldTime = 0.2f;
    public float minimumJumpHeightDifference = 0.2f;

    [Range(5, 50)]
    public int landingSearchSamples = 20;

    [Header("Cat Shadow Appearance")]
    public Color shadowColor =
        new Color32(16, 24, 39, 255);

    [Range(0f, 0.99f)]
    public float solidAreaRatio = 0.75f;

    [Header("Runtime Debug")]
    [SerializeField]
    private ShadowProjection supportingShadow;

    [SerializeField]
    private ShadowProjection jumpTargetShadow;

    [SerializeField]
    private ShadowProjection pendingJumpShadow;

    [SerializeField]
    private float pendingJumpTime;

    [SerializeField]
    private bool isJumping;

    [SerializeField]
    private string currentState = "Idle";
    public string CurrentState => currentState;

    private Rigidbody2D rb;
    private Collider2D catCollider;
    private Renderer[] catRenderers;
    private MaterialPropertyBlock propertyBlock;

    private float normalizedX;
    private float feetOffset;

    private Vector2 jumpStart;
    private float jumpTargetNormalizedX;
    private float jumpElapsed;
    private float nextJumpTime;

    // ==========================================
    // INITIALIZATION
    // ==========================================

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        catCollider = GetComponent<Collider2D>();

        catRenderers =
            GetComponentsInChildren<Renderer>();

        propertyBlock =
            new MaterialPropertyBlock();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        rb.useFullKinematicContacts = false;

        rb.interpolation =
            RigidbodyInterpolation2D.None;

        feetOffset =
            transform.position.y -
            catCollider.bounds.min.y;
    }

    // ==========================================
    // MAIN UPDATE
    // ==========================================

    void LateUpdate()
    {
        if (flashlight == null ||
            !flashlight.isActiveAndEnabled ||
            shadowPlane == null)
        {
            FreezeCat();
            ResetJumpIntention();
            SetVisibility(false);

            currentState = "Light Off";
            return;
        }

        UpdateShaderProperties();

        // Freeze when the cat is outside the light.
        if (!IsPointInsideLight(transform.position))
        {
            FreezeCat();
            ResetJumpIntention();

            SetVisibility(
                Vector3.Distance(
                    transform.position,
                    flashlight.transform.position
                ) <= flashlight.range
            );

            currentState = "Frozen";
            return;
        }

        SetVisibility(true);

        // Continue an existing jump.
        if (isJumping)
        {
            UpdateJump();
            return;
        }

        // Find the initial supporting shadow.
        if (!IsValidPlatform(supportingShadow))
        {
            if (!FindSupportingShadow())
            {
                FreezeCat();
                ResetJumpIntention();
                SetVisibility(false);

                currentState = "No Support";
                return;
            }
        }

        // Follow the current supporting shadow.
        if (!supportingShadow.TryGetSurfacePoint(
            normalizedX,
            out Vector2 attachmentPoint))
        {
            FreezeCat();
            ResetJumpIntention();
            SetVisibility(false);

            currentState = "No Surface";
            return;
        }

        Vector2 attachedPosition =
            SurfaceToCatPosition(attachmentPoint);

        if (!IsPointInsideLight(
                ToWorld(attachedPosition)) ||
            !IsPointInsideLight(
                ToWorld(attachmentPoint)))
        {
            FreezeCat();
            ResetJumpIntention();
            SetVisibility(false);

            currentState = "Support Outside Light";
            return;
        }

        MoveCat(attachedPosition);

        currentState = "Idle";

        // Find the flashlight's target on the wall.
        if (!GetFlashlightTarget(out Vector3 target))
        {
            ResetJumpIntention();
            return;
        }

        // Check for intentional jumping.
        if (Time.time >= nextJumpTime)
        {
            if (TryStartJump(
                target,
                attachmentPoint))
            {
                return;
            }

            // Remain on the current platform
            // while confirming jump intention.
            if (pendingJumpShadow != null)
            {
                currentState = "Aiming To Jump";
                return;
            }
        }
        else
        {
            ResetJumpIntention();
        }

        // Normal horizontal walking.
        float difference =
            target.x - attachedPosition.x;

        if (Mathf.Abs(difference) <= stopDistance)
            return;

        float candidateX = Mathf.MoveTowards(
            attachedPosition.x,
            target.x,
            moveSpeed * Time.deltaTime
        );

        if (TryWalk(
            candidateX,
            attachmentPoint.y,
            target,
            out Vector2 walkingPosition))
        {
            MoveCat(walkingPosition);

            currentState = "Walking";
        }
        else
        {
            currentState = "At Edge";
        }
    }

    // ==========================================
    // FLASHLIGHT TARGET
    // ==========================================

    bool GetFlashlightTarget(out Vector3 target)
    {
        target = Vector3.zero;

        Plane wallPlane = new Plane(
            shadowPlane.forward,
            shadowPlane.position
        );

        Ray lightRay = new Ray(
            flashlight.transform.position,
            flashlight.transform.forward
        );

        if (!wallPlane.Raycast(
            lightRay,
            out float distance))
        {
            return false;
        }

        target = lightRay.GetPoint(distance);

        return true;
    }

    // ==========================================
    // INITIAL PLATFORM ATTACHMENT
    // ==========================================

    bool FindSupportingShadow()
    {
        float currentX = transform.position.x;

        float feetY =
            transform.position.y - feetOffset;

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

            if (!IsPointInsideLight(
                ToWorld(surfacePoint)))
            {
                continue;
            }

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
            supportingShadow.GetNormalizedX(
                currentX
            );

        return true;
    }

    // ==========================================
    // WALKING
    // ==========================================

    bool TryWalk(
        float candidateX,
        float currentSurfaceY,
        Vector3 flashlightTarget,
        out Vector2 walkingPosition)
    {
        walkingPosition = Vector2.zero;

        // PRIORITY 1:
        // Remain on the current supporting shadow.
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

        // PRIORITY 2:
        // Only consider another platform when
        // the current platform cannot be walked on.
        ShadowProjection bestShadow = null;

        Vector2 bestPosition = Vector2.zero;

        float bestScore =
            float.PositiveInfinity;

        Vector2 aimPoint = new Vector2(
            flashlightTarget.x,
            flashlightTarget.y
        );

        foreach (ShadowProjection shadow in
                 ShadowProjection.ActiveShadows)
        {
            if (!IsValidPlatform(shadow))
                continue;

            if (shadow == supportingShadow)
                continue;

            if (!supportingShadow.IsConnectedTo(
                shadow,
                connectionTolerance))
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

            // Prevent accidental platform switching.
            float aimDistance = Vector2.Distance(
                aimPoint,
                candidatePosition
            );

            if (aimDistance > jumpAimRadius)
                continue;

            if (aimDistance < bestScore)
            {
                bestScore = aimDistance;
                bestShadow = shadow;
                bestPosition = candidatePosition;
            }
        }

        if (bestShadow == null)
            return false;

        supportingShadow = bestShadow;

        normalizedX =
            supportingShadow.GetNormalizedX(
                candidateX
            );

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

        if (IsSurfaceBlocked(
            shadow,
            surfacePoint))
        {
            return false;
        }

        Vector2 candidatePosition =
            SurfaceToCatPosition(surfacePoint);

        if (!IsPointInsideLight(
                ToWorld(candidatePosition)) ||
            !IsPointInsideLight(
                ToWorld(surfacePoint)))
        {
            return false;
        }

        walkingPosition = candidatePosition;

        return true;
    }

    // ==========================================
    // INTENTIONAL JUMP DETECTION
    // ==========================================

    bool TryStartJump(
        Vector3 flashlightTarget,
        Vector2 currentSurface)
    {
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

            // The platforms must physically connect.
            if (!supportingShadow.IsConnectedTo(
                shadow,
                connectionTolerance))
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

            // Search multiple landing positions.
            for (int i = 0; i <= samples + 1; i++)
            {
                float landingX;

                // Also test the exact flashlight aim.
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
                    float t = (float)i / samples;

                    landingX = Mathf.Lerp(
                        left,
                        right,
                        t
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
                        landingX -
                        currentSurface.x
                    );

                float heightDifference =
                    landingY -
                    currentSurface.y;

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

                if (Mathf.Abs(heightDifference) <
                    minimumJumpHeightDifference)
                {
                    continue;
                }

                // Small steps are handled by walking.
                if (heightDifference <= maxStepUp &&
                    heightDifference >= -maxStepDown)
                {
                    continue;
                }

                // Do not land inside a higher shadow.
                if (IsSurfaceBlocked(
                    shadow,
                    landingPoint))
                {
                    continue;
                }

                Vector2 landingPosition =
                    SurfaceToCatPosition(
                        landingPoint
                    );

                if (!IsPointInsideLight(
                        ToWorld(landingPoint)) ||
                    !IsPointInsideLight(
                        ToWorld(landingPosition)))
                {
                    continue;
                }

                // Player must aim near the destination.
                float aimDistance =
                    Vector2.Distance(
                        aimPoint,
                        landingPosition
                    );

                if (aimDistance > jumpAimRadius)
                    continue;

                // Destination must be more intentional
                // than the current standing position.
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

        // No valid intentional destination.
        if (bestShadow == null)
        {
            ResetJumpIntention();
            return false;
        }

        // Start timing a new jump target.
        if (pendingJumpShadow != bestShadow)
        {
            pendingJumpShadow = bestShadow;
            pendingJumpTime = 0f;
        }

        pendingJumpTime += Time.deltaTime;

        currentState = "Aiming To Jump";

        // Require sustained flashlight aim.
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
                if (otherY > surfacePoint.y + 0.05f)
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
        jumpStart = rb.position;

        jumpTargetShadow = targetShadow;

        jumpTargetNormalizedX =
            targetShadow.GetNormalizedX(
                landingPoint.x
            );

        jumpElapsed = 0f;

        isJumping = true;

        currentState = "Jumping";
    }

    // ==========================================
    // UPDATE JUMP
    // ==========================================

    void UpdateJump()
    {
        if (!IsValidPlatform(jumpTargetShadow))
        {
            FreezeCat();

            currentState = "Waiting For Target";
            return;
        }

        // Track the moving landing platform.
        if (!jumpTargetShadow.TryGetSurfacePoint(
            jumpTargetNormalizedX,
            out Vector2 landingPoint))
        {
            FreezeCat();

            currentState = "Waiting For Surface";
            return;
        }

        // Reject a landing surface covered
        // by another higher shadow.
        if (IsSurfaceBlocked(
            jumpTargetShadow,
            landingPoint))
        {
            FreezeCat();

            currentState = "Landing Blocked";
            return;
        }

        Vector2 landingPosition =
            SurfaceToCatPosition(landingPoint);

        float horizontalDistance =
            Mathf.Abs(
                landingPosition.x -
                jumpStart.x
            );

        float heightDifference =
            landingPosition.y -
            jumpStart.y;

        if (horizontalDistance > maxJumpDistance ||
            heightDifference > maxJumpHeight ||
            heightDifference < -maxDropHeight)
        {
            FreezeCat();

            currentState = "Target Out Of Reach";
            return;
        }

        // The target must remain illuminated.
        if (!IsPointInsideLight(
                ToWorld(landingPosition)) ||
            !IsPointInsideLight(
                ToWorld(landingPoint)))
        {
            FreezeCat();

            currentState = "Target Outside Light";
            return;
        }

        float duration =
            Mathf.Max(0.01f, jumpDuration);

        float nextElapsed =
            jumpElapsed + Time.deltaTime;

        float t = Mathf.Clamp01(
            nextElapsed / duration
        );

        Vector2 nextPosition =
            Vector2.Lerp(
                jumpStart,
                landingPosition,
                t
            );

        // Parabolic jump arc.
        float arc =
            4f *
            jumpArcHeight *
            t *
            (1f - t);

        nextPosition.y += arc;

        // Freeze if the next jump position
        // is outside the flashlight.
        if (!IsPointInsideLight(
            ToWorld(nextPosition)))
        {
            FreezeCat();

            currentState = "Jump Frozen";
            return;
        }

        jumpElapsed = nextElapsed;

        MoveCat(nextPosition);

        currentState = "Jumping";

        if (t >= 1f)
        {
            FinishJump(landingPosition);
        }
    }

    // ==========================================
    // LANDING
    // ==========================================

    void FinishJump(Vector2 landingPosition)
    {
        supportingShadow = jumpTargetShadow;

        normalizedX =
            jumpTargetNormalizedX;

        jumpTargetShadow = null;

        isJumping = false;
        jumpElapsed = 0f;

        ResetJumpIntention();

        nextJumpTime =
            Time.time + jumpCooldown;

        MoveCat(landingPosition);

        currentState = "Landed";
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

        if (!shadow.transform.IsChildOf(shadowPlane))
            return false;

        return (shadowLayer.value &
            (1 << shadow.gameObject.layer)) != 0;
    }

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

        if (toPoint.magnitude > flashlight.range)
            return false;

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
        return new Vector3(
            position.x,
            position.y,
            transform.position.z
        );
    }

    void MoveCat(Vector2 position)
    {
        rb.position = position;

        transform.position =
            ToWorld(position);

        FreezeCat();
    }

    void FreezeCat()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    // ==========================================
    // SHADOW APPEARANCE
    // ==========================================

    void UpdateShaderProperties()
    {
        float outerAngle =
            flashlight.spotAngle * 0.5f;

        float innerAngle =
            outerAngle * solidAreaRatio;

        foreach (Renderer rend in catRenderers)
        {
            rend.GetPropertyBlock(propertyBlock);

            propertyBlock.SetVector(
                "_LightPosition",
                flashlight.transform.position
            );

            propertyBlock.SetVector(
                "_LightDirection",
                flashlight.transform.forward
            );

            propertyBlock.SetFloat(
                "_LightRange",
                flashlight.range
            );

            propertyBlock.SetFloat(
                "_InnerAngle",
                innerAngle
            );

            propertyBlock.SetFloat(
                "_OuterAngle",
                outerAngle
            );

            propertyBlock.SetColor(
                "_ShadowColor",
                shadowColor
            );

            rend.SetPropertyBlock(propertyBlock);
        }
    }

    void SetVisibility(bool visible)
    {
        foreach (Renderer rend in catRenderers)
        {
            rend.enabled = visible;
        }
    }
}
