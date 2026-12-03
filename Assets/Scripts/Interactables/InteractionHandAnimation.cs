using UnityEngine;

// Optional override; ordinary interactables use the player's shared gestures.
public class InteractionHandAnimation : MonoBehaviour
{
    public AnimationClip Press, HoldStart, HoldLoop, HoldEnd;
}

public interface IHoldInteractionState
{
    bool IsHoldActive(PlayerInteractor player);
}
