using UnityEngine;

public class KeyFloatSpin : MonoBehaviour
{
    [Header("Rotation Settings")]
    public Vector3 rotationAxis = Vector3.up;
    public float rotationSpeed = 45f;

    [Header("Floating Settings")]
    public float floatHeight = 0.15f;
    public float floatSpeed = 1f;

    private Vector3 startPosition;
    private float elapsedTime;

    void OnEnable()
    {
        startPosition = transform.localPosition;
        elapsedTime = 0f;
    }

    void Update()
    {
        elapsedTime += Time.deltaTime;

        // Rotate continuously around the selected axis.
        transform.Rotate(
            rotationAxis.normalized,
            rotationSpeed * Time.deltaTime,
            Space.World
        );

        // Smooth floating movement.
        float offset = Mathf.Sin(
            elapsedTime * floatSpeed * Mathf.PI * 2f
        ) * floatHeight;

        transform.localPosition =
            startPosition + Vector3.up * offset;
    }
}