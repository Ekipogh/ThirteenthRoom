using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class DoorInteractable : MonoBehaviour, IInteractable
{
    [Header("Movement")]
    [SerializeField] float openingTime = 1f;

    [Header("Audio")]
    [SerializeField] GameObject doorAudioParent;

    AudioSource openAudioSource;
    AudioSource closeAudioSource;
    const float OpenAngle = 90f;
    const float AngleEpsilon = 0.1f;

    NavMeshObstacle _navigationObstacle;
    public bool IsMoving => _isMoving;
    public bool IsPassable => !_isMoving && Mathf.Abs(GetCurrentRelativeAngle()) >= OpenAngle - AngleEpsilon;

    public void ConfigureNavigation()
    {
        var modifier = GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = gameObject.AddComponent<NavMeshModifier>();
        modifier.ignoreFromBuild = true;
        if (_navigationObstacle != null) return;
        _navigationObstacle = GetComponent<NavMeshObstacle>();
        if (_navigationObstacle == null) _navigationObstacle = gameObject.AddComponent<NavMeshObstacle>();
        _navigationObstacle.shape = NavMeshObstacleShape.Box;
        Bounds bounds = new Bounds(_doorLocalCenter, Vector3.zero);
        foreach (Collider collider in GetComponentsInChildren<Collider>())
        {
            if (collider.isTrigger) continue;
            Bounds world = collider.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = world.center + Vector3.Scale(world.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                bounds.Encapsulate(transform.InverseTransformPoint(corner));
            }
        }
        _navigationObstacle.center = bounds.center;
        _navigationObstacle.size = Vector3.Max(bounds.size, new Vector3(0.2f, 2f, 0.2f));
        _navigationObstacle.carving = true;
        _navigationObstacle.carveOnlyStationary = false;
        _navigationObstacle.enabled = !IsPassable;
    }

    public void OpenFrom(Vector3 position)
    {
        if (IsPassable || (_isMoving && !Mathf.Approximately(_targetRelativeAngle, 0f))) return;
        _targetRelativeAngle = ComputeOpenTarget(position);
        if (openAudioSource != null) openAudioSource.Play();
        _isMoving = true;
    }

    bool _isMoving;
    float _closedLocalY;
    float _targetRelativeAngle;
    Vector3 _doorLocalCenter;

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        return IsOpen() ? "Press E to close the door" : "Press E to open the door";
    }

    public bool Interact(PlayerInteractor playerInteractor)
    {
        if (_isMoving)
        {
            _targetRelativeAngle = Mathf.Approximately(_targetRelativeAngle, 0f)
                ? ComputeOpenTarget(playerInteractor.transform.position)
                : 0f;
            return false;
        }

        if (IsOpen())
        {
            _targetRelativeAngle = 0f;
            if (closeAudioSource != null)
            {
                closeAudioSource.Play();
            }
        }
        else
        {
            _targetRelativeAngle = ComputeOpenTarget(playerInteractor.transform.position);
            if (openAudioSource != null)
            {
                openAudioSource.Play();
            }
        }

        _isMoving = true;
        return true;
    }

    void Awake()
    {
        _closedLocalY = transform.localEulerAngles.y;
        _doorLocalCenter = CalculateDoorLocalCenter();
        if (doorAudioParent != null)
        {
            AudioSource[] audioSources = doorAudioParent.GetComponentsInChildren<AudioSource>();
            if (audioSources.Length >= 2)
            {
                openAudioSource = audioSources[0];
                closeAudioSource = audioSources[1];
            }
            else
            {
                Debug.LogWarning("DoorInteractable: Not enough AudioSources found in doorAudioParent.");
            }
        }
        else
        {
            Debug.LogWarning("DoorInteractable: doorAudioParent is not assigned.");
        }
    }

    void Update()
    {
        if (_navigationObstacle != null) _navigationObstacle.enabled = !IsPassable;
        if (_isMoving)
        {
            float currentRelative = GetCurrentRelativeAngle();
            float speed = OpenAngle / Mathf.Max(openingTime, 0.01f);
            float nextRelative = Mathf.MoveTowards(currentRelative, _targetRelativeAngle, speed * Time.deltaTime);

            Vector3 angles = transform.localEulerAngles;
            angles.y = _closedLocalY + nextRelative;
            transform.localEulerAngles = angles;

            if (Mathf.Abs(nextRelative - _targetRelativeAngle) <= AngleEpsilon)
            {
                angles.y = _closedLocalY + _targetRelativeAngle;
                transform.localEulerAngles = angles;
                _isMoving = false;
            }
        }
    }

    float GetCurrentRelativeAngle()
    {
        return Mathf.DeltaAngle(_closedLocalY, transform.localEulerAngles.y);
    }

    bool IsOpen()
    {
        return Mathf.Abs(GetCurrentRelativeAngle()) > OpenAngle * 0.5f;
    }

    float ComputeOpenTarget(Vector3 playerPosition)
    {
        Vector3 centerWorld = transform.TransformPoint(_doorLocalCenter);
        Vector3 toPlayer = playerPosition - centerWorld;
        Vector3 hingeToCenter = centerWorld - transform.position;

        // Choose the rotation sign whose initial motion at door center moves away from the player.
        Vector3 plusVelocity = Vector3.Cross(transform.up, hingeToCenter);
        float scorePlus = Vector3.Dot(plusVelocity, toPlayer);
        if (Mathf.Approximately(scorePlus, 0f))
        {
            return _doorLocalCenter.x >= 0f ? OpenAngle : -OpenAngle;
        }

        return scorePlus < 0f ? OpenAngle : -OpenAngle;
    }

    Vector3 CalculateDoorLocalCenter()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return Vector3.right * 0.5f;
        }

        bool hasBounds = false;
        Bounds localBounds = new(Vector3.zero, Vector3.zero);

        foreach (Renderer renderer in renderers)
        {
            Bounds worldBounds = renderer.bounds;
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;

            Vector3[] corners =
            {
                new(min.x, min.y, min.z),
                new(min.x, min.y, max.z),
                new(min.x, max.y, min.z),
                new(min.x, max.y, max.z),
                new(max.x, min.y, min.z),
                new(max.x, min.y, max.z),
                new(max.x, max.y, min.z),
                new(max.x, max.y, max.z)
            };

            foreach (Vector3 corner in corners)
            {
                Vector3 localPoint = transform.InverseTransformPoint(corner);
                if (!hasBounds)
                {
                    localBounds = new Bounds(localPoint, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    localBounds.Encapsulate(localPoint);
                }
            }
        }

        return hasBounds ? localBounds.center : Vector3.right * 0.5f;
    }
}
