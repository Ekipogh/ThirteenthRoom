using UnityEngine;

public class SafeInteractable : MonoBehaviour
{
    private static int nextSafeNumber;
    public int SafeNumber { get; private set; }

    [SerializeField] private SpawnItemDefinition keySpawnDefinition;
    [SerializeField] private InventoryKeyAccess doorKeyAccess;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSafeNumbers()
    {
        nextSafeNumber = 1;
    }

    private void Awake()
    {
        SafeNumber = ++nextSafeNumber;
        if (keySpawnDefinition == null || doorKeyAccess == null)
        {
            Debug.LogWarning("SafeInteractable needs a key spawn definition and door key access.", this);
            return;
        }

        string interactionName = $"the safe #{SafeNumber}";
        Room room = GetComponentInParent<Room>();
        if (room == null)
        {
            doorKeyAccess.Configure(keySpawnDefinition.ItemDefinition, null, interactionName);
            Debug.LogWarning("SafeInteractable is not inside a Room. Cannot request key item.", this);
            return;
        }

        SpawnItemDefinition keyRequest = Instantiate(keySpawnDefinition);
        keyRequest.targetID = room.name + "_Key_" + RandomString.GenerateRandomString(6);
        keyRequest.TargetLabel = $"Safe #{SafeNumber}";
        doorKeyAccess.Configure(keyRequest.ItemDefinition, keyRequest.targetID, interactionName);
        room.RequestItem(keyRequest);
    }
}
