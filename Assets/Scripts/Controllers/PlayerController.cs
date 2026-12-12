using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Room Tracking")]
    [SerializeField] Room StartingRoom;
    [SerializeField] RoomTracker RoomTracker;

    [Header("Input")]
    public InputActionAsset InputActions;

    [Header("View")]
    public Transform HeadJoint;
    public Camera PlayerCamera;

    [Header("Movement")]
    public bool IsHeadBobEnabled = true;

    [Header("Audio")]
    [SerializeField] PlayerAudioManager AudioManager;

    [Header("Torch")]
    [SerializeField] GameObject TorchLight;
    [SerializeField] AudioSource TorchOnAudio;
    [SerializeField] AudioSource TorchOffAudio;

    [Header("Agitation")]
    [SerializeField] AgitationEmitter sprintAgitation;
    [SerializeField] AgitationEmitter walkAgitation;

    const float _maxStamina = 100f;
    const float _staminaRegenRate = 5f;
    const float _staminaDrainRate = 10f;
    const float _staminaChangeEpsilon = 0.01f;
    const float _staminaRegenDelay = 2f; // in seconds
    const float _exhaustedStaminaRegenDelay = 5f; // longer delay when stamina is fully drained
    const float FootstepDistanceThreshold = 2.5f; // distance player must travel before triggering next footstep sound

    readonly float _sprintMultiplier = 2f;
    const float _headForwardOffset = 0.9f;

    Vector2 _moveInput = new();
    float _moveSpeed = 5f;
    float _lookSpeed = 0.150f;
    bool _isSprinting = false;
    float _maxPitch = 70f;
    float _pitch;

    float _headHeight;
    float _headBobFrequency = 10f;
    float _headBobAmplitude = 0.1f;

    float _stamina = _maxStamina;
    float _lastDisplayedStamina = -1f;
    float _staminaRegenTimer = 0f;

    CharacterController _characterController;
    private float _colliderRadius;
    Vector3 _velocity;
    float _distanceTraveled = 0f;

    bool _isTorchEnabled = false;
    bool _isInitialized;

    bool _inventoryInputBlocked;
    PlayerItemController _items;
    public bool GameplayInputBlocked => Time.timeScale <= 0f || StartupLocked || _inventoryInputBlocked || (_items != null && !_items.GameplayActive);
    int _lookUnlockFrame;
    public bool StartupLocked { get; private set; }
    public bool IsInitialized => _isInitialized;
    public Room StartingRoomForWakeUp => StartingRoom;
    public void SetStartupLocked(bool locked)
    {
        StartupLocked = locked;
        _moveInput = Vector2.zero; _isSprinting = false; _velocity = Vector3.zero; _distanceTraveled = 0;
        sprintAgitation?.StopContinuous(); walkAgitation?.StopContinuous();
        if (!locked) { _lookUnlockFrame = Time.frameCount + 1; _pitch = 0; GetPitchTransform().localRotation = Quaternion.identity; }
    }
    public float Stamina => _stamina;

    public void SetInventoryInputBlocked(bool blocked)
    {
        _inventoryInputBlocked = blocked;
        if (!blocked) return;
        _moveInput = Vector2.zero;
        _isSprinting = false;
        sprintAgitation?.StopContinuous();
        walkAgitation?.StopContinuous();
        AudioManager?.SetSprinting(false);
        AudioManager?.SetRecovering(_stamina < _maxStamina, _stamina / _maxStamina);
    }

    public bool RestoreStamina(float amount)
    {
        if (!float.IsFinite(amount) || amount <= 0f || _stamina >= _maxStamina) return false;
        _stamina = Mathf.Min(_maxStamina, _stamina + amount);
        AudioManager?.SetSprinting(_isSprinting && IsMoving());
        AudioManager?.SetRecovering(!(_isSprinting && IsMoving()) && _stamina < _maxStamina, _stamina / _maxStamina);
        return true;
    }

    void InitializeStartingRoom()
    {
        if (StartingRoom == null)
        {
            Debug.LogWarning("PlayerController: StartingRoom is not assigned.");
            return;
        }
        if (RoomTracker == null)
        {
            Debug.LogWarning("PlayerController: RoomTracker is not assigned.");
            return;
        }

        RoomTracker.Initialize(StartingRoom);

        if (StartingRoom.PlayerSpawnPoint != null)
        {
            transform.SetPositionAndRotation(StartingRoom.PlayerSpawnPoint.transform.position, StartingRoom.PlayerSpawnPoint.transform.rotation);
        }
        else
        {
            Debug.LogWarning($"PlayerController: StartingRoom '{StartingRoom.name}' has no PlayerSpawnPoint assigned.");
        }
    }

    void OnDisable()
    {
        sprintAgitation?.StopContinuous();
        walkAgitation?.StopContinuous();
    }

    void Start()
    {
        _items = GetComponent<PlayerItemController>();
        InitializeStartingRoom();
        _characterController = GetComponent<CharacterController>();
        _colliderRadius = _characterController.radius;
        _velocity = Vector3.zero;

        _pitch = NormalizePitch(GetPitchTransform().localEulerAngles.x);
        Cursor.lockState = CursorLockMode.Locked;

        _headHeight = GetPitchTransform().localPosition.y;

        if (InputActions == null)
        {
            Debug.LogError("InputActions asset is not assigned in the inspector.");
            return;
        }
        // disable all action maps and then enable the Player action map
        foreach (var map in InputActions.actionMaps)
        {
            map.Disable();
        }
        InputActions.FindActionMap("Player").Enable();

        _isInitialized = true;
    }

    bool IsMoving()
    {
        return _moveInput.sqrMagnitude > 0.01f;
    }

    void Update()
    {
        if (!_isInitialized || _characterController == null)
        {
            return;
        }

        if (StartupLocked) return;
        ProcessMovement();
        MaintainHeadForwardOffset();
        HeadBob();
    }

    void MaintainHeadForwardOffset()
    {
        if (HeadJoint == null) return;

        Vector3 localPosition = GetPitchTransform().localPosition;
        // Keep the eye point in front of the open neck, including when movement stops.
        localPosition.z = _headForwardOffset;
        GetPitchTransform().localPosition = localPosition;
    }

    private void ProcessMovement()
    {
        if (GameplayInputBlocked) { _moveInput = Vector2.zero; _isSprinting = false; }
        bool isSprinting = _isSprinting && IsMoving() && _stamina > 0f;

        // Drain stamina if sprinting
        // Regen stamina if not sprinting, but only after a delay
        if (isSprinting)
        {
            _stamina = Mathf.Max(0, _stamina - Time.deltaTime * _staminaDrainRate);
            _staminaRegenTimer = 0f; // reset regen timer when sprinting
        }
        else
        {
            if (_stamina < _maxStamina)
            {
                _staminaRegenTimer += Time.deltaTime;
                float regenDelay = _stamina <= 0 ? _exhaustedStaminaRegenDelay : _staminaRegenDelay;
                if (_staminaRegenTimer >= regenDelay)
                {
                    _stamina = Mathf.Min(_maxStamina, _stamina + Time.deltaTime * _staminaRegenRate);
                }
            }
        }

        if (_stamina <= 0) _isSprinting = false;

        // Breathing audio follows stamina state:
        // full stamina = normal, draining stamina = sprinting, below full = recovering.
        if (AudioManager != null)
        {
            AudioManager.SetSprinting(isSprinting);
            AudioManager.SetRecovering(!isSprinting && _stamina < _maxStamina, _stamina / _maxStamina);
        }

        float speed = isSprinting ? _moveSpeed * _sprintMultiplier : _moveSpeed;

        // Build movement in world space (transform.right/forward respects yaw rotation)
        Vector3 move = transform.right * _moveInput.x + transform.forward * _moveInput.y;

        // Footstep audio
        if (AudioManager != null && IsMoving())
        {
            _distanceTraveled += speed * Time.deltaTime * (_isSprinting ? 1 / _sprintMultiplier : 1f);
            float currentFootstepThreshold = FootstepDistanceThreshold;
            if (_distanceTraveled >= currentFootstepThreshold)
            {
                AudioManager.PlayRandomFootstep(isSprinting);
                _distanceTraveled = 0f;
            }
        }

        // Apply gravity
        if (_characterController.isGrounded)
            _velocity.y = -2f; // small downward force to keep grounded
        else
            _velocity.y += Physics.gravity.y * Time.deltaTime;

        Vector3 delta = (move * speed + _velocity) * Time.deltaTime;
        bool wasGrounded = _characterController.isGrounded;
        Vector3 before = transform.position;
        _characterController.Move(delta);
        bool groundedMoved = IsMoving() && wasGrounded && _characterController.isGrounded &&
            Vector3.ProjectOnPlane(transform.position - before, Vector3.up).sqrMagnitude > 0.000001f;
        sprintAgitation?.TickContinuous(isSprinting && _stamina > 0f && groundedMoved, Time.deltaTime);
        walkAgitation?.TickContinuous(!isSprinting && groundedMoved, Time.deltaTime);
    }

    void ProcessLook(InputValue value)
    {
        if (GameplayInputBlocked || Time.frameCount <= _lookUnlockFrame || Cursor.lockState != CursorLockMode.Locked) return;
        Vector2 input = value.Get<Vector2>();
        float mouseX = input.x * _lookSpeed;
        float mouseY = input.y * _lookSpeed;

        _pitch = Mathf.Clamp(_pitch - mouseY, -_maxPitch, _maxPitch);
        float yaw = transform.localEulerAngles.y + mouseX;

        GetPitchTransform().localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        transform.localEulerAngles = new Vector3(0, yaw, 0);
    }

    void HeadBob()
    {
        if (!IsHeadBobEnabled) return;

        Vector3 headJointPosition = GetPitchTransform().localPosition;
        bool isMoving = _moveInput.magnitude > 0.1f;

        if (isMoving)
        {
            float bobAmount = Mathf.Sin(Time.time * _headBobFrequency) * _headBobAmplitude;
            // Apply bob around baseline height to avoid frame-to-frame accumulation.
            headJointPosition.y = _headHeight + bobAmount;
        }
        else
        {
            headJointPosition.y = Mathf.Lerp(headJointPosition.y, _headHeight, Time.deltaTime * _headBobFrequency);
        }

        GetPitchTransform().localPosition = headJointPosition;
    }

    void OnMove(InputValue value)
    {
        Vector2 input = value.Get<Vector2>();
        _moveInput = GameplayInputBlocked ? Vector2.zero : input;
    }

    void OnLook(InputValue value)
    {
        ProcessLook(value);
    }

    void OnSprint(InputValue value)
    {
        _isSprinting = !GameplayInputBlocked && value.isPressed && _stamina > 0f;
    }

    Transform GetPitchTransform()
    {
        if (HeadJoint != null)
        {
            return HeadJoint;
        }

        if (PlayerCamera != null)
        {
            return PlayerCamera.transform;
        }

        return transform;
    }

    float NormalizePitch(float pitch)
    {
        return pitch > 180f ? pitch - 360f : pitch;
    }

    public int CurrentGait
    {
        get
        {
            if (_moveInput.magnitude < 0.1f)
                return 0; // Idle
            else if (_isSprinting)
                return 2; // Run
            else
                return 1; // Walk
        }
    }

    public float Speed()
    {
        return new Vector3(_moveInput.x * _moveSpeed, 0, _moveInput.y * _moveSpeed).magnitude;
    }

    public void EnableTorch()
    {
        _isTorchEnabled = true;
    }

    void OnTorch(InputValue value)
    {
        if (GameplayInputBlocked || !_isTorchEnabled) return; // Player need to find a torch ingame
        if (TorchLight != null && value.isPressed)
        {
            bool isActive = TorchLight.activeSelf;
            TorchLight.SetActive(!isActive);
            if (!isActive)
            {
                TorchOnAudio?.Play();
            }
            else
            {
                TorchOffAudio?.Play();
            }
        }
    }

    /// <summary>Checks the actual player capsule against the target room's floor and solid geometry.</summary>
    public bool CanTeleportTo(Room target, Vector3 position, Quaternion rotation)
    {
        if (target == null || !target.gameObject.activeInHierarchy ||
            !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)) return false;
        var controller = GetComponent<CharacterController>();
        Transform floor = target.transform.Find("Floor");
        if (controller == null || floor == null) return false;
        Vector3 local = target.transform.InverseTransformPoint(position);
        if (Mathf.Abs(local.x) > Room.RoomSize.x * 0.5f - 0.5f ||
            Mathf.Abs(local.z) > Room.RoomSize.z * 0.5f - 0.5f || Mathf.Abs(local.y) > 1.5f) return false;
        bool supported = false;
        foreach (RaycastHit hit in Physics.RaycastAll(position + Vector3.up * 0.5f, Vector3.down,
                     1f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.collider.transform.IsChildOf(floor) && hit.normal.y > 0.7f) { supported = true; break; }
        if (!supported) return false;

        Vector3 scale = transform.lossyScale;
        float radius = controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        float halfHeight = Mathf.Max(radius, controller.height * Mathf.Abs(scale.y) * 0.5f);
        Vector3 center = position + rotation * Vector3.Scale(controller.center, scale) + Vector3.up * 0.05f;
        Vector3 segment = Vector3.up * (halfHeight - radius);
        foreach (Collider obstacle in Physics.OverlapCapsule(center - segment, center + segment,
                     Mathf.Max(0.01f, radius - 0.025f), ~0, QueryTriggerInteraction.Ignore))
            if (!obstacle.transform.IsChildOf(transform)) return false;
        return true;
    }

    public bool TryTeleportTo(Room target, Vector3 position, Quaternion rotation)
    {
        var tracker = RoomTracker != null ? RoomTracker : GetComponentInChildren<RoomTracker>();
        if (tracker == null || !CanTeleportTo(target, position, rotation)) return false;
        var controller = GetComponent<CharacterController>();
        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        try
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
            _velocity = Vector3.zero;
            _distanceTraveled = 0f;
            _pitch = 0f;
            Transform pitchTransform = GetPitchTransform();
            if (pitchTransform != transform) pitchTransform.localRotation = Quaternion.identity;
            sprintAgitation?.StopContinuous();
            walkAgitation?.StopContinuous();
            tracker.Initialize(target);
        }
        finally { controller.enabled = wasEnabled; }
        Physics.SyncTransforms();
        return true;
    }

    public void SetStartingRoom(Room room)
    {
        StartingRoom = room;
        InitializeStartingRoom();
    }
}
