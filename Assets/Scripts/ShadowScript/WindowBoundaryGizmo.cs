
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(PolygonCollider2D))]
public class WindowBoundaryGizmo : MonoBehaviour
{
    public Color gizmoColor = Color.cyan;
    public float cornerSize = 0.04f;
    public bool showCorners = true;

    void OnDrawGizmos()
    {
        PolygonCollider2D boundary =
            GetComponent<PolygonCollider2D>();

        if (boundary == null ||
            boundary.pathCount == 0)
            return;

        Gizmos.color = gizmoColor;

        for (int p = 0; p < boundary.pathCount; p++)
        {
            Vector2[] points = boundary.GetPath(p);

            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i] + boundary.offset;

                Vector2 b =
                    points[(i + 1) % points.Length]
                    + boundary.offset;

                Vector3 worldA =
                    transform.TransformPoint(
                        new Vector3(a.x, a.y, 0f));

                Vector3 worldB =
                    transform.TransformPoint(
                        new Vector3(b.x, b.y, 0f));

                Gizmos.DrawLine(worldA, worldB);

                if (showCorners)
                {
                    Gizmos.DrawSphere(
                        worldA, cornerSize);
                }
            }
        }
    }
}
