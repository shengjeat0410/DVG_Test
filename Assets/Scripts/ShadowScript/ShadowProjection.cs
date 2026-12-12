
using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(PolygonCollider2D))]
public class ShadowProjection : MonoBehaviour
{
    [Header("References")]
    public Light flashlight;
    public GameObject sourceRoot;
    public MeshFilter sourceObject;

    private MeshFilter[] sourceMeshes;

    [Header("Window Boundary")]
    public PolygonCollider2D windowBoundary;

    private List<Vector2> boundaryHull =
        new List<Vector2>();

    [Header("Shadow Fade Settings")]
    [Range(0f, 0.99f)]
    public float solidAreaRatio = 0.3f;

    [Range(0f, 0.5f)]
    public float edgeSoftness = 0.05f;

    public Color shadowColor =
        new Color32(16, 24, 39, 255);

    private Mesh shadowMesh;
    private MeshRenderer shadowRenderer;
    private PolygonCollider2D shadowCollider;
    private MaterialPropertyBlock propertyBlock;

    // Individual shadow geometry.
    private List<Vector2> worldHull =
        new List<Vector2>();

    public bool HasValidShadow { get; private set; }

    public float MinX { get; private set; }
    public float MaxX { get; private set; }

    public float ShadowWidth =>
        MaxX - MinX;

    // Registry of individual shadow platforms.
    private static readonly List<ShadowProjection>
        activeShadows = new List<ShadowProjection>();

    public static IReadOnlyList<ShadowProjection>
        ActiveShadows => activeShadows;

    void OnEnable()
    {
        if (!activeShadows.Contains(this))
            activeShadows.Add(this);
    }

    void OnDisable()
    {
        activeShadows.Remove(this);
        HasValidShadow = false;
        worldHull.Clear();

        if (shadowRenderer != null)
            shadowRenderer.enabled = false;

        if (shadowCollider != null)
            shadowCollider.enabled = false;
    }

    private bool EnsureShadowResources()
    {
        if (shadowRenderer == null)
            shadowRenderer = GetComponent<MeshRenderer>();
        if (shadowCollider == null)
            shadowCollider = GetComponent<PolygonCollider2D>();
        if (shadowRenderer == null || shadowCollider == null)
            return false;

        propertyBlock ??= new MaterialPropertyBlock();
        if (shadowMesh == null)
        {
            var meshFilter = GetComponent<MeshFilter>();
            if (meshFilter == null)
                return false;

            shadowMesh = new Mesh { name = "Dynamic Shadow" };
            shadowMesh.MarkDynamic();
            meshFilter.sharedMesh = shadowMesh;
        }

        return true;
    }

    void LateUpdate()
    {
        if (!EnsureShadowResources()) return;

        if (flashlight == null ||
            !flashlight.isActiveAndEnabled)
        {
            HideShadow();
            return;
        }

        if (sourceMeshes == null ||
            sourceMeshes.Length == 0)
        {
            RefreshSourceMeshes();
        }

        if (sourceMeshes.Length == 0)
        {
            HideShadow();
            return;
        }

        UpdateShaderProperties();

        Vector3 lightPos =
            flashlight.transform.position;

        Plane plane = new Plane(
            transform.forward,
            transform.position
        );

        List<Vector2> points =
            new List<Vector2>();

        // Collect geometry from all furniture meshes.
        foreach (MeshFilter meshFilter in sourceMeshes)
        {
            if (meshFilter == null ||
                meshFilter.sharedMesh == null ||
                !meshFilter.gameObject.activeInHierarchy)
            {
                continue;
            }

            Mesh mesh = meshFilter.sharedMesh;

            if (!mesh.isReadable)
                continue;

            foreach (Vector3 vertex in mesh.vertices)
            {
                Vector3 worldVertex =
                    meshFilter.transform.TransformPoint(
                        vertex
                    );

                Vector3 direction =
                    worldVertex - lightPos;

                if (direction.sqrMagnitude < 0.000001f)
                    continue;

                Ray ray = new Ray(
                    lightPos,
                    direction
                );

                if (plane.Raycast(
                    ray,
                    out float distance))
                {
                    // Only project objects behind the surface.
                    if (distance >= direction.magnitude)
                        continue;

                    Vector3 projected =
                        ray.GetPoint(distance);

                    Vector3 local =
                        transform.InverseTransformPoint(
                            projected
                        );

                    points.Add(
                        new Vector2(local.x, local.y)
                    );
                }
            }
        }

        List<Vector2> hull =
    ConvexHull(points);

        boundaryHull.Clear();

        if (windowBoundary != null)
        {
            boundaryHull = GetWindowBoundary();

            if (boundaryHull.Count < 3)
            {
                HideShadow();
                return;
            }

            hull = ClipToWindow(hull, boundaryHull);
        }

        if (hull.Count < 3)
        {
            HideShadow();
            return;
        }

        UpdateShadow(hull);
        UpdateSurfaceData(hull);
    }

