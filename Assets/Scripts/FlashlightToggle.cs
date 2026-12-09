
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Light))]
public class FlashlightToggle : MonoBehaviour
{
    [Header("手电筒装备设置")]
    public GameObject torchModel;
    public Transform torchEquipPoint;
    public Camera playerCamera;
    public float pickupRange = 3f;

    [Header("Shadow Interaction")]
    [Min(0.1f)]
    public float shadowControlRange = 5f;

    [Min(0f)]
    public float shadowFadeDistance = 1f;
    public bool HasFlashlight => hasFlashlight;
    public Animator swayAnimator;
    public PlayerMovement playerMovement;

    [Header("装备后的模型角度")]
    public Vector3 equippedRotation = Vector3.zero;

    [Header("Flashlight Settings")]
    public Light spillLight;

    [Header("拾取状态")]
    [SerializeField] private bool hasFlashlight = false;

    private Light flashlight;

    void Start()
    {
        flashlight = GetComponent<Light>();

        SetFlashlightState(false);

        hasFlashlight = false;
    }

    void Update()
    {
        if (!hasFlashlight)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                PickUpFlashlight();
            }

            return;
        }

        if (Input.GetKeyDown(KeyCode.L))
        {
            SetFlashlightState(!flashlight.enabled);
        }

        if (swayAnimator != null && playerMovement != null)
        {
            bool walking = playerMovement.GetComponent<CharacterController>().velocity.magnitude > 0.1f;
            swayAnimator.SetBool("walking", walking);
        }
    }

    void SetFlashlightState(bool isOn)
    {
        // Main flashlight
        flashlight.enabled = isOn;

        // Outer spill light
        if (spillLight != null)
        {
            spillLight.enabled = isOn;
        }
    }

    void PickUpFlashlight()
    {
        if (TryGetPickupHit(out _))
            EquipFlashlight();
    }

    public bool TryGetPickupHit(out RaycastHit hit)
    {
        hit = default;
        if (!isActiveAndEnabled || hasFlashlight || torchModel == null ||
            torchEquipPoint == null || playerCamera == null)
            return false;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (Physics.Raycast(ray, out hit, pickupRange))
        {
            return hit.collider.CompareTag("Pickupable") &&
                   (hit.transform == torchModel.transform || hit.transform.IsChildOf(torchModel.transform));
        }
        return false;
    }

    void EquipFlashlight()
    {
        hasFlashlight = true;

        if (swayAnimator != null) swayAnimator.enabled = true;

        foreach (Collider col in
            torchModel.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        torchModel.transform.SetParent(torchEquipPoint);

        torchModel.transform.localPosition =
            Vector3.zero;

        torchModel.transform.localRotation =
            Quaternion.Euler(equippedRotation);

        foreach (Renderer rend in
            torchModel.GetComponentsInChildren<Renderer>())
        {
            rend.shadowCastingMode = ShadowCastingMode.Off;
        }

        Debug.Log("Flashlight equipped!");
    }
}
