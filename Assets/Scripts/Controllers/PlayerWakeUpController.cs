using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerController))]
public class PlayerWakeUpController : MonoBehaviour
{
    [Header("Animation")]
    public AnimationClip Clip;
    [SerializeField, HideInInspector] AnimationClip animatorSourceClip;
    [Min(.5f)] public float Duration = 4f;
    [Range(.05f, 1f)] public float SettleSeconds = .3f;
    [Header("Orbit camera")]
    [Tooltip("Angles around the player, measured from behind their final facing direction.")]
    public float OrbitStartAngle = -65f;
    public float OrbitEndAngle = 0f;
    [Min(1f)] public float OrbitStartRadius = 8f;
    [Min(1f)] public float OrbitEndRadius = 6f;
    [Min(0f)] public float OrbitHeight = 3.5f;
    [Min(.1f)] public float FirstPersonBlendSeconds = 1.1f;
    [Min(0f)] public float RevealSeconds = .35f;
    [Min(.01f)] public float FloorClearance = .2f;
    [Min(.01f)] public float CameraCollisionRadius = .2f;
    public LayerMask CameraObstructions = Physics.DefaultRaycastLayers;
    [Tooltip("Hide the head again before the camera enters its geometry (world metres).")]
    [Min(.1f)] public float HeadHideDistance = 1.2f;
    public bool IsRunning { get; private set; }
    public float Elapsed { get; private set; }

    PlayerController player;
    GameManager manager;
    Animator animator;
    Transform cameraTransform, head, hips;
    WakeUpEyelids eyelids;
    CanvasGroup reveal;
    int originalCullingMask, headLayerMask;
    GameObject overlay;
    Vector3 cameraLocalPosition, rootPosition;
    Quaternion cameraLocalRotation, rootRotation;
    float animatorSpeed;
    bool rootMotion;
    int layer = -1;
    int state;
    float[] weights;
    bool restored;
    RuntimeAnimatorController originalController;
    AnimatorOverrideController clipOverride;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        player.SetStartupLocked(true);
        overlay = new GameObject("Wake-up eyelids", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = short.MaxValue;
        var graphic = new GameObject("Eyelids", typeof(RectTransform), typeof(CanvasRenderer), typeof(WakeUpEyelids));
        graphic.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)graphic.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        eyelids = graphic.GetComponent<WakeUpEyelids>(); eyelids.raycastTarget = true;
        eyelids.SetOpenness(0);
        reveal = overlay.AddComponent<CanvasGroup>();
    }

    public bool Begin(GameManager owner)
    {
        if (IsRunning || restored) return false;
        manager = owner;
        animator = GetComponentInChildren<Animator>();
        if (Clip == null || animator == null || !animator.isHuman || !animator.avatar.isValid || player.PlayerCamera == null)
            return Fail("Standup2, a valid Humanoid animator, and a player camera are required.");
        layer = animator.GetLayerIndex("StandUp");
        state = Animator.StringToHash("StandUp.WakeUp");
        if (layer < 0 || !animator.HasState(layer, state)) return Fail("The StandUp.WakeUp animator state is missing.");
        originalController = animator.runtimeAnimatorController;
        clipOverride = new AnimatorOverrideController(originalController);
        var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
        clipOverride.GetOverrides(overrides);
        
        for (int i = 0; i < overrides.Count; i++)
            if (overrides[i].Key == animatorSourceClip) overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, Clip);
        clipOverride.ApplyOverrides(overrides);
        animator.runtimeAnimatorController = clipOverride;
        cameraTransform = player.PlayerCamera.transform;
        cameraLocalPosition = cameraTransform.localPosition; cameraLocalRotation = cameraTransform.localRotation;
        originalCullingMask = player.PlayerCamera.cullingMask;
        int headLayer = LayerMask.NameToLayer("PlayerHead");
        headLayerMask = headLayer >= 0 ? 1 << headLayer : 0;
        if (player.StartingRoomForWakeUp != null && player.StartingRoomForWakeUp.TryGetDoorPosition(RoomDirection.North, out Vector3 door))
        {
            Vector3 direction = Vector3.ProjectOnPlane(door - transform.position, Vector3.up);
            if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction);
        }
        rootPosition = transform.position; rootRotation = transform.rotation;
        animatorSpeed = animator.speed; rootMotion = animator.applyRootMotion;
        weights = new float[animator.layerCount];
        for (int i = 0; i < weights.Length; i++) weights[i] = animator.GetLayerWeight(i);
        animator.applyRootMotion = false;
        animator.SetLayerWeight(layer, 0); animator.Update(0);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) return Fail("The Humanoid avatar has no head bone.");
        hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        for (int i = 1; i < weights.Length; i++) animator.SetLayerWeight(i, i == layer ? 1 : 0);
        animator.speed = 0;
        IsRunning = true; Elapsed = 0;
        Sample(); FollowCamera();
        return true;
    }
    bool Fail(string message)
    {
        Debug.LogError("Wake-up: " + message, this);
        return false; // Keep screen black and gameplay locked on an invalid setup.
    }
    void Update()
    {
        if (!IsRunning) return;
        if (manager.currentState != GameState.Starting || Time.timeScale <= 0) return;
        Elapsed = Mathf.Min(Duration, Elapsed + Time.deltaTime);
        Sample();
    }
    void Sample()
    {
        float motionDuration = Mathf.Max(.1f, Duration - SettleSeconds);
        animator.Play(state, layer, Mathf.Clamp01(Elapsed / motionDuration) * .9999f);
        animator.Update(0);
        float settle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(motionDuration, Duration, Elapsed));
        animator.SetLayerWeight(layer, 1 - settle);
        // An external shot reveals from black, rather than looking through eyelids.
        reveal.alpha = RevealSeconds <= 0f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, Elapsed / RevealSeconds);
    }
    void LateUpdate()
    {
        if (!IsRunning) return;
        transform.SetPositionAndRotation(rootPosition, rootRotation);
        FollowCamera();
        if (Elapsed >= Duration && manager.currentState == GameState.Starting)
        {
            Restore();
            player.SetStartupLocked(false);
            manager.CompleteWakeUp();
        }
    }
    void FollowCamera()
    {
        float blendDuration = Mathf.Clamp(FirstPersonBlendSeconds, .1f, Duration);
        float orbitEnd = Mathf.Max(.01f, Duration - blendDuration);
        float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Elapsed / orbitEnd));
        Vector3 target = hips != null ? Vector3.Lerp(hips.position, head.position, .45f) : head.position;
        target.y = Mathf.Max(target.y, rootPosition.y + CameraCollisionRadius + FloorClearance);
        float angle = Mathf.Lerp(OrbitStartAngle, OrbitEndAngle, progress);
        float radius = Mathf.Lerp(OrbitStartRadius, OrbitEndRadius, progress);
        Vector3 orbitPosition = target + rootRotation * Quaternion.Euler(0, angle, 0) * Vector3.back * radius + Vector3.up * OrbitHeight;
        Quaternion orbitRotation = Quaternion.LookRotation(target - orbitPosition, Vector3.up);

        float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(orbitEnd, Duration, Elapsed));
        Transform parent = cameraTransform.parent;
        Vector3 normalPosition = parent.TransformPoint(cameraLocalPosition);
        Quaternion normalRotation = parent.rotation * cameraLocalRotation;
        Vector3 position = Vector3.Lerp(orbitPosition, normalPosition, blend);
        position = ResolveCameraObstructions(target, position);
        cameraTransform.SetPositionAndRotation(position, Quaternion.Slerp(orbitRotation, normalRotation, blend));
        bool external = Vector3.Distance(position, head.position) > HeadHideDistance && blend < .98f;
        player.PlayerCamera.cullingMask = external ? originalCullingMask | headLayerMask : originalCullingMask;
    }

    Vector3 ResolveCameraObstructions(Vector3 target, Vector3 desired)
    {
        Vector3 delta = desired - target;
        float distance = delta.magnitude;
        if (distance > .001f)
        {
            float clearDistance = distance;
            foreach (var hit in Physics.SphereCastAll(target, CameraCollisionRadius, delta / distance, distance,
                         CameraObstructions, QueryTriggerInteraction.Ignore))
            {
                // The shot deliberately surrounds the player's own body and collision capsule.
                if (hit.transform.IsChildOf(transform)) continue;
                clearDistance = Mathf.Min(clearDistance, Mathf.Max(0f, hit.distance - .05f));
            }
            desired = target + delta / distance * clearDistance;
        }
        desired.y = Mathf.Max(desired.y, rootPosition.y + FloorClearance);
        return desired;
    }
    void Restore()
    {
        if (restored) return;
        restored = true; IsRunning = false;
        if (cameraTransform != null)
        {
            cameraTransform.localPosition = cameraLocalPosition; cameraTransform.localRotation = cameraLocalRotation;
            player.PlayerCamera.cullingMask = originalCullingMask;
        }
        if (animator != null && weights != null)
        {
            animator.speed = animatorSpeed; animator.applyRootMotion = rootMotion;
            for (int i = 1; i < weights.Length; i++) animator.SetLayerWeight(i, i == layer ? 0 : weights[i]);
        }
        if (overlay != null) overlay.SetActive(false);
    }
    void OnDisable() { Restore(); }
    void OnDestroy()
    {
        if (animator != null && originalController != null) animator.runtimeAnimatorController = originalController;
        if (clipOverride != null) Destroy(clipOverride);
        if (overlay != null) Destroy(overlay);
    }
}
