
using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshFilter))]
public class CatShadowProjector : MonoBehaviour
{
    [Header("References")]
    public Camera shadowCamera;
    public Light flashlight;
    public Transform catRoot;

    [Header("Window Boundary")]
    public PolygonCollider2D windowBoundary;

    [Header("Shadow Fade Settings")]
    [Range(0f, 0.99f)]
    public float solidAreaRatio = 0.75f;

    private MeshRenderer shadowRenderer;
    private MeshFilter meshFilter;
    private MaterialPropertyBlock propertyBlock;

    private Mesh windowMesh;
    private Mesh originalMesh;

    private static readonly int ProjectorVP =
        Shader.PropertyToID("_CatProjectorVP");

    void Awake()
    {
        shadowRenderer = GetComponent<MeshRenderer>();
        meshFilter = GetComponent<MeshFilter>();

        originalMesh = meshFilter.sharedMesh;

        propertyBlock = new MaterialPropertyBlock();

        GenerateWindowMesh();
    }

    // ==========================================
    // GENERATE WINDOW DISPLAY MESH
    // ==========================================

    [ContextMenu("Generate Window Mesh")]
    public void GenerateWindowMesh()
    {
        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();

        if (windowBoundary == null ||
            windowBoundary.pathCount == 0)
        {
            return;
        }

        Vector2[] path = windowBoundary.GetPath(0);

        if (path.Length < 3)
            return;

        List<Vector3> vertices =
            new List<Vector3>();

        List<int> triangles =
            new List<int>();

        List<Vector2> uvs =
            new List<Vector2>();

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
                transform.InverseTransformPoint(
                    worldPoint
                );

            // Preserve the display's depth offset.
            localPoint.z = 0f;

            vertices.Add(localPoint);
            uvs.Add(Vector2.zero);
        }

        // Calculate polygon orientation.
        float area = 0f;

        for (int i = 0; i < vertices.Count; i++)
        {
            Vector3 a = vertices[i];

            Vector3 b =
                vertices[(i + 1) % vertices.Count];

            area += a.x * b.y - b.x * a.y;
        }

        // Triangulate the convex window polygon.
        for (int i = 1; i < vertices.Count - 1; i++)
        {
            triangles.Add(0);

            if (area > 0f)
            {
                triangles.Add(i + 1);
                triangles.Add(i);
            }
            else
            {
                triangles.Add(i);
                triangles.Add(i + 1);
            }
        }

        if (windowMesh == null)
        {
            windowMesh = new Mesh();
            windowMesh.name = "Cat Window Display";
        }

        windowMesh.Clear();

        windowMesh.SetVertices(vertices);
        windowMesh.SetTriangles(triangles, 0);
        windowMesh.SetUVs(0, uvs);

        windowMesh.RecalculateNormals();
        windowMesh.RecalculateBounds();

        meshFilter.sharedMesh = windowMesh;
    }

    // ==========================================
    // CAT SHADOW PROJECTION
    // ==========================================

    void LateUpdate()
    {
        if (shadowCamera == null ||
            flashlight == null)
        {
            shadowRenderer.enabled = false;
            return;
        }

        bool lightOn =
    flashlight.isActiveAndEnabled;

        FlashlightToggle settings =
            flashlight.GetComponent<FlashlightToggle>();

        bool withinRange = false;

        if (settings != null && catRoot != null)
        {
            float distance = Vector3.Distance(
                flashlight.transform.position,
                catRoot.position
            );

            withinRange =
                distance <= settings.shadowControlRange;
        }

        shadowRenderer.enabled = lightOn;

        shadowCamera.enabled = lightOn;

        if (!lightOn)
            return;

        // Synchronize camera with flashlight.
        shadowCamera.transform.SetPositionAndRotation(
            flashlight.transform.position,
            flashlight.transform.rotation
        );

        shadowCamera.orthographic = false;

        shadowCamera.fieldOfView =
            Mathf.Min(
                flashlight.spotAngle + 20f,
                179f
            );

        shadowCamera.farClipPlane =
            flashlight.range;

        shadowCamera.ResetProjectionMatrix();

        Matrix4x4 projection =
            GL.GetGPUProjectionMatrix(
                shadowCamera.projectionMatrix,
                true
            );

        Matrix4x4 view =
            shadowCamera.worldToCameraMatrix;

        Matrix4x4 projectorVP =
            projection * view;

        Shader.SetGlobalMatrix(
            ProjectorVP,
            projectorVP
        );

        // Calculate flashlight fading angles.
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

        propertyBlock.SetFloat(
            "_InnerAngle",
            innerAngle
        );

        propertyBlock.SetFloat(
            "_OuterAngle",
            outerAngle
        );

        propertyBlock.SetFloat(
    "_LightRange",
    settings != null
        ? settings.shadowControlRange
        : flashlight.range
);

        propertyBlock.SetFloat(
            "_FadeDistance",
            settings != null
                ? settings.shadowFadeDistance
                : 1f
        );

        shadowRenderer.SetPropertyBlock(
            propertyBlock
        );
    }

    // ==========================================
    // CLEANUP
    // ==========================================

    void OnDestroy()
    {
        if (windowMesh != null)
        {
            if (meshFilter != null &&
                meshFilter.sharedMesh == windowMesh)
            {
                meshFilter.sharedMesh = originalMesh;
            }

            if (Application.isPlaying)
                Destroy(windowMesh);
            else
                DestroyImmediate(windowMesh);
        }
    }
}
