using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class DrawerInteractable : MonoBehaviour, IInteractable
{
    [SerializeField, Min(0.01f)] private float openingTime = 1f;
    [SerializeField] private float OpeiningDistance;
    private float speed;
    private bool isOpening;
    private bool isOpen;
    private Vector3 closedLocalPosition;
    private Vector3 openLocalPosition;
    private Vector3 target;

    [SerializeField] AudioClip openAudio;
    [SerializeField] AudioClip closeAudio;

    void Awake()
    {
        closedLocalPosition = transform.localPosition;
        openLocalPosition = closedLocalPosition + Vector3.forward * OpeiningDistance;
        target = closedLocalPosition;
        speed = Mathf.Abs(OpeiningDistance) / Mathf.Max(openingTime, 0.01f);
    }

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        return IsOpen() ? "Press E to close the drawer" : "Press E to open the drawer";
    }

    public bool Interact(PlayerInteractor playerInteractor)
    {
        if (isOpening)
            target = Approximately(target, openLocalPosition) ? closedLocalPosition : openLocalPosition;
        else
            target = IsOpen() ? closedLocalPosition : openLocalPosition;
        if (Approximately(target, openLocalPosition) && openAudio != null)
            AudioSource.PlayClipAtPoint(openAudio, transform.position);
        else if (!Approximately(target, openLocalPosition) && closeAudio != null)
            AudioSource.PlayClipAtPoint(closeAudio, transform.position);
        isOpening = true;
        return true;
    }

    void Update()
    {
        if (isOpening)
        {
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, speed * Time.deltaTime);
            if (Approximately(transform.localPosition, target))
            {
                transform.localPosition = target;
                isOpening = false;
                isOpen = Approximately(target, openLocalPosition);
            }
        }
    }

    private bool IsOpen()
    {
        if (isOpening)
            return Approximately(target, openLocalPosition);
        return isOpen;
    }

    private static bool Approximately(Vector3 a, Vector3 b)
    {
        return Mathf.Approximately(a.x, b.x)
            && Mathf.Approximately(a.y, b.y)
            && Mathf.Approximately(a.z, b.z);
    }
}
