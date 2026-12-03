using UnityEngine;

public class MainDoorsInteractable : MonoBehaviour, IInteractable
{
    [Header("Audio")]
    [SerializeField] private AudioSource lockedSound;

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        return "The main doors are locked. You need to find another way out.";
    }

    public bool Interact(PlayerInteractor playerInteractor)
    {
        if (lockedSound != null)
        {
            lockedSound.Play();
        }
        return true;
    }
}
