using UnityEngine;

public class FurnitureDoorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private Vector3 hingeAxis = Vector3.up;
    [SerializeField] private float openAngle = 90f;
    [SerializeField, Min(0.01f)] private float openingTime = 1f;
    [SerializeField] private string interactionName = "the door";
    [SerializeField] private MonoBehaviour keyAccess;
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private Quaternion closedRotation;
    private float currentAngle;
    private bool isOpen;
    private bool isMoving;

    private void Awake()
    {
        closedRotation = transform.localRotation;
    }

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        IKeyAccess access = keyAccess as IKeyAccess;
        string label = access?.InteractionName;
        if (string.IsNullOrWhiteSpace(label))
            label = string.IsNullOrWhiteSpace(interactionName) ? "the door" : interactionName;

        if (access != null)
        {
            if (isOpen)
                return $"Close {label}";

            if (access.CanAccess(playerInteractor.Inventory))
                return $"Open {label}";

            return $"{char.ToUpperInvariant(label[0])}{label.Substring(1)} is locked";
        }

        return isOpen ? $"Press E to close {label}" : $"Press E to open {label}";
    }

    public bool Interact(PlayerInteractor playerInteractor)
    {
        if (!isActiveAndEnabled || isMoving ||
            hingeAxis.sqrMagnitude < 0.0001f || Mathf.Approximately(openAngle, 0f))
            return false;

        if (keyAccess != null &&
            (!(keyAccess is IKeyAccess access) || !access.TryUnlock(playerInteractor.Inventory)))
            return false;

        isOpen = !isOpen;
        isMoving = true;
        if (isOpen && openSound != null)
            AudioSource.PlayClipAtPoint(openSound, transform.position);
        if (!isOpen && closeSound != null)
            AudioSource.PlayClipAtPoint(closeSound, transform.position);
        return true;
    }

    private void Update()
    {
        if (!isMoving)
            return;

        float targetAngle = isOpen ? openAngle : 0f;
        float angularSpeed = Mathf.Abs(openAngle) / Mathf.Max(0.01f, openingTime);
        currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, angularSpeed * Time.deltaTime);
        transform.localRotation = closedRotation * Quaternion.AngleAxis(currentAngle, hingeAxis);

        if (currentAngle != targetAngle)
            return;

        isMoving = false;
    }
}
