using UnityEngine;

[DisallowMultipleComponent]
public sealed class InventoryKeyAccess : MonoBehaviour, IKeyAccess
{
    private ItemDefinition requiredItem;
    private string requiredItemId;
    private bool isUnlocked;

    public string InteractionName { get; private set; }

    public void Configure(ItemDefinition item, string targetId, string interactionName)
    {
        requiredItem = item;
        requiredItemId = targetId;
        InteractionName = interactionName;
        isUnlocked = false;
    }

    public bool CanAccess(PlayerInventory inventory)
    {
        return isUnlocked || (inventory != null && requiredItem != null &&
            !string.IsNullOrEmpty(requiredItemId) && inventory.HasInstanceItem(requiredItem, requiredItemId));
    }

    public bool TryUnlock(PlayerInventory inventory)
    {
        if (isUnlocked)
            return true;

        if (inventory == null || requiredItem == null || string.IsNullOrEmpty(requiredItemId) ||
            !inventory.RemoveInstanceItem(requiredItem, requiredItemId))
            return false;

        isUnlocked = true;
        return true;
    }
}
