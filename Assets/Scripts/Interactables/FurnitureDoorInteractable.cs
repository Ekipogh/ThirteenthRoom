using UnityEngine;

class FurnitureDoorInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private float OpeningTime = 1f;
    private float openAngle;
    private float closedAngle;
    private const float swingAngle = 90f;
    private const float AngleEpsilon = 0.1f;

    private float targetAngle;

    private bool isOpening;
    private bool isOpen;

    private float speed;

    [SerializeField] private bool IsHingeOnLeft = true;

    void Awake()
    {
        closedAngle = transform.localEulerAngles.y;
        openAngle = closedAngle + swingAngle * (IsHingeOnLeft ? 1 : -1);
        speed = swingAngle / OpeningTime;
    }

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        return IsOpen() ? "Press E to close the door" : "Press E to open the door";
    }

    public bool Interact(PlayerInteractor playerInteractor)
    {
        targetAngle = isOpen ? closedAngle : openAngle;
        isOpening = true;
        return true;
    }

    private bool IsCloseToTarget(float targetAngle)
    {
        return Mathf.Abs(Mathf.DeltaAngle(transform.localEulerAngles.y, targetAngle)) < AngleEpsilon;
    }

    private bool IsOpen()
    {
        if (isOpening)
            return IsCloseToTarget(openAngle);
        return isOpen;
    }

    void Update()
    {
        if (isOpening)
        {
            Vector3 angles = transform.localEulerAngles;
            angles.y = Mathf.MoveTowardsAngle(angles.y, targetAngle, speed * Time.deltaTime);
            transform.localEulerAngles = angles;

            if (IsCloseToTarget(targetAngle))
            {
                isOpen = IsOpen();
                isOpening = false;
            }
        }
    }
}