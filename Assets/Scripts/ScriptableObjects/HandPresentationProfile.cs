using UnityEngine;

[CreateAssetMenu(menuName = "Player/Hand presentation")]
public class HandPresentationProfile : ScriptableObject
{
    public GameObject HeldPrefab;
    public Vector3 AttachmentPosition;
    public Vector3 AttachmentEuler;
    public Vector3 AttachmentScale = Vector3.one;
    [Tooltip("Clips animate RightHand and LeftHand proxy transforms in camera space, in character metres.")]
    public AnimationClip Grip, Use, Reload;
    [Min(0f)] public float UseEffectTime = .85f;
    [Min(0f)] public float ReloadEffectTime = 1.1f;
    [Range(0f, 1f)] public float FingerCurl = .65f;
    [Tooltip("Optional child hidden when an item is opened for use, such as a flask cork.")]
    public string RemovableCapPath;
    [Min(0f)] public float CapRemovalTime = .3f;
}
