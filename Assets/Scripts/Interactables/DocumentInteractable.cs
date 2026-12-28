using UnityEngine;


public class DocumentInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private DocumentDefinition documentDefinition;

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        if (documentDefinition == null) return string.Empty;
        var title = string.IsNullOrWhiteSpace(documentDefinition.DocumentTitle)
            ? documentDefinition.DisplayName
            : documentDefinition.DocumentTitle;
        return string.IsNullOrWhiteSpace(title) ? "Read document" : $"Read {title}";
    }

    bool IInteractable.Interact(PlayerInteractor playerInteractor)
    {
        return playerInteractor != null && documentDefinition != null &&
            playerInteractor.TryGetComponent<PlayerItemController>(out var items) &&
            items.TryOpenDocument(documentDefinition);
    }
}