using UnityEngine;

public class FreeLookCamera : MonoBehaviour
{
    public float mouseSensitivity = 2f;

    private Transform playerBody;
    private float pitch = 0f;

    void Start()
    {
        playerBody = transform.parent;
        LockCursor();
    }

    void Update()
    {
        // Prevent camera movement while paused
        if (Time.timeScale == 0f)
            return;

        // Press ESC to release the mouse
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UnlockCursor();
            return;
        }

        // Left-click to lock the mouse again
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (Input.GetMouseButtonDown(0))
            {
                LockCursor();
            }

            return;
        }

        // Read the latest sensitivity setting
        float sensitivityMultiplier =
            PlayerPrefs.GetFloat("MouseSensitivity", 1f);

        float finalSensitivity =
            mouseSensitivity * sensitivityMultiplier;

        float mouseX =
            Input.GetAxis("Mouse X") * finalSensitivity;

        float mouseY =
            Input.GetAxis("Mouse Y") * finalSensitivity;

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, -89f, 89f);

        transform.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);

        playerBody.Rotate(Vector3.up * mouseX);
    }

    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}