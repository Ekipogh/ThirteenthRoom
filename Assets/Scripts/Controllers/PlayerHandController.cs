using System;
using UnityEngine;

[DefaultExecutionOrder(20)]
[RequireComponent(typeof(PlayerItemController))]
public class PlayerHandController : MonoBehaviour
{
    public AnimationClip Press, HoldStart, HoldLoop, HoldEnd;
    public float BlendSeconds = .14f;
    [Tooltip("Maximum wrist deviation from the rig's neutral wrist during world interactions.")]
    [Range(0f, 60f)] public float InteractionWristLimit = 30f;
    public enum HandAction { Idle, Press, HoldStart, HoldLoop, HoldEnd, Use, Reload, Fire }
    public HandAction CurrentAction { get; private set; }
    public bool IsBusy => CurrentAction != HandAction.Idle;
    public GameObject HeldVisual { get; private set; }
    public InventoryEntry? HeldEntry { get; private set; }
    public bool EffectApplied { get; private set; }
    public float ActionTime { get; private set; }
    PlayerItemController _items;
    PlayerController _player;
    Animator _animator;
    Transform _right, _left, _socket, _poseRoot, _rightPose, _leftPose;
    AnimationClip _clip;
    InteractionHandAnimation _interaction;
    Action _effect;
    float _effectTime, _rightWeight, _leftWeight;
    Vector3 _rightPosition, _leftPosition;
    Quaternion _rightRotation = Quaternion.identity, _leftRotation = Quaternion.identity;
    Quaternion _rightGoalToBone = Quaternion.identity, _leftGoalToBone = Quaternion.identity;
    bool _rightCalibrated, _leftCalibrated;
    Quaternion _rightNeutralWrist, _leftNeutralWrist;
    float _interactionWristWeight;
    int _selectionIndex;
    bool _subscribed;
    float _itemVisibility = 1f;
    int _ikLayer;
    static readonly HumanBodyBones[] GripFingers = {HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate,
        HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate,
        HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate,
        HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate,
        HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate};
    float CharacterScale => _animator != null ? _animator.transform.lossyScale.y : 1f;
    HandPresentationProfile Profile => HeldEntry?.Definition != null ? HeldEntry.Value.Definition.HandPresentation : null;

