using UnityEngine;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(MeshRenderer))]
public class CatShadowProjector : MonoBehaviour
{
    [Header("References")]
    public Camera shadowCamera;
    public Light flashlight;

    [Header("Shadow Fade Settings")]
    [Range(0f, 0.99f)]
    public float solidAreaRatio = 0.75f;

    private MeshRenderer shadowRenderer;
    private MaterialPropertyBlock propertyBlock;

    private static readonly int ProjectorVP =
        Shader.PropertyToID("_CatProjectorVP");

    void Awake()
    {
        shadowRenderer = GetComponent<MeshRenderer>();
        propertyBlock = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (shadowCamera == null || flashlight == null)
        {
            shadowRenderer.enabled = false;
            return;
        }

        bool lightOn = flashlight.isActiveAndEnabled;

        shadowRenderer.enabled = lightOn;
        shadowCamera.enabled = lightOn;

        if (!lightOn)
            return;

        // Synchronize camera with flashlight
        shadowCamera.transform.SetPositionAndRotation(
            flashlight.transform.position,
            flashlight.transform.rotation
        );

        shadowCamera.orthographic = false;

        shadowCamera.fieldOfView =
            Mathf.Min(flashlight.spotAngle + 20f, 179f);

        shadowCamera.farClipPlane = flashlight.range;

        shadowCamera.ResetProjectionMatrix();

        Matrix4x4 projection =
            GL.GetGPUProjectionMatrix(
                shadowCamera.projectionMatrix, true);

        Matrix4x4 view =
            shadowCamera.worldToCameraMatrix;

        Matrix4x4 projectorVP = projection * view;

        Shader.SetGlobalMatrix(ProjectorVP, projectorVP);

        // Calculate flashlight fading angles
        float outerAngle = flashlight.spotAngle * 0.5f;
        float innerAngle = outerAngle * solidAreaRatio;

        // Update shader properties
        shadowRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetVector(
            "_TorchPosition",
            flashlight.transform.position);

        propertyBlock.SetVector(
            "_TorchDirection",
            flashlight.transform.forward);

        propertyBlock.SetFloat(
            "_InnerAngle", innerAngle);

        propertyBlock.SetFloat(
            "_OuterAngle", outerAngle);

        shadowRenderer.SetPropertyBlock(propertyBlock);

        if (Time.frameCount % 120 == 0)
        {
            Debug.Log(
                $"Cat Shadow Debug | " +
                $"Position: {propertyBlock.GetVector("_TorchPosition")} | " +
                $"Direction: {propertyBlock.GetVector("_TorchDirection")} | " +
                $"Inner: {propertyBlock.GetFloat("_InnerAngle")} | " +
                $"Outer: {propertyBlock.GetFloat("_OuterAngle")}"
            );
        }
    }
}