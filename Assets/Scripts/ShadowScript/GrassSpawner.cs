using UnityEngine;
using UnityEngine.Rendering;

public class GrassSpawner : MonoBehaviour
{
    [Header("References")]
    public GameObject grassPrefab;
    public Collider groundCollider;
    public Collider[] exclusionAreas;

    [Header("Spawn Area")]
    public Vector2 areaSize = new Vector2(10f, 10f);
    [Min(1)] public int grassCount = 1000;
    public float rayHeight = 10f;
    public float groundOffset = 0.01f;

    [Header("Random Scale")]
    public float minScale = 0.7f;
    public float maxScale = 1.3f;

    [Header("Settings")]
    public int randomSeed = 42;
    public bool castShadows = false;

    private const string ContainerName = "GeneratedGrass";

    [ContextMenu("Generate Grass")]
    public void GenerateGrass()
    {
        if (grassPrefab == null || groundCollider == null)
        {
            Debug.LogWarning("Assign grass prefab and ground collider.");
            return;
        }

        ClearGrass();

        GameObject container = new GameObject(ContainerName);
        container.transform.SetParent(transform, false);

        System.Random random = new System.Random(randomSeed);

        int spawned = 0;
        int attempts = 0;

        Physics.SyncTransforms();

        while (spawned < grassCount && attempts < grassCount * 10)
        {
            attempts++;

            float x = ((float)random.NextDouble() - 0.5f)
                * areaSize.x;

            float z = ((float)random.NextDouble() - 0.5f)
                * areaSize.y;

            Vector3 position = transform.position +
                transform.right * x +
                transform.forward * z;

            Vector3 origin = position + Vector3.up * rayHeight;

            Ray ray = new Ray(origin, Vector3.down);

            if (!groundCollider.Raycast(
                ray, out RaycastHit hit, rayHeight * 2f))
                continue;

            if (IsExcluded(hit.point))
                continue;

            GameObject grass = Instantiate(
                grassPrefab, container.transform);

            grass.transform.position =
                hit.point + Vector3.up * groundOffset;

            grass.transform.rotation = Quaternion.Euler(
                0f, (float)random.NextDouble() * 360f, 0f);

            float scale = Mathf.Lerp(
                minScale, maxScale, (float)random.NextDouble());

            grass.transform.localScale =
                grassPrefab.transform.localScale * scale;

            foreach (Renderer rend in
                grass.GetComponentsInChildren<Renderer>())
            {
                rend.shadowCastingMode = castShadows
                    ? ShadowCastingMode.On
                    : ShadowCastingMode.Off;
            }

            spawned++;
        }

        Debug.Log("Generated " + spawned + " grass objects.");
    }

    private bool IsExcluded(Vector3 position)
    {
        if (exclusionAreas == null)
            return false;

        foreach (Collider area in exclusionAreas)
        {
            if (area == null)
                continue;

            Vector3 closest = area.ClosestPoint(position);

            if ((closest - position).sqrMagnitude < 0.0001f)
                return true;
        }

        return false;
    }

    [ContextMenu("Clear Grass")]
    public void ClearGrass()
    {
        Transform container = transform.Find(ContainerName);

        if (container == null)
            return;

        if (Application.isPlaying)
            Destroy(container.gameObject);
        else
            DestroyImmediate(container.gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Matrix4x4 previousMatrix = Gizmos.matrix;

        Gizmos.matrix = Matrix4x4.TRS(
            transform.position,
            transform.rotation,
            Vector3.one);

        Gizmos.DrawWireCube(
            Vector3.zero,
            new Vector3(areaSize.x, 0.1f, areaSize.y));

        Gizmos.matrix = previousMatrix;
    }
}