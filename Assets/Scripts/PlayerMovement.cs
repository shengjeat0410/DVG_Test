
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;

    [Header("Crouch Settings")]
    public KeyCode crouchKey = KeyCode.LeftControl;
    public float crouchHeight = 1f;
    public float crouchSpeed = 2.5f;
    public float crouchTransitionSpeed = 5f;
    public Transform playerCamera;

    [Header("Standing Obstruction")]
    public LayerMask obstructionLayer = ~0;

    [Header("Runtime Debug")]
    public bool isCrouching;

    private CharacterController controller;
    private float verticalVelocity;
    private float gravity = -9.81f;

    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 standingCameraPosition;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        standingHeight = controller.height;
        standingCenter = controller.center;

        if (playerCamera != null)
        {
            standingCameraPosition = playerCamera.localPosition;
        }
    }

    void Update()
    {
        HandleCrouch();
        HandleMovement();
    }

    void HandleMovement()
    {
        float x = 0f;
        float z = 0f;

        if (Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.D)) x += 1f;
        if (Input.GetKey(KeyCode.W)) z += 1f;
        if (Input.GetKey(KeyCode.S)) z -= 1f;

        float currentSpeed = isCrouching
            ? crouchSpeed
            : moveSpeed;

        Vector3 move = transform.right * x
                     + transform.forward * z;

        move = move.normalized * currentSpeed;

        if (controller.isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    void HandleCrouch()
    {
        bool wantsToCrouch = Input.GetKey(crouchKey);

        if (wantsToCrouch)
        {
            isCrouching = true;
        }
        else
        {
            isCrouching = !CanStandUp();
        }

        float targetHeight = isCrouching
            ? Mathf.Clamp(
                crouchHeight,
                controller.radius * 2f,
                standingHeight)
            : standingHeight;

        controller.height = Mathf.MoveTowards(
            controller.height,
            targetHeight,
            crouchTransitionSpeed * Time.deltaTime
        );

        // Keep the player's feet at the same height.
        float heightDifference =
            standingHeight - controller.height;

        controller.center = standingCenter
            - Vector3.up * heightDifference * 0.5f;

        // Lower the camera and attached flashlight.
        if (playerCamera != null)
        {
            playerCamera.localPosition =
                standingCameraPosition
                - Vector3.up * heightDifference;
        }
    }

    bool CanStandUp()
    {
        float currentHeight = controller.height;
        if (currentHeight >= standingHeight - 0.01f)
            return true;

        float radius = controller.radius * 0.95f;

        Vector3 bottom = transform.TransformPoint(
            standingCenter
            - Vector3.up * (currentHeight * 0.5f)
        );

        Vector3 lowerPoint =
            bottom + transform.up * radius;

        Vector3 upperPoint =
            bottom + transform.up *
            (currentHeight - radius);

        Collider[] hits = Physics.OverlapCapsule(
            lowerPoint,
            upperPoint,
            radius,
            obstructionLayer,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in hits)
        {
            if (hit.transform == transform ||
                hit.transform.IsChildOf(transform))
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
