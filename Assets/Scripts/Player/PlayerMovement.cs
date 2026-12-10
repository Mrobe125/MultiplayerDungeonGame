
using UnityEngine;
using UnityEngine.InputSystem;
using Photon.Pun;
using Photon.Realtime;

[RequireComponent(typeof(Rigidbody), typeof(Collider), typeof(Animator))]
[RequireComponent(typeof(PhotonView), typeof(PhotonTransformView), typeof(PhotonAnimatorView))]
public class PlayerMovement : MonoBehaviourPunCallbacks
{
    [Header("Network Identity")]
    [HideInInspector] public int id;
    public Player photonPlayer;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5.0f;
    [SerializeField] private float jumpForce = 5.0f;

    [Header("Camera & Look Settings")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float maxPitch = 80.0f;
    [SerializeField] private float minPitch = -80.0f;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundDistance = 0.2f;

    [Header("Animation Settings")]
    [SerializeField] private float animationDampTime = 0.1f;

    private Animator _anim;
    private Rigidbody rb;

    private Vector2 moveInput;
    private Vector2 lookInput;

    private float cameraPitch;
    private bool isGrounded;
    private bool wasGrounded;

    private bool isLocalPlayer;

    // Animator hashes
    private static readonly int HorizontalHash =
        Animator.StringToHash("Horizontal");

    private static readonly int VerticalHash =
        Animator.StringToHash("Vertical");

    private static readonly int IsJumpHash =
        Animator.StringToHash("IsJump");

    // =====================================================
    // INITIALIZATION
    // =====================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        _anim = GetComponent<Animator>();
    }

    private void Start()
    {
        SetupPlayer();
    }

    private void SetupPlayer()
    {
        isLocalPlayer = photonView.IsMine;

        Debug.Log(
        $"[PlayerMovement] {name} SetupPlayer | IsMine={isLocalPlayer}, " +
        $"Actor={photonView.OwnerActorNr}, cameraTransform={(cameraTransform != null ? cameraTransform.name : "NULL")}"
        );

        if (isLocalPlayer)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            rb.isKinematic = false;

            Debug.Log(
                $"{name}: Local player initialized. " +
                $"Actor: {photonView.OwnerActorNr}"
            );
        }
        else
        {
            // Remote player physics is controlled by Photon synchronization.
            rb.isKinematic = true;

            moveInput = Vector2.zero;
            lookInput = Vector2.zero;

            Debug.Log(
                $"{name}: Remote player initialized. " +
                $"Actor: {photonView.OwnerActorNr}"
            );
        }
    }

    // =====================================================
    // NETWORK INITIALIZATION
    // =====================================================

    [PunRPC]
    public void InitializePlayer(Player player)
    {
        photonPlayer = player;
        id = player.ActorNumber;
    }

    // =====================================================
    // UPDATE
    // =====================================================

    private void Update()
    {
        if (!isLocalPlayer)
            return;

        // Ground check
        wasGrounded = isGrounded;

        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(
                groundCheck.position,
                groundDistance,
                groundLayer
            );
        }
        else
        {
            isGrounded = Physics.Raycast(
                transform.position,
                Vector3.down,
                1.1f,
                groundLayer
            );
        }

        // Reset jump animation when landing.
        if (isGrounded && !wasGrounded && _anim != null)
        {
            _anim.SetBool(IsJumpHash, false);
        }

        HandleLook();
    }

    private void FixedUpdate()
    {
        if (!isLocalPlayer)
            return;

        HandleMovement();
    }

    // =====================================================
    // INPUT SYSTEM CALLBACKS
    // =====================================================

    public void OnMove(InputAction.CallbackContext context)
    {
        if (!photonView.IsMine)
        {
            Debug.LogWarning($"[PlayerMovement] {name} OnMove ignored because photonView.IsMine is false.");
            return;
        }

        moveInput = context.ReadValue<Vector2>();
        Debug.Log($"[PlayerMovement] {name} OnMove | phase={context.phase}, moveInput={moveInput}");
    }

    public void OnLook(InputAction.CallbackContext context)
    {
        if (!photonView.IsMine)
            return;

        lookInput = context.ReadValue<Vector2>();
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (!photonView.IsMine)
            return;

        if (context.performed && isGrounded)
        {
            rb.linearVelocity = new Vector3(
                rb.linearVelocity.x,
                0f,
                rb.linearVelocity.z
            );

            rb.AddForce(
                Vector3.up * jumpForce,
                ForceMode.Impulse
            );

            if (_anim != null)
            {
                _anim.SetBool(IsJumpHash, true);
            }
        }
    }

    // =====================================================
    // CAMERA LOOK
    // =====================================================

    private void HandleLook()
    {
        int sensSetting = PlayerPrefs.GetInt("sens", 1);

        if (sensSetting <= 0)
            sensSetting = 1;

        float mouseX =
            lookInput.x * mouseSensitivity * sensSetting;

        float mouseY =
            lookInput.y * mouseSensitivity * sensSetting;

        // Rotate the player horizontally.
        transform.Rotate(Vector3.up * mouseX);

        // Rotate the camera vertically.
        cameraPitch -= mouseY;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            minPitch,
            maxPitch
        );

        if (cameraTransform != null)
        {
            cameraTransform.localRotation =
                Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    // =====================================================
    // MOVEMENT
    // =====================================================

    private void HandleMovement()
    {
        if (cameraTransform == null)
        {
            Debug.LogWarning($"[PlayerMovement] {name} HandleMovement stopped: cameraTransform is NULL.");
            return;
        }

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection =
            (forward * moveInput.y + right * moveInput.x) * moveSpeed;

        rb.linearVelocity = new Vector3(
            moveDirection.x,
            rb.linearVelocity.y,
            moveDirection.z
        );

        if (moveInput.sqrMagnitude > 0.001f)
        {
            Debug.Log(
                $"[PlayerMovement] {name} HandleMovement | moveInput={moveInput}, " +
                $"rb.isKinematic={rb.isKinematic}, vel={rb.linearVelocity}"
            );
        }

        if (_anim != null)
        {
            _anim.SetFloat(
                HorizontalHash,
                moveInput.x,
                animationDampTime,
                Time.fixedDeltaTime
            );

            _anim.SetFloat(
                VerticalHash,
                moveInput.y,
                animationDampTime,
                Time.fixedDeltaTime
            );
        }
    }
    }
