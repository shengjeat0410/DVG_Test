
using UnityEngine;

[DefaultExecutionOrder(150)]
public class CatVisualAlignment : MonoBehaviour
{
    [Header("References")]
    public Light flashlight;
    public Transform catVisual;
    public Transform shadowPlane;
    public Collider2D catCollider;
    public Transform feetAnchor;

    [Header("Visual Settings")]
    [Min(0.01f)]
    public float depthBehindWall = 1f;

    public float verticalOffset = 0f;
    public float horizontalOffset = 0f;

    [Header("Size Settings")]
    public bool maintainShadowSize = true;

    [Min(0.01f)]
    public float catSize = 0.5f;

    [Header("Projection Settings")]
    public float displayOffset = 0.02f;

    [Header("Debug")]
    [SerializeField] private float lightSide;
    [SerializeField] private float projectionScale;
    [SerializeField] private Vector3 desiredFeetPosition;
    [SerializeField] private Vector3 targetFeetOnWindow;

    void LateUpdate()
    {
        if (flashlight == null ||
            catVisual == null ||
            shadowPlane == null ||
            catCollider == null ||
            feetAnchor == null)
        {
            return;
        }

        if (!flashlight.isActiveAndEnabled)
            return;

        Vector3 lightPosition =
            flashlight.transform.position;

        Vector3 planeNormal =
            shadowPlane.forward.normalized;

        Vector3 planePosition =
            shadowPlane.position;

        Vector3 planeRight =
            shadowPlane.right.normalized;

        Vector3 planeUp =
            shadowPlane.up.normalized;

        float signedDistance = Vector3.Dot(
            lightPosition - planePosition,
            planeNormal
        );

        if (Mathf.Abs(signedDistance) < 0.001f)
            return;

        lightSide = Mathf.Sign(signedDistance);

        Vector3 behindDirection =
            -planeNormal * lightSide;

        // Calculate feet without using physics bounds.
        Vector3 colliderFeet =
            catCollider.transform.position;

        BoxCollider2D box =
            catCollider as BoxCollider2D;

        if (box != null)
        {
            float scaleX = Mathf.Abs(
                box.transform.lossyScale.x
            );

            float scaleY = Mathf.Abs(
                box.transform.lossyScale.y
            );

            colliderFeet +=
                planeRight *
                box.offset.x * scaleX;

            colliderFeet +=
                planeUp *
                (box.offset.y - box.size.y * 0.5f)
                * scaleY;
        }

        // Project feet onto the window plane.
        Vector3 targetPoint =
            colliderFeet -
            planeNormal * Vector3.Dot(
                colliderFeet - planePosition,
                planeNormal
            );

        targetPoint +=
            planeRight * horizontalOffset;

        targetPoint +=
            planeUp * verticalOffset;

        targetPoint +=
            planeNormal * lightSide * displayOffset;

        targetFeetOnWindow = targetPoint;

        Vector3 direction =
            targetPoint - lightPosition;

        Vector3 behindPoint =
            planePosition +
            behindDirection * depthBehindWall;

        float denominator =
            Vector3.Dot(direction, planeNormal);

        if (Mathf.Abs(denominator) < 0.0001f)
            return;

        float t = Vector3.Dot(
            behindPoint - lightPosition,
            planeNormal
        ) / denominator;

        if (t <= 1f)
            return;

        desiredFeetPosition =
            lightPosition + direction * t;

        projectionScale = t;

        float finalScale = catSize;

        if (maintainShadowSize)
            finalScale *= projectionScale;

        catVisual.localScale =
            Vector3.one * finalScale;

        Vector3 correction =
            desiredFeetPosition -
            feetAnchor.position;

        catVisual.position += correction;
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying)
            return;

        // Green: intended shadow feet position.
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(
            targetFeetOnWindow, 0.04f
        );

        // Yellow: actual model feet position.
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(
            desiredFeetPosition, 0.04f
        );

        Gizmos.DrawLine(
            targetFeetOnWindow,
            desiredFeetPosition
        );

        // Cyan: projection ray.
        if (flashlight != null)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawLine(
                flashlight.transform.position,
                desiredFeetPosition
            );
        }
    }
}
