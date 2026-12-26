using System.Collections.Generic;
using UnityEngine;

public class ItemSpawnPoint : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] ItemCategory _itemCategories = ItemCategory.Any;
    [SerializeField] bool _available = true;

    public void MarkAsOccupied()
    {
        _available = false;
    }

    public bool CanSpawnItem(SpawnItemDefinition itemDefinition)
    {
        return _available && itemDefinition != null && itemDefinition.ItemDefinition != null &&
            (_itemCategories == ItemCategory.Any || (_itemCategories & itemDefinition.ItemDefinition.Category) != 0);
    }
}