    public void RefreshSourceMeshes()
    {
        if (sourceRoot != null)
        {
            sourceMeshes =
                sourceRoot.GetComponentsInChildren<MeshFilter>(false);
        }
        else if (sourceObject != null)
        {
            sourceMeshes = new MeshFilter[]
            {
            sourceObject
            };
        }
        else
        {
            sourceMeshes = new MeshFilter[0];
        }
    }
    // ==========================================
    // SHADOW PLATFORM TRACKING
    // ==========================================

    void UpdateSurfaceData(List<Vector2> hull)
    {
        worldHull.Clear();

        MinX = float.PositiveInfinity;
        MaxX = float.NegativeInfinity;

        Transform plane = transform.parent;

        if (plane == null)
        {
            HasValidShadow = false;
            return;
        }

        foreach (Vector2 point in hull)
        {
            Vector3 worldPoint = transform.TransformPoint(
                new Vector3(point.x, point.y, 0f)
            );

            Vector3 planePoint =
                plane.InverseTransformPoint(worldPoint);

            worldHull.Add(
                new Vector2(
                    planePoint.x,
                    planePoint.y
                )
            );

            MinX = Mathf.Min(MinX, planePoint.x);
            MaxX = Mathf.Max(MaxX, planePoint.x);
        }

        HasValidShadow =
            worldHull.Count >= 3 &&
            ShadowWidth > 0.0001f;
    }

    // Convert world X into a relative shadow position.
    // 0 = left edge, 1 = right edge.
    public float GetNormalizedX(float worldX)
    {
        if (!HasValidShadow)
            return 0.5f;

        return Mathf.InverseLerp(
            MinX,
            MaxX,
            worldX
        );
    }

    // Convert a relative shadow position back to world X.
    public float GetWorldX(float normalizedX)
    {
        return Mathf.Lerp(
            MinX,
            MaxX,
            Mathf.Clamp01(normalizedX)
        );
    }

    // Find the highest shadow boundary at a given X.
    public bool TryGetSurfaceY(
        float worldX,
        out float surfaceY)
    {
        surfaceY = float.NegativeInfinity;

        if (!HasValidShadow)
            return false;

        const float epsilon = 0.0001f;

        if (worldX < MinX - epsilon ||
            worldX > MaxX + epsilon)
        {
            return false;
        }

        worldX = Mathf.Clamp(
            worldX,
            MinX,
            MaxX
        );

        bool found = false;

        for (int i = 0; i < worldHull.Count; i++)
        {
            Vector2 a = worldHull[i];

            Vector2 b = worldHull[
                (i + 1) % worldHull.Count
            ];

            float edgeMinX =
                Mathf.Min(a.x, b.x);

            float edgeMaxX =
                Mathf.Max(a.x, b.x);

            if (worldX < edgeMinX - epsilon ||
                worldX > edgeMaxX + epsilon)
            {
                continue;
            }

            float differenceX = b.x - a.x;

            // Handle vertical polygon edges.
            if (Mathf.Abs(differenceX) < epsilon)
            {
                if (Mathf.Abs(worldX - a.x) < epsilon)
                {
                    surfaceY = Mathf.Max(
                        surfaceY,
                        Mathf.Max(a.y, b.y)
                    );

                    found = true;
                }

                continue;
            }

            float t = Mathf.Clamp01(
                (worldX - a.x) / differenceX
            );

            float y = Mathf.Lerp(
                a.y,
                b.y,
                t
            );

            surfaceY = Mathf.Max(
                surfaceY,
                y
            );

            found = true;
        }

        return found;
    }

