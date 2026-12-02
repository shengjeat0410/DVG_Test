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
    public float depthBehindWall = 1f;
    public float verticalOffset = 0f;
    public float horizontalOffset = 0f;

    void LateUpdate()
    {
        if (flashlight == null ||
            catVisual == null ||
            shadowPlane == null ||
            catCollider == null ||
            feetAnchor == null)
            return;

        if (!flashlight.isActiveAndEnabled)
            return;

        Vector3 lightPosition =
            flashlight.transform.position;

        Vector3 targetPoint = new Vector3(
            catCollider.bounds.center.x + horizontalOffset,
            catCollider.bounds.min.y + verticalOffset,
            shadowPlane.position.z - 0.02f);

        Vector3 direction =
            targetPoint - lightPosition;

        if (Mathf.Abs(direction.z) < 0.0001f)
            return;

        float targetZ =
            shadowPlane.position.z + depthBehindWall;

        float t =
            (targetZ - lightPosition.z) / direction.z;

        if (t <= 0f)
            return;

        Vector3 desiredFeetPosition =
            lightPosition + direction * t;

        Vector3 correction =
            desiredFeetPosition - feetAnchor.position;

        catVisual.position += correction;
    }
}