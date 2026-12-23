using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public Camera cam;
    public TouchControls touch;

    public float moveSpeed = 5.2f;
    public float sprintMultiplier = 1.35f;
    public float jumpSpeed = 5.4f;
    public float gravity = 18f;
    public float mouseSensitivity = 2.2f;
    public float touchLookSensitivity = 0.13f;
    public float pitchMin = -85f;
    public float pitchMax = 85f;

    public bool controlEnabled = true;

    CharacterController cc;
    float yaw;
    float pitch;
    float verticalVel;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        yaw = transform.eulerAngles.y;
    }

    public void SetControl(bool on)
    {
        controlEnabled = on;
        if (!on) verticalVel = 0f;
        bool lockCursor = on && !Application.isMobilePlatform;
        Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !lockCursor;
    }

    public void Look(float dxDegrees, float dyDegrees)
    {
        yaw += dxDegrees;
        pitch = Mathf.Clamp(pitch - dyDegrees, pitchMin, pitchMax);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cam != null) cam.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    public void AddRecoil(float upDegrees)
    {
        pitch = Mathf.Clamp(pitch - upDegrees, pitchMin, pitchMax);
    }

    public void Teleport(Vector3 position)
    {
        bool wasEnabled = cc.enabled;
        cc.enabled = false;
        transform.position = position;
        cc.enabled = wasEnabled;
        verticalVel = 0f;
    }

    void Update()
    {
        if (!controlEnabled || cc == null) return;

        float mx = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
        float my = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
        if (mx != 0f || my != 0f) Look(mx, my);

        Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        bool jump = Input.GetKeyDown(KeyCode.Space);
        bool sprint = Input.GetKey(KeyCode.LeftShift);

        if (touch != null)
        {
            if (touch.Move.sqrMagnitude > 0.0004f) move = touch.Move;
            Vector2 ld = touch.LookDelta;
            if (ld.sqrMagnitude > 0f) Look(ld.x * touchLookSensitivity, ld.y * touchLookSensitivity);
            jump |= touch.JumpPressed;
        }

        if (move.sqrMagnitude > 1f) move.Normalize();
        Vector3 wish = transform.right * move.x + transform.forward * move.y;

        if (cc.isGrounded)
        {
            if (verticalVel < 0f) verticalVel = -2f;
            if (jump) verticalVel = jumpSpeed;
        }
        verticalVel -= gravity * Time.deltaTime;

        float speed = moveSpeed * (sprint ? sprintMultiplier : 1f);
        cc.Move((wish * speed + Vector3.up * verticalVel) * Time.deltaTime);
    }
}
