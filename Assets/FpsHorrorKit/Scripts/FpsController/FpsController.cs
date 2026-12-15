namespace FpsHorrorKit
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Unity.Cinemachine;
    using TMPro;
    using UnityEngine.UI;

    [RequireComponent(typeof(CharacterController))]
    public class FpsController : MonoBehaviour
    {
        [Header("Movement Settings")]
        public float walkSpeed = 4.0f;
        public float sprintSpeed = 7.0f;
        public float rotationSpeed = 1.0f;
        public float accelerationRate = 10.0f;
        public float decelerationRate = 10f;

        [Header("Crouch")]
        public float crouchSpeed = 2f;
        public float crouchHeight = 1.1f;
        public float crouchCameraDrop = 0.55f;
        public bool IsCrouching { get; private set; }

        [Header("Jump Settings")]
        public float jumpHeight = 2f;
        public float gravity = -20f;
        public float jumpCooldown = 0.2f;

        [Header("Grounded Settings")]
        public float groundedOffset = .85f;
        public float groundedRadius = 0.3f;
        public LayerMask groundLayers;

        [Header("Camera Settings")]
        public CinemachineCamera virtualCamera;
        public float maxCameraPitch = 70f;
        public float minCameraPitch = -70f;

        [Header("Headbob Settings")]
        public CinemachineBasicMultiChannelPerlin headBob;
        public float headBobAcceleration = 10f;
        public float idleBobAmp = .5f;
        public float idleBobFreq = 1f;
        public float walkBobAmp = 3f;
        public float walkBobFreq = 1f;
        public float sprintBobAmp = 4f;
        public float sprintBobFreq = 3f;

        [Header("Interact Settings")]
        public bool isInteracting = false;

        private CharacterController characterController;
        private FpsAssetsInputs _input;

        private Vector3 velocity;
        private bool isGrounded;
        private float jumpCooldownTimer;
        private float cameraPitch;
        private float standingHeight;
        private Vector3 standingCenter;
        private Vector3 standingCameraPosition;
        private TextMeshProUGUI crouchIndicator;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            var playerInput = GetComponent<PlayerInput>();
            _input = GetComponent<FpsAssetsInputs>();
            standingHeight = characterController.height;
            standingCenter = characterController.center;
            if (virtualCamera != null) standingCameraPosition = virtualCamera.transform.localPosition;
            CreateCrouchIndicator();
        }

        private void Start()
        {
            if (virtualCamera == null)
            {
                Debug.LogError("Cinemachine Virtual Camera is not assigned.");
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
                SetCrouching(!IsCrouching);

            HandleMovement();
            HandleGravity();
            HandleJumping();
            GroundedCheck();
        }
        private void LateUpdate()
        {
            HandleRotation();
        }
        private void HandleMovement()
        {
            if (isInteracting)
            {
                _input.move = Vector2.zero;
                velocity = Vector3.zero;

                headBob.AmplitudeGain = idleBobAmp;
                headBob.FrequencyGain = idleBobFreq;
                return;
            }

            HeadBob();

            Vector2 input = _input.move;
            Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;

            float targetSpeed = IsCrouching ? crouchSpeed : (_input.sprint ? sprintSpeed : walkSpeed);

            if (moveDirection != Vector3.zero)
            {
                velocity.x = Mathf.Lerp(velocity.x, targetSpeed * moveDirection.x, Time.deltaTime * accelerationRate);
                velocity.z = Mathf.Lerp(velocity.z, targetSpeed * moveDirection.z, Time.deltaTime * accelerationRate);
            }
            else
            {
                velocity.x = Mathf.Lerp(velocity.x, 0, Time.deltaTime * decelerationRate);
                velocity.z = Mathf.Lerp(velocity.z, 0, Time.deltaTime * decelerationRate);
            }

            characterController.Move(new Vector3(velocity.x, 0, velocity.z) * Time.deltaTime);
        }

        private void SetCrouching(bool crouching)
        {
            IsCrouching = crouching;
            float height = crouching ? Mathf.Min(crouchHeight, standingHeight) : standingHeight;
            characterController.height = height;
            characterController.center = crouching
                ? standingCenter - Vector3.up * ((standingHeight - height) * 0.5f)
                : standingCenter;
            if (virtualCamera != null)
                virtualCamera.transform.localPosition = standingCameraPosition + (crouching ? Vector3.down * crouchCameraDrop : Vector3.zero);
            if (crouchIndicator != null) crouchIndicator.gameObject.SetActive(crouching);
        }

        private void CreateCrouchIndicator()
        {
            GameObject canvasObject = new GameObject("CrouchIndicatorCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            canvasObject.AddComponent<CanvasScaler>();
            GameObject textObject = new GameObject("CrouchIndicator");
            textObject.transform.SetParent(canvas.transform, false);
            crouchIndicator = textObject.AddComponent<TextMeshProUGUI>();
            crouchIndicator.text = "CROUCHED  [C]";
            crouchIndicator.fontSize = 22;
            crouchIndicator.color = new Color(0.85f, 0.8f, 0.8f);
            crouchIndicator.alignment = TextAlignmentOptions.BottomRight;
            RectTransform rect = crouchIndicator.rectTransform;
            rect.anchorMin = new Vector2(0.72f, 0.03f);
            rect.anchorMax = new Vector2(0.97f, 0.11f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            textObject.SetActive(false);
        }

        private void HandleRotation()
        {
            if (isInteracting) { return; }

            Vector2 lookInput = _input.look;
            cameraPitch += lookInput.y * rotationSpeed;
            cameraPitch = Mathf.Clamp(cameraPitch, minCameraPitch, maxCameraPitch);

            virtualCamera.transform.localEulerAngles = new Vector3(cameraPitch, 0, 0);
            transform.Rotate(Vector3.up * lookInput.x * rotationSpeed);
        }
        private void GroundedCheck()
        {
            // set sphere position, with offset
            Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - groundedOffset, transform.position.z);
            isGrounded = Physics.CheckSphere(spherePosition, groundedRadius, groundLayers, QueryTriggerInteraction.Ignore);
        }

        private void HandleGravity()
        {
            if (isGrounded && velocity.y < 0)
            {
                velocity.y = -2f;
            }
            velocity.y += gravity * Time.deltaTime;
            characterController.Move(Vector3.up * velocity.y * Time.deltaTime);
        }

        private void HandleJumping()
        {
            if (jumpCooldownTimer > 0)
            {
                jumpCooldownTimer -= Time.deltaTime;
            }

            if (isGrounded)
            {
                if (_input.jump && jumpCooldownTimer <= 0)
                {
                    velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    jumpCooldownTimer = jumpCooldown;
                }
            }
            else
            {
                _input.jump = false;
            }
        }

        private void HeadBob()
        {
            float moveMagnitude = _input.move.magnitude; // Hareket miktarını hesapla
            float targetAmp = moveMagnitude > 0 ? (_input.sprint ? sprintBobAmp : walkBobAmp) : idleBobAmp;
            float targetFreq = moveMagnitude > 0 ? (_input.sprint ? sprintBobFreq : walkBobFreq) : idleBobFreq;

            headBob.AmplitudeGain = Mathf.Lerp(headBob.AmplitudeGain, targetAmp, Time.deltaTime * headBobAcceleration);
            headBob.FrequencyGain = Mathf.Lerp(headBob.FrequencyGain, targetFreq, Time.deltaTime * headBobAcceleration);
        }
        private void OnDrawGizmosSelected()
        {
            Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
            Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

            if (isGrounded) Gizmos.color = transparentGreen;
            else Gizmos.color = transparentRed;

            // when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
            Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - groundedOffset, transform.position.z), groundedRadius);
        }
    }
}
