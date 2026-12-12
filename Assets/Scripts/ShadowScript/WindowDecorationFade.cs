using UnityEngine;

public class WindowDecorationFade : MonoBehaviour
{
    [Header("References")]
    public Light flashlight;
    public Renderer[] decorations;

    [Header("Fade Settings")]
    [Range(1f, 3f)]
    public float fadeCircleMultiplier = 1.5f;
    [Range(0f, 1f)]
    public float fadedOpacity = 0.15f;

    [Min(0.1f)]
    public float lightRange = 5f;

    [Min(0.01f)]
    public float fadeDistance = 1f;

    public bool useShadowControlRange = true;

    private MaterialPropertyBlock propertyBlock;
    private FlashlightToggle flashlightSettings;

    void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (flashlight != null)
        {
            flashlightSettings =
                flashlight.GetComponentInParent<FlashlightToggle>();
        }
    }

    void LateUpdate()
    {
        if (flashlight == null || decorations == null)
            return;

        float range = lightRange;
        float distanceFade = fadeDistance;

        if (useShadowControlRange &&
            flashlightSettings != null)
        {
            range = flashlightSettings.shadowControlRange;
            distanceFade = flashlightSettings.shadowFadeDistance;
        }

        range = Mathf.Min(range, flashlight.range);

        distanceFade = Mathf.Clamp(
            distanceFade, 0.001f, range
        );

        float outerAngle = Mathf.Min(
    flashlight.spotAngle * 0.5f * fadeCircleMultiplier,
    89f
);

        float innerAngle = Mathf.Min(
            flashlight.innerSpotAngle * 0.5f * fadeCircleMultiplier,
            outerAngle - 0.001f
        );

        foreach (Renderer decoration in decorations)
        {
            if (decoration == null)
                continue;

            decoration.GetPropertyBlock(propertyBlock);

            propertyBlock.SetVector(
                "_TorchPosition",
                flashlight.transform.position
            );

            propertyBlock.SetVector(
                "_TorchDirection",
                flashlight.transform.forward
            );

            propertyBlock.SetFloat(
                "_InnerAngle", innerAngle
            );

            propertyBlock.SetFloat(
                "_OuterAngle", outerAngle
            );

            propertyBlock.SetFloat(
                "_LightRange", range
            );

            propertyBlock.SetFloat(
                "_FadeDistance", distanceFade
            );

            propertyBlock.SetFloat(
                "_FadedOpacity", fadedOpacity
            );

            propertyBlock.SetFloat(
                "_LightOn",
                flashlight.isActiveAndEnabled ? 1f : 0f
            );

            decoration.SetPropertyBlock(propertyBlock);
        }
    }

    void OnDisable()
    {
        if (propertyBlock == null || decorations == null)
            return;

        foreach (Renderer decoration in decorations)
        {
            if (decoration == null)
                continue;

            decoration.GetPropertyBlock(propertyBlock);
            propertyBlock.SetFloat("_LightOn", 0f);
            decoration.SetPropertyBlock(propertyBlock);
        }
    }
}