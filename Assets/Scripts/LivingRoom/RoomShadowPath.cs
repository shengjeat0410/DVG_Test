
using UnityEngine;

public class RoomShadowPath : MonoBehaviour
{
    [Header("Wall Points")]
    public Transform[] points;

    public int WallCount =>
        points == null ? 0 : Mathf.Max(0, points.Length - 1);

    public float TotalLength
    {
        get
        {
            float length = 0f;

            for (int i = 0; i < WallCount; i++)
                length += GetWallLength(i);

            return length;
        }
    }

    public float GetWallLength(int index)
    {
        Vector3 direction =
            points[index + 1].position -
            points[index].position;

        direction.y = 0f;

        return direction.magnitude;
    }

    public Vector3 GetWallDirection(int index)
    {
        Vector3 direction =
            points[index + 1].position -
            points[index].position;

        direction.y = 0f;

        return direction.normalized;
    }

    public Vector3 GetWallNormal(int index)
    {
        return Vector3.Cross(
            GetWallDirection(index),
            Vector3.up
        ).normalized;
    }

    public float GetWallStartDistance(int index)
    {
        float distance = 0f;

        for (int i = 0; i < index; i++)
            distance += GetWallLength(i);

        return distance;
    }

    // Convert a world position into path coordinates.
    // X = distance along walls.
    // Y = world height.
    public Vector2 WorldToPath(
        Vector3 worldPosition,
        int wallIndex)
    {
        Vector3 offset =
            worldPosition - points[wallIndex].position;

        float localDistance = Vector3.Dot(
            offset,
            GetWallDirection(wallIndex)
        );

        return new Vector2(
            GetWallStartDistance(wallIndex) + localDistance,
            worldPosition.y
        );
    }

    // Convert path coordinates back into world space.
    public Vector3 PathToWorld(Vector2 pathPosition)
    {
        if (WallCount == 0)
            return transform.position;

        float distance = Mathf.Clamp(
            pathPosition.x, 0f, TotalLength
        );

        for (int i = 0; i < WallCount; i++)
        {
            float length = GetWallLength(i);

            if (distance <= length || i == WallCount - 1)
            {
                Vector3 position =
                    points[i].position +
                    GetWallDirection(i) * distance;

                position.y = pathPosition.y;

                return position;
            }

            distance -= length;
        }

        return transform.position;
    }

    // Display the wall path in Scene View.
    void OnDrawGizmos()
    {
        if (points == null)
            return;

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                continue;

            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(points[i].position, 0.07f);

            if (i < points.Length - 1 &&
                points[i + 1] != null)
            {
                Gizmos.color = Color.green;

                Gizmos.DrawLine(
                    points[i].position,
                    points[i + 1].position
                );
            }
        }
    }
}
