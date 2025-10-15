using UnityEngine;
using System.Collections;

namespace TMPro.Examples
{
    public class CameraController : MonoBehaviour
    {
        public enum CameraModes { Follow, Isometric, Free }

        private Transform cameraTransform;
        private Transform dummyTarget;

        public Transform CameraTarget;

        public float FollowDistance = 30.0f;
        public float MaxFollowDistance = 100.0f;
        public float MinFollowDistance = 2.0f;

        public float ElevationAngle = 30.0f;
        public float MaxElevationAngle = 85.0f;
        public float MinElevationAngle = 0f;

        public float OrbitalAngle = 0f;

        public CameraModes CameraMode = CameraModes.Follow;

        public bool MovementSmoothing = true;
        public bool RotationSmoothing = false;
        private bool previousSmoothing;

        public float MovementSmoothingValue = 25f;
        public float RotationSmoothingValue = 5.0f;

        public float MoveSensitivity = 2.0f;

        private Vector3 currentVelocity = Vector3.zero;
        private Vector3 desiredPosition;
        private float mouseX;
        private float mouseY;
        private Vector3 moveVector;
        private float mouseWheel;

        void Awake()
        {
            if (QualitySettings.vSyncCount > 0)
                Application.targetFrameRate = 60;
            else
                Application.targetFrameRate = -1;

            if (Application.platform == RuntimePlatform.IPhonePlayer || Application.platform == RuntimePlatform.Android)
                Input.simulateMouseWithTouches = false;

            cameraTransform = transform;
            previousSmoothing = MovementSmoothing;
        }

        void Start()
        {
            if (CameraTarget == null)
            {
                dummyTarget = new GameObject("Camera Target").transform;
                CameraTarget = dummyTarget;
            }
        }

        void LateUpdate()
        {
            GetPlayerInput();

            if (CameraTarget != null)
            {
                if (CameraMode == CameraModes.Isometric)
                    desiredPosition = CameraTarget.position + Quaternion.Euler(ElevationAngle, OrbitalAngle, 0f) * new Vector3(0, 0, -FollowDistance);
                else if (CameraMode == CameraModes.Follow)
                    desiredPosition = CameraTarget.position + CameraTarget.TransformDirection(Quaternion.Euler(ElevationAngle, OrbitalAngle, 0f) * (new Vector3(0, 0, -FollowDistance)));

                if (MovementSmoothing)
                    cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, desiredPosition, ref currentVelocity, MovementSmoothingValue * Time.fixedDeltaTime);
                else
                    cameraTransform.position = desiredPosition;

                if (RotationSmoothing)
                    cameraTransform.rotation = Quaternion.Lerp(cameraTransform.rotation, Quaternion.LookRotation(CameraTarget.position - cameraTransform.position), RotationSmoothingValue * Time.deltaTime);
                else
                    cameraTransform.LookAt(CameraTarget);
            }
        }

        void GetPlayerInput()
        {
            moveVector = Vector3.zero;
            mouseWheel = Input.GetAxis("Mouse ScrollWheel");

            float touchCount = Input.touchCount;
            bool isRightSide = false;

            // --- Determine if input is on the right side of the screen ---
            if (Input.mousePresent && Input.mousePosition.x > Screen.width / 2)
                isRightSide = true;

            if (touchCount > 0)
            {
                for (int i = 0; i < touchCount; i++)
                {
                    if (Input.GetTouch(i).position.x > Screen.width / 2)
                    {
                        isRightSide = true;
                        break;
                    }
                }
            }

            // Only process controls when user touches/clicks the right half
            if (!isRightSide)
                return;

            // -------------------------
            // Normal Input Handling
            // -------------------------

            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || touchCount > 0)
            {
                mouseWheel *= 10;

                if (Input.GetKeyDown(KeyCode.I))
                    CameraMode = CameraModes.Isometric;

                if (Input.GetKeyDown(KeyCode.F))
                    CameraMode = CameraModes.Follow;

                if (Input.GetKeyDown(KeyCode.S))
                    MovementSmoothing = !MovementSmoothing;

                // Right mouse drag
                if (Input.GetMouseButton(1))
                {
                    mouseY = Input.GetAxis("Mouse Y");
                    mouseX = Input.GetAxis("Mouse X");

                    if (Mathf.Abs(mouseY) > 0.01f)
                        ElevationAngle = Mathf.Clamp(ElevationAngle - mouseY * MoveSensitivity, MinElevationAngle, MaxElevationAngle);

                    if (Mathf.Abs(mouseX) > 0.01f)
                    {
                        OrbitalAngle += mouseX * MoveSensitivity;
                        OrbitalAngle %= 360f;
                    }
                }

                // Touch rotation
                if (touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Moved)
                {
                    Vector2 deltaPosition = Input.GetTouch(0).deltaPosition;
                    ElevationAngle = Mathf.Clamp(ElevationAngle - deltaPosition.y * 0.1f, MinElevationAngle, MaxElevationAngle);
                    OrbitalAngle = (OrbitalAngle + deltaPosition.x * 0.1f) % 360f;
                }

                // Middle mouse drag to pan
                if (Input.GetMouseButton(2))
                {
                    if (dummyTarget == null)
                    {
                        dummyTarget = new GameObject("Camera Target").transform;
                        dummyTarget.position = CameraTarget.position;
                        dummyTarget.rotation = CameraTarget.rotation;
                        CameraTarget = dummyTarget;
                        previousSmoothing = MovementSmoothing;
                        MovementSmoothing = false;
                    }
                    else if (dummyTarget != CameraTarget)
                    {
                        dummyTarget.position = CameraTarget.position;
                        dummyTarget.rotation = CameraTarget.rotation;
                        CameraTarget = dummyTarget;
                        previousSmoothing = MovementSmoothing;
                        MovementSmoothing = false;
                    }

                    mouseY = Input.GetAxis("Mouse Y");
                    mouseX = Input.GetAxis("Mouse X");
                    moveVector = cameraTransform.TransformDirection(mouseX, mouseY, 0);
                    dummyTarget.Translate(-moveVector, Space.World);
                }
            }

            // Pinch to zoom
            if (touchCount == 2)
            {
                Touch touch0 = Input.GetTouch(0);
                Touch touch1 = Input.GetTouch(1);
                if (touch0.position.x > Screen.width / 2 && touch1.position.x > Screen.width / 2)
                {
                    Vector2 touch0PrevPos = touch0.position - touch0.deltaPosition;
                    Vector2 touch1PrevPos = touch1.position - touch1.deltaPosition;
                    float prevTouchDelta = (touch0PrevPos - touch1PrevPos).magnitude;
                    float touchDelta = (touch0.position - touch1.position).magnitude;
                    float zoomDelta = prevTouchDelta - touchDelta;

                    if (Mathf.Abs(zoomDelta) > 0.01f)
                    {
                        FollowDistance = Mathf.Clamp(FollowDistance + zoomDelta * 0.25f, MinFollowDistance, MaxFollowDistance);
                    }
                }
            }

            // Mouse wheel zoom
            if (Mathf.Abs(mouseWheel) > 0.01f)
                FollowDistance = Mathf.Clamp(FollowDistance - mouseWheel * 5.0f, MinFollowDistance, MaxFollowDistance);
        }
    }
}