    // Retrieve the updated attachment point.
    public bool TryGetSurfacePoint(
        float normalizedX,
        out Vector2 surfacePoint)
    {
        surfacePoint = Vector2.zero;

        if (!HasValidShadow)
            return false;

        float worldX =
            GetWorldX(normalizedX);

        if (!TryGetSurfaceY(
            worldX,
            out float surfaceY))
        {
            return false;
        }

        surfacePoint = new Vector2(
            worldX,
            surfaceY
        );

        return true;
    }


    public bool IsConnectedTo(
        ShadowProjection other,
        float tolerance = 0.01f)
    {
        if (other == null ||
            !HasValidShadow ||
            !other.HasValidShadow)
        {
            return false;
        }

        if (other == this)
            return true;

        return !HasSeparatingAxis(
            worldHull,
            other.worldHull,
            tolerance
        ) &&
        !HasSeparatingAxis(
            other.worldHull,
            worldHull,
            tolerance
        );
    }

    bool HasSeparatingAxis(
        List<Vector2> polygonA,
        List<Vector2> polygonB,
        float tolerance)
    {
        for (int i = 0; i < polygonA.Count; i++)
        {
            Vector2 a = polygonA[i];

            Vector2 b = polygonA[
                (i + 1) % polygonA.Count
            ];

            Vector2 edge = b - a;

            if (edge.sqrMagnitude < 0.000001f)
                continue;

            Vector2 axis = new Vector2(
                -edge.y,
                edge.x
            ).normalized;

            ProjectPolygon(
                polygonA,
                axis,
                out float minA,
                out float maxA
            );

            ProjectPolygon(
                polygonB,
                axis,
                out float minB,
                out float maxB
            );

            if (maxA < minB - tolerance ||
                maxB < minA - tolerance)
            {
                return true;
            }
        }

        return false;
    }