    void Awake()
    {
        _items = GetComponent<PlayerItemController>(); _player = GetComponent<PlayerController>();
        _animator = GetComponentInChildren<Animator>();
        if (_animator != null && _animator.isHuman)
        {
            _right = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            _left = _animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _rightNeutralWrist = _right.localRotation;
            _leftNeutralWrist = _left.localRotation;
            _ikLayer = _animator.GetLayerIndex("Hands");
            var relay = _animator.GetComponent<PlayerHandIK>();
            if (relay == null) relay = _animator.gameObject.AddComponent<PlayerHandIK>();
            relay.Owner = this;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        _socket = new GameObject("HeldItemSocket").transform;
        _socket.SetParent(_right != null ? _right : transform, false);
        _poseRoot = new GameObject("HandAnimationTargets").transform; _poseRoot.SetParent(transform, false);
        _rightPose = new GameObject("RightHand").transform; _rightPose.SetParent(_poseRoot, false);
        _leftPose = new GameObject("LeftHand").transform; _leftPose.SetParent(_poseRoot, false);
        var poseAnimator = _poseRoot.gameObject.AddComponent<Animator>();
        poseAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }
    void Update()
    {
        if (_items.Slots == null) return;
        if (!_subscribed) { _items.ViewChanged += SelectionChanged; _subscribed = true; SelectionChanged(); }
        if (!_items.GameplayActive || _items.IsInventoryOpen || Time.timeScale <= 0f || !_items.isActiveAndEnabled)
        {
            Cancel();
            if (HeldVisual != null) HeldVisual.SetActive(false);
            _rightWeight = _leftWeight = 0f;
            return;
        }
        if (IsBusy)
        {
            ActionTime += Time.deltaTime;
            if (_effect != null && !EffectApplied && ActionTime >= _effectTime)
            {
                // Set before invoking: consuming the last item synchronously prunes the slot.
                EffectApplied = true; var effect = _effect; _effect = null; effect();
            }
            if (CurrentAction == HandAction.HoldStart && ActionTime >= Duration)
                StartAction(HandAction.HoldLoop, _interaction != null && _interaction.HoldLoop != null ? _interaction.HoldLoop : HoldLoop);
            else if (CurrentAction != HandAction.HoldLoop && ActionTime >= Duration) Finish();
        }
        SamplePose();
    }
    float Duration => Mathf.Max(.01f, _clip != null ? _clip.length : .3f);
    void SelectionChanged()
    {
        if (_items.Slots == null) return;
        var selected = _items.Slots.Selected;
        bool same = Nullable.Equals(selected, HeldEntry);
        // Keep a consumed final flask through the end of its drinking animation.
        bool finalFlask = CurrentAction == HandAction.Use && EffectApplied && selected == null &&
                          _selectionIndex == _items.Slots.SelectedIndex;
        if (finalFlask) return;
        if (_selectionIndex != _items.Slots.SelectedIndex || !same)
        {
            bool world = CurrentAction == HandAction.Press || CurrentAction == HandAction.HoldStart ||
                CurrentAction == HandAction.HoldLoop || CurrentAction == HandAction.HoldEnd;
            if (!world) Cancel();
            _selectionIndex = _items.Slots.SelectedIndex;
            if (!Nullable.Equals(HeldEntry, selected)) SetHeld(selected);
        }
    }
    void SetHeld(InventoryEntry? entry)
    {
        if (HeldVisual != null) { HeldVisual.SetActive(false); Destroy(HeldVisual); }
        HeldVisual = null; HeldEntry = entry;
        var profile = Profile;
        if (profile == null || profile.HeldPrefab == null) return;
        HeldVisual = Instantiate(profile.HeldPrefab, _socket, false);
        HeldVisual.name = "Held " + entry.Value.Definition.DisplayName;
        HeldVisual.transform.localPosition = profile.AttachmentPosition;
        HeldVisual.transform.localRotation = Quaternion.Euler(profile.AttachmentEuler);
        HeldVisual.transform.localScale = profile.AttachmentScale;
        // Held prefabs are presentation-only. Never clone pickup/physics behaviour into a hand.
        foreach (var collider in HeldVisual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var body in HeldVisual.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
        foreach (var behaviour in HeldVisual.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
    }
    public bool TryItemAction(HandAction action, AnimationClip clip, float effectTime, Action effect)
    {
        if (!isActiveAndEnabled || IsBusy || !_items.GameplayActive || _items.IsInventoryOpen || Time.timeScale <= 0f) return false;
        // Input can arrive before this component's first Update.
        if (!_subscribed) { _items.ViewChanged += SelectionChanged; _subscribed = true; }
        SelectionChanged();
        StartAction(action, clip);
        _effectTime = Mathf.Clamp(effectTime, 0f, Duration); _effect = effect;
        if (_effectTime <= 0f) { EffectApplied = true; _effect = null; effect?.Invoke(); }
        return true;
    }
    public bool CanStartWorldInteraction => !IsBusy && isActiveAndEnabled && _items.GameplayActive && !_items.IsInventoryOpen && Time.timeScale > 0f;

    public bool TryWorldInteraction(Component target, bool hold)
    {
        if (!CanStartWorldInteraction) return false;
        _interaction = target != null ? target.GetComponent<InteractionHandAnimation>() : null;
        StartAction(hold ? HandAction.HoldStart : HandAction.Press,
            hold ? (_interaction != null && _interaction.HoldStart != null ? _interaction.HoldStart : HoldStart)
                 : (_interaction != null && _interaction.Press != null ? _interaction.Press : Press));
        return true;
    }
    public bool TryWorldPress(AnimationClip clip)
    {
        if (!CanStartWorldInteraction) return false;
        _interaction = null;
        StartAction(HandAction.Press, clip != null ? clip : Press);
        return true;
    }
    public void EndWorldHold()
    {
        if (CurrentAction != HandAction.HoldStart && CurrentAction != HandAction.HoldLoop) return;
        StartAction(HandAction.HoldEnd, _interaction != null && _interaction.HoldEnd != null ? _interaction.HoldEnd : HoldEnd);
    }
    void StartAction(HandAction action, AnimationClip clip)
    {
        CurrentAction = action; _clip = clip; ActionTime = 0f; EffectApplied = false; _effect = null;
    }
    void Finish()
    {
        CurrentAction = HandAction.Idle; _clip = null; _effect = null; _interaction = null;
        if (_items.Slots != null && !Nullable.Equals(HeldEntry, _items.Slots.Selected)) SetHeld(_items.Slots.Selected);
    }
    public void Cancel() { Finish(); ActionTime = 0f; EffectApplied = false; }
    void SamplePose()
    {
        var profile = Profile;
        _rightPose.localPosition = new Vector3(.16f, -.09f, .26f);
        _leftPose.localPosition = new Vector3(-.16f, -.11f, .25f);
        // Both models' finger chains run along local +X; palm normal is local +Y.
        _rightPose.localRotation = Quaternion.Euler(0, -90, -90);
        _leftPose.localRotation = Quaternion.Euler(0, -90, 90);
        if (profile != null && profile.Grip != null) profile.Grip.SampleAnimation(_poseRoot.gameObject, 0f);
        if (_clip != null) _clip.SampleAnimation(_poseRoot.gameObject,
            CurrentAction == HandAction.HoldLoop ? Mathf.Repeat(ActionTime, Duration) : Mathf.Min(ActionTime, Duration));
        bool world = CurrentAction == HandAction.Press || CurrentAction == HandAction.HoldStart || CurrentAction == HandAction.HoldLoop || CurrentAction == HandAction.HoldEnd;
        _interactionWristWeight = Mathf.MoveTowards(_interactionWristWeight, world ? 1f : 0f,
            Time.deltaTime / Mathf.Max(.01f, BlendSeconds));
        // Lower the model out of view before the reach, then bring it back after release.
        _itemVisibility = Mathf.MoveTowards(_itemVisibility, world ? 0f : 1f, Time.deltaTime / .12f);
        if (HeldVisual != null)
        {
            HeldVisual.SetActive(_itemVisibility > .01f);
            var camera = _player.PlayerCamera;
            var lower = camera != null ? _socket.InverseTransformVector(-camera.transform.up * (.65f * CharacterScale * (1f - _itemVisibility))) : Vector3.zero;
            HeldVisual.transform.localPosition = profile.AttachmentPosition + lower;
            HeldVisual.transform.localRotation = Quaternion.Euler(profile.AttachmentEuler);
        }
        float targetRight = IsBusy || profile != null ? 1f : 0f;
        // Press/reach is right-handed. Leave the left arm with locomotion.
        float targetLeft = CurrentAction == HandAction.HoldStart || CurrentAction == HandAction.HoldLoop ||
            CurrentAction == HandAction.HoldEnd || CurrentAction == HandAction.Reload ? 1f : 0f;
        float step = Time.deltaTime / Mathf.Max(.01f, BlendSeconds);
        _rightWeight = Mathf.MoveTowards(_rightWeight, targetRight, step);
        _leftWeight = Mathf.MoveTowards(_leftWeight, targetLeft, step);
        float blend = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(.01f, BlendSeconds * .5f));
        _rightPosition = Vector3.Lerp(_rightPosition, _rightPose.localPosition, blend);
        _leftPosition = Vector3.Lerp(_leftPosition, _leftPose.localPosition, blend);
        _rightRotation = Quaternion.Slerp(_rightRotation, _rightPose.localRotation, blend);
        _leftRotation = Quaternion.Slerp(_leftRotation, _leftPose.localRotation, blend);
    }
    public void ApplyIK(int layer)
    {
        if (_animator == null || !_animator.isHuman || _player.PlayerCamera == null || layer != _ikLayer) return;
        var camera = _player.PlayerCamera.transform;
        Apply(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, _rightPosition, _rightRotation, _rightWeight, camera, 1);
        Apply(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, _leftPosition, _leftRotation, _leftWeight, camera, -1);
    }
    void Apply(AvatarIKGoal goal, AvatarIKHint hint, Vector3 pos, Quaternion rot, float weight, Transform camera, float side)
    {
        _animator.SetIKPositionWeight(goal, weight); _animator.SetIKRotationWeight(goal, weight);
        _animator.SetIKPosition(goal, camera.position + camera.rotation * (pos * CharacterScale));
        var correction = goal == AvatarIKGoal.RightHand ? _rightGoalToBone : _leftGoalToBone;
        _animator.SetIKRotation(goal, camera.rotation * rot * Quaternion.Inverse(correction));
        _animator.SetIKHintPositionWeight(hint, weight * .5f);
        _animator.SetIKHintPosition(hint, camera.position + camera.rotation * (new Vector3(side * .5f, -.65f, .05f) * CharacterScale));
    }
    void LateUpdate()
    {
        if (_animator == null || !_animator.isHuman || _rightWeight <= 0f) return;
        // Humanoid IK goals use avatar-space wrists, which differ from bone axes.
        // Measure once at full weight so custom character avatars retain the authored grip.
        if (_player.PlayerCamera != null)
        {
            var cameraRotation = _player.PlayerCamera.transform.rotation;
            if (!_rightCalibrated && _rightWeight >= 1f && _right != null)
            {
                _rightGoalToBone = Quaternion.Inverse(cameraRotation * _rightRotation) * _right.rotation;
                _rightCalibrated = true;
            }
            if (!_leftCalibrated && _leftWeight >= 1f && _left != null)
            {
                _leftGoalToBone = Quaternion.Inverse(cameraRotation * _leftRotation) * _left.rotation;
                _leftCalibrated = true;
            }
        }
        float curl = Profile != null && HeldVisual != null && HeldVisual.activeSelf ? Profile.FingerCurl : .1f;
        if (_interactionWristWeight > 0f)
        {
            LimitWrist(_right, _rightNeutralWrist, _rightWeight);
            LimitWrist(_left, _leftNeutralWrist, _leftWeight);
        }
        foreach (var bone in GripFingers)
        {
            var finger = _animator.GetBoneTransform(bone);
            bool thumb = bone == HumanBodyBones.RightThumbProximal || bone == HumanBodyBones.RightThumbIntermediate;
            if (finger != null) finger.localRotation *= Quaternion.Euler(0, 0, curl * (thumb ? 35f : 65f) * _rightWeight);
        }
    }
    void OnDisable()
    {
        Cancel(); _rightWeight = _leftWeight = _interactionWristWeight = 0f;
        if (HeldVisual != null) HeldVisual.SetActive(false);
    }
    void LimitWrist(Transform hand, Quaternion neutral, float handWeight)
    {
        if (hand == null || handWeight <= 0f) return;
        var limited = Quaternion.RotateTowards(neutral, hand.localRotation, InteractionWristLimit);
        hand.localRotation = Quaternion.Slerp(hand.localRotation, limited, _interactionWristWeight);
    }
    void OnDestroy()
    {
        if (_subscribed && _items != null) _items.ViewChanged -= SelectionChanged;
        if (_socket != null) Destroy(_socket.gameObject);
        if (_poseRoot != null) Destroy(_poseRoot.gameObject);
    }
}
