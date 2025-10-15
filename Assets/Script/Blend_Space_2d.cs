using System.Collections;
using UnityEngine;

public class Blend_Space_2d : MonoBehaviour
{
    Animator Anim;

    float BlendX = 0f;
    float BlendY = 0f;

    public float Speedup = 2f;
    public float Speeddown = 2f;

    public float MaximumWalkSpeed = 0.5f;
    public float MaximumRunSpeed = 2f;

    public float MoveSpeed = 5f;
    public float JumpHeight = 2f;
    public float Gravity = 9.8f;

    public float GroundCheckDistance = 0.2f;
    bool isGrounded = true;
    bool jumpPlaying = false;
    bool attackPlaying = false;

    float verticalVelocity = 0f;

    // Movement joystick (left side)
    public Joystick movementJoystick;

    // Camera reference & orbit control
    public Transform playerCamera;
    public Vector3 cameraOffset = new Vector3(0, 2f, -4f);
    public float cameraSensitivity = 2f;
    public float cameraSmoothness = 10f;
    public float minVerticalAngle = -30f;
    public float maxVerticalAngle = 60f;

    private Vector2 lastTouchPos;
    private float yaw = 0f;
    private float pitch = 10f;
    private bool rotating = false;

    void Awake()
    {
        Anim = GetComponent<Animator>();
        Anim.SetLayerWeight(1, 0f);
        Anim.SetLayerWeight(2, 0f);

        Vector3 angles = playerCamera.eulerAngles;
        yaw = angles.y;
        pitch = angles.x;
    }

    void Update()
    {
        isGrounded = CheckGrounded();
        HandleMovement();
        HandleTouchCamera();
    }

    void HandleMovement()
    {
        float joyX = movementJoystick.Horizontal;
        float joyY = movementJoystick.Vertical;

        // Determine walk/run speed based on joystick magnitude
        float currentSpeed = MaximumWalkSpeed;
        if (new Vector2(joyX, joyY).magnitude > 0.7f)
            currentSpeed = MaximumRunSpeed;

        // Smooth blend for animation
        BlendX = Mathf.MoveTowards(BlendX, joyX * currentSpeed, Speedup * Time.deltaTime);
        BlendY = Mathf.MoveTowards(BlendY, joyY * currentSpeed, Speedup * Time.deltaTime);

        Anim.SetFloat("BlendX", BlendX);
        Anim.SetFloat("BlendY", BlendY);

        // Movement relative to camera direction
        Vector3 camForward = playerCamera.forward;
        camForward.y = 0;
        camForward.Normalize();

        Vector3 camRight = playerCamera.right;
        camRight.y = 0;
        camRight.Normalize();

        Vector3 move = (camRight * BlendX + camForward * BlendY) * MoveSpeed;

        // Apply gravity
        if (isGrounded)
        {
            if (verticalVelocity < 0f) verticalVelocity = 0f;
        }
        else
        {
            verticalVelocity -= Gravity * Time.deltaTime;
        }

        move.y = verticalVelocity;

        transform.Translate(move * Time.deltaTime, Space.World);

        // 🟢 FIXED ROTATION:
        // Player always faces the same direction as the camera (for strafing system)
        Vector3 cameraForward = playerCamera.forward;
        cameraForward.y = 0;
        cameraForward.Normalize();
        if (cameraForward.sqrMagnitude > 0.001f)
            transform.forward = Vector3.Lerp(transform.forward, cameraForward, Time.deltaTime * 10f);
    }

    // 🟢 Touch-based camera orbit (right side of screen)
    void HandleTouchCamera()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            // Right half of screen controls camera
            if (touch.position.x > Screen.width / 2)
            {
                if (touch.phase == TouchPhase.Began)
                {
                    rotating = true;
                    lastTouchPos = touch.position;
                }
                else if (touch.phase == TouchPhase.Moved && rotating)
                {
                    Vector2 delta = touch.position - lastTouchPos;
                    lastTouchPos = touch.position;

                    yaw += delta.x * cameraSensitivity * Time.deltaTime * 10f;
                    pitch -= delta.y * cameraSensitivity * Time.deltaTime * 10f;
                    pitch = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);
                }
                else if (touch.phase == TouchPhase.Ended)
                {
                    rotating = false;
                }
            }
        }

        // Apply smooth orbiting camera position
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 desiredPos = transform.position + rotation * cameraOffset;

        playerCamera.position = Vector3.Lerp(playerCamera.position, desiredPos, Time.deltaTime * cameraSmoothness);
        playerCamera.LookAt(transform.position + Vector3.up * 1.5f);
    }

    public void OnJumpButtonPressed()
    {
        if (!jumpPlaying && isGrounded)
            StartCoroutine(PlayJump());
    }

    public void OnAttackButtonPressed()
    {
        if (!attackPlaying)
            StartCoroutine(PlayAttack());
    }

    IEnumerator PlayJump()
    {
        jumpPlaying = true;
        isGrounded = false;

        Anim.SetLayerWeight(1, 1f);
        Anim.Play("Jump", 1, 0f);

        verticalVelocity = Mathf.Sqrt(2 * Gravity * JumpHeight);

        while (!isGrounded)
            yield return null;

        Anim.SetLayerWeight(1, 0f);
        jumpPlaying = false;
    }

    IEnumerator PlayAttack()
    {
        attackPlaying = true;
        Anim.SetLayerWeight(2, 1f);

        float attackLength = Anim.GetCurrentAnimatorStateInfo(2).length;
        yield return new WaitForSeconds(attackLength);

        Anim.SetLayerWeight(2, 0f);
        attackPlaying = false;
    }

    private bool CheckGrounded()
    {
        return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, GroundCheckDistance + 0.1f);
    }
}
