using UnityEngine;

public class PlayerOrbitCamera : MonoBehaviour
{
    [Header("Target Settings")]
    public Transform target;
    public Vector3 pivotOffset = new Vector3(0, 1.5f, 0);

    [Header("Orbit Settings")]
    public float distance = 5f;

    [Header("Rotation Settings")]
    public float yaw = 0f;
    public float pitch = 15f;
    public float minPitch = 5f;
    public float maxPitch = 40f;
    public float sensitivity = 1.5f;

    [Header("Smoothness")]
    public bool useSmooth = true;
    public float smoothSpeed = 8f;

    private Transform camTransform;
    private Vector3 currentPos;
    private Vector2 lastTouchPos;
    private bool rotating = false;
    private int cameraTouchID = -1; // Track the finger used for camera rotation

    void Start()
    {
        camTransform = transform;

        if (target == null)
        {
            Debug.LogWarning("🎥 Assign the Player to camera target!");
            enabled = false;
            return;
        }

        Vector3 angles = camTransform.eulerAngles;
        yaw = angles.y;
        pitch = Mathf.Clamp(angles.x, minPitch, maxPitch);
        currentPos = camTransform.position;
    }

    void LateUpdate()
    {
        if (!target) return;

        HandleTouchRotation();

        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 pivot = target.position + pivotOffset;
        Vector3 desiredPosition = pivot - rotation * Vector3.forward * distance;

        // Prevent going underground
        if (Physics.Raycast(desiredPosition, Vector3.down, out RaycastHit hit, 2f))
        {
            float groundY = hit.point.y + 0.3f;
            if (desiredPosition.y < groundY)
                desiredPosition.y = groundY;
        }

        if (useSmooth)
        {
            currentPos = Vector3.Lerp(currentPos, desiredPosition, Time.deltaTime * smoothSpeed);
            camTransform.position = currentPos;

            Quaternion targetRot = Quaternion.LookRotation(pivot - camTransform.position);
            camTransform.rotation = Quaternion.Slerp(camTransform.rotation, targetRot, Time.deltaTime * smoothSpeed);
        }
        else
        {
            camTransform.position = desiredPosition;
            camTransform.LookAt(pivot);
        }
    }

    void HandleTouchRotation()
    {
        // ✅ Supports multi-touch (you can move + rotate at same time)
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            // Only use touches on right half of screen for camera
            if (touch.position.x > Screen.width / 2)
            {
                // Begin rotation
                if (touch.phase == TouchPhase.Began && cameraTouchID == -1)
                {
                    cameraTouchID = touch.fingerId;
                    rotating = true;
                    lastTouchPos = touch.position;
                }
                // Move while dragging that same finger
                else if (rotating && touch.fingerId == cameraTouchID && touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - lastTouchPos;
                    lastTouchPos = touch.position;

                    yaw += delta.x * sensitivity * Time.deltaTime * 10f;
                    pitch -= delta.y * sensitivity * Time.deltaTime * 10f;
                }
                // Stop when finger lifts
                else if (touch.fingerId == cameraTouchID && touch.phase == TouchPhase.Ended)
                {
                    rotating = false;
                    cameraTouchID = -1;
                }
            }
        }
    }
}
