
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ShadowGenerator : MonoBehaviour
{
    [Header("References")]
    public Transform lightSource;
    public GameObject shadowPlatformPrefab;

    [Header("Shadow Receiver")]
    public LayerMask receiverMask;
    public float maxDistance = 30f;
    public float surfaceOffset = 0.005f;

    [Header("Shadow Size")]
    public float shadowWidth = 1f;
    public float shadowHeight = 1f;
    public float shadowThickness = 0.02f;

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            Keyboard.current.f1Key.wasPressedThisFrame)
        {
            GenerateShadow();
        }
#else
        if (Input.GetKeyDown(KeyCode.F1))
        {
            GenerateShadow();
        }
#endif
    }

    public void GenerateShadow()
    {
        if (lightSource == null ||
            shadowPlatformPrefab == null)
        {
            Debug.LogWarning("Missing ShadowGenerator references.");
            return;
        }

        // Check flashlight status
        Light flashlight = lightSource.GetComponent<Light>();

        if (flashlight == null)
        {
            Debug.LogWarning("Light Source has no Light component.");
            return;
        }

        if (!flashlight.isActiveAndEnabled ||
            flashlight.intensity <= 0f)
        {
            Debug.Log("Turn on the flashlight first!");
            return;
        }

        // Generate shadow on the wall
        if (Physics.Raycast(
            lightSource.position,
            lightSource.forward,
            out RaycastHit hit,
            maxDistance,
            receiverMask,
            QueryTriggerInteraction.Ignore))
        {
            Vector3 spawnPosition =
                hit.point + hit.normal *
                (surfaceOffset + shadowThickness / 2f);

            Quaternion spawnRotation =
                Quaternion.LookRotation(-hit.normal);

            GameObject shadow = Instantiate(
                shadowPlatformPrefab,
                spawnPosition,
                spawnRotation
            );

            shadow.transform.localScale = new Vector3(
                shadowWidth,
                shadowHeight,
                shadowThickness
            );

            Debug.Log("Shadow generated successfully!");
        }
        else
        {
            Debug.Log("No shadow receiver detected.");
        }
    }
}