    void ProjectPolygon(
        List<Vector2> polygon,
        Vector2 axis,
        out float min,
        out float max)
    {
        min = float.PositiveInfinity;
        max = float.NegativeInfinity;

        foreach (Vector2 point in polygon)
        {
            float projection =
                Vector2.Dot(point, axis);

            min = Mathf.Min(min, projection);
            max = Mathf.Max(max, projection);
        }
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

        shadowRenderer.GetPropertyBlock(
            propertyBlock
        );

        propertyBlock.SetVector(
            "_TorchPosition",
            flashlight.transform.position
        );

        propertyBlock.SetVector(
            "_TorchDirection",
            flashlight.transform.forward
        );

        FlashlightToggle settings =
    flashlight.GetComponent<FlashlightToggle>();

        float controlRange = settings != null
            ? settings.shadowControlRange
            : flashlight.range;

        float fadeDistance = settings != null
            ? settings.shadowFadeDistance
            : 1f;

        propertyBlock.SetFloat(
            "_LightRange",
            controlRange
        );

        propertyBlock.SetFloat(
            "_FadeDistance",
            fadeDistance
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

        shadowRenderer.SetPropertyBlock(
            propertyBlock
        );
    }

    void UpdateShadow(List<Vector2> hull)
    {
        int count = hull.Count;

        Vector3[] vertices =
            new Vector3[count * 2];

        Color[] colors =
            new Color[count * 2];

        List<int> triangles =
            new List<int>();

        for (int i = 0; i < count; i++)
        {
            Vector2 current = hull[i];

            Vector2 previous =
                hull[(i - 1 + count) % count];

            Vector2 next =
                hull[(i + 1) % count];

            Vector2 edgeA =
                (current - previous).normalized;

            Vector2 edgeB =
                (next - current).normalized;

            Vector2 normalA =
                new Vector2(edgeA.y, -edgeA.x);

            Vector2 normalB =
                new Vector2(edgeB.y, -edgeB.x);

            Vector2 outward =
                (normalA + normalB).normalized;

            float miter = Mathf.Max(
                0.25f,
                Vector2.Dot(outward, normalA)
            );

            Vector2 outerPoint =
    current +
    outward * (edgeSoftness / miter);

            outerPoint = ClampFeatherToWindow(
                current,
                outerPoint
            );

            vertices[i] = new Vector3(
                current.x,
                current.y,
                0f
            );

            colors[i] = Color.white;

            vertices[i + count] = new Vector3(
                outerPoint.x,
                outerPoint.y,
                0f
            );

            colors[i + count] =
                new Color(1f, 1f, 1f, 0f);
        }

        // Solid shadow interior.
        for (int i = 1; i < count - 1; i++)
        {
            triangles.Add(0);
            triangles.Add(i + 1);
            triangles.Add(i);
        }

        // Feathered shadow border.
        if (edgeSoftness > 0f)
        {
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;

                triangles.Add(i);
                triangles.Add(next);
                triangles.Add(i + count);

                triangles.Add(next);
                triangles.Add(next + count);
                triangles.Add(i + count);
            }
        }

        shadowMesh.Clear();

        shadowMesh.vertices = vertices;
        shadowMesh.colors = colors;
        shadowMesh.triangles = triangles.ToArray();

        shadowMesh.RecalculateNormals();
        shadowMesh.RecalculateBounds();

        // Keep the existing composite collider setup.
        shadowCollider.pathCount = 1;

        shadowCollider.SetPath(
            0,
            hull.ToArray()
        );

        shadowRenderer.enabled = true;

        bool usesWorldXY =
            Mathf.Abs(
                Vector3.Dot(
                    transform.forward,
                    Vector3.forward
                )
            ) > 0.999f;

        shadowCollider.enabled = usesWorldXY;
    }

    void HideShadow()
    {
        shadowRenderer.enabled = false;
        shadowCollider.enabled = false;

        HasValidShadow = false;
        worldHull.Clear();

        MinX = 0f;
        MaxX = 0f;
    }

    List<Vector2> ConvexHull(
        List<Vector2> points)
    {
        if (points.Count < 3)
            return points;

        points.Sort((a, b) =>
        {
            int result = a.x.CompareTo(b.x);

            return result != 0
                ? result
                : a.y.CompareTo(b.y);
        });

        List<Vector2> hull =
            new List<Vector2>();

        foreach (Vector2 p in points)
        {
            while (hull.Count >= 2 &&
                   Cross(
                       hull[hull.Count - 2],
                       hull[hull.Count - 1],
                       p
                   ) <= 0)
            {
                hull.RemoveAt(hull.Count - 1);
            }

            hull.Add(p);
        }

        int lowerCount = hull.Count;

        for (int i = points.Count - 2; i >= 0; i--)
        {
            Vector2 p = points[i];

            while (hull.Count > lowerCount &&
                   Cross(
                       hull[hull.Count - 2],
                       hull[hull.Count - 1],
                       p
                   ) <= 0)
            {
                hull.RemoveAt(hull.Count - 1);
            }

            hull.Add(p);
        }

        if (hull.Count > 1)
            hull.RemoveAt(hull.Count - 1);

        return hull;
    }

    float Cross(
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y)
             - (b.y - a.y) * (c.x - a.x);
    }

    void OnDestroy()
    {
        activeShadows.Remove(this);

        if (shadowMesh != null)
            Destroy(shadowMesh);
    }


    List<Vector2> GetWindowBoundary()
    {
        List<Vector2> points = new List<Vector2>();

        if (windowBoundary == null ||
            windowBoundary.pathCount == 0)
        {
            return points;
        }

        Vector2[] path = windowBoundary.GetPath(0);

        foreach (Vector2 point in path)
        {
            Vector2 offsetPoint =
                point + windowBoundary.offset;

            Vector3 worldPoint =
                windowBoundary.transform.TransformPoint(
                    new Vector3(
                        offsetPoint.x,
                        offsetPoint.y,
                        0f
                    )
                );

            Vector3 localPoint =
                transform.InverseTransformPoint(worldPoint);

            points.Add(
                new Vector2(
                    localPoint.x,
                    localPoint.y
                )
            );
        }

        return ConvexHull(points);
    }


    // ==========================================
    // POLYGON CLIPPING
    // ==========================================

    List<Vector2> ClipToWindow(
        List<Vector2> subject,
        List<Vector2> boundary)
    {
        List<Vector2> output =
            new List<Vector2>(subject);

        for (int i = 0; i < boundary.Count; i++)
        {
            if (output.Count == 0)
                break;

            Vector2 edgeA = boundary[i];

            Vector2 edgeB =
                boundary[(i + 1) % boundary.Count];

            List<Vector2> input =
                new List<Vector2>(output);

            output.Clear();

            Vector2 previous =
                input[input.Count - 1];

            bool previousInside =
                Cross(edgeA, edgeB, previous) >= 0f;

            foreach (Vector2 current in input)
            {
                bool currentInside =
                    Cross(edgeA, edgeB, current) >= 0f;

                if (currentInside != previousInside)
                {
                    output.Add(
                        GetBoundaryIntersection(
                            previous,
                            current,
                            edgeA,
                            edgeB
                        )
                    );
                }

                if (currentInside)
                {
                    output.Add(current);
                }

                previous = current;
                previousInside = currentInside;
            }
        }

        if (output.Count < 3)
            return new List<Vector2>();

        output = ConvexHull(output);

        float area = 0f;

        for (int i = 0; i < output.Count; i++)
        {
            Vector2 a = output[i];
            Vector2 b = output[(i + 1) % output.Count];

            area += a.x * b.y - b.x * a.y;
        }

        if (Mathf.Abs(area) < 0.000001f)
            output.Clear();

        return output;
    }


    // ==========================================
    // BOUNDARY INTERSECTION
    // ==========================================

    Vector2 GetBoundaryIntersection(
        Vector2 start,
        Vector2 end,
        Vector2 edgeA,
        Vector2 edgeB)
    {
        float startSide =
            Cross(edgeA, edgeB, start);

        float endSide =
            Cross(edgeA, edgeB, end);

        float denominator =
            startSide - endSide;

        if (Mathf.Abs(denominator) < 0.0000001f)
            return start;

        float t = Mathf.Clamp01(
            startSide / denominator
        );

        return Vector2.Lerp(start, end, t);
    }


    // ==========================================
    // RESTRICT SOFT SHADOW EDGES
    // ==========================================

    Vector2 ClampFeatherToWindow(
        Vector2 innerPoint,
        Vector2 outerPoint)
    {
        if (boundaryHull.Count < 3)
            return outerPoint;

        float maxT = 1f;

        for (int i = 0; i < boundaryHull.Count; i++)
        {
            Vector2 a = boundaryHull[i];

            Vector2 b =
                boundaryHull[
                    (i + 1) % boundaryHull.Count
                ];

            float innerSide =
                Mathf.Max(
                    0f,
                    Cross(a, b, innerPoint)
                );

            float outerSide =
                Cross(a, b, outerPoint);

            if (outerSide < 0f)
            {
                float denominator =
                    innerSide - outerSide;

                if (denominator > 0.0000001f)
                {
                    float t =
                        innerSide / denominator;

                    maxT = Mathf.Min(maxT, t);
                }
                else
                {
                    maxT = 0f;
                }
            }
        }

        return Vector2.Lerp(
            innerPoint,
            outerPoint,
            Mathf.Clamp01(maxT)
        );
    }

}
