using System;
using UnityEngine;
using Random = UnityEngine.Random;
using System.Collections.Generic;

public enum ItemSpawnStatus
{
    Pending,
    Spawned,
    Duplicate,
    InvalidDefinition,
    NoCompatiblePoint
}

/// <summary>One initial placement request, even when multiple requests share the same definition.</summary>
public sealed class ItemSpawnRequest
{
    Action<ItemSpawnRequest> _onResolved;

    public SpawnItemDefinition Definition { get; }
    public ItemSpawnStatus Status { get; private set; }
    public bool IsResolved => Status != ItemSpawnStatus.Pending;
    public GameObject Instance { get; private set; }
    public ItemSpawnPoint SpawnPoint { get; private set; }
    public Room Room { get; private set; }

    internal ItemSpawnRequest(SpawnItemDefinition definition, Action<ItemSpawnRequest> onResolved)
    {
        Definition = definition;
        _onResolved = onResolved;
    }

    internal void Resolve(ItemSpawnStatus status, GameObject instance, ItemSpawnPoint point)
    {
        Instance = instance;
        SpawnPoint = point;
        Room = point != null ? point.GetComponentInParent<Room>() : null;
        Status = status;
    }

    internal void NotifyResolved()
    {
        var callback = _onResolved;
        _onResolved = null;
        callback?.Invoke(this);
    }
}

public class ItemSpawner : MonoBehaviour
{
    public void SpawnInitialItems(MansionModel mansion, ScoreManager scoreManager = null)
    {
        if (mansion == null)
        {
            Debug.LogWarning("Cannot spawn initial items because mansion is null.");
            return;
        }

        List<SpawnItemDefinition> itemsToSpawn = CollectRequestedItems(mansion);
        List<ItemSpawnPoint> availableSpawnPoints = CollectSpawnPoints(mansion);

        foreach (SpawnItemDefinition itemDefinition in itemsToSpawn)
            PlaceItem(itemDefinition, mansion, availableSpawnPoints, scoreManager, out _, out _);

        var pending = new List<ItemSpawnRequest>();
        var visitedRooms = new HashSet<Room>();
        foreach (var room in mansion.Rooms)
            if (room != null && visitedRooms.Add(room))
                foreach (var request in room.TrackedItemRequests)
                    if (!request.IsResolved)
                        pending.Add(request);

        foreach (var request in pending)
        {
            var status = PlaceItem(request.Definition, mansion, availableSpawnPoints, scoreManager,
                out var instance, out var point);
            request.Resolve(status, instance, point);
        }

        foreach (var request in pending)
        {
            try { request.NotifyResolved(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
    }

    private ItemSpawnStatus PlaceItem(SpawnItemDefinition definition, MansionModel mansion,
        List<ItemSpawnPoint> availableSpawnPoints, ScoreManager scoreManager,
        out GameObject instance, out ItemSpawnPoint point)
    {
        instance = null;
        point = null;
        if (!IsSpawnableDefinition(definition))
        {
            Debug.LogWarning($"Skipping invalid item definition '{GetItemLabel(definition)}'.");
            return ItemSpawnStatus.InvalidDefinition;
        }

        var item = definition.ItemDefinition;
        if (item.IsUnique && mansion.SpawnedUniqueItems.Contains(item))
            return ItemSpawnStatus.Duplicate;

        if (!TrySelectSpawnPoint(definition, availableSpawnPoints, out point))
        {
            Debug.LogWarning($"No valid spawn points found for item: {GetItemLabel(definition)}");
            return ItemSpawnStatus.NoCompatiblePoint;
        }

        instance = SpawnItem(definition, point, scoreManager);
        availableSpawnPoints.Remove(point);
        if (item.IsUnique)
            mansion.SpawnedUniqueItems.Add(item);
        return ItemSpawnStatus.Spawned;
    }

    private static List<SpawnItemDefinition> CollectRequestedItems(MansionModel mansion)
    {
        List<SpawnItemDefinition> itemsToSpawn = new();
        if (mansion.InitialSpawnItemDefinitions != null)
        {
            itemsToSpawn.AddRange(mansion.InitialSpawnItemDefinitions);
        }
        foreach (Room room in mansion.Rooms)
        {
            if (room == null)
            {
                continue;
            }

            foreach (SpawnItemDefinition itemDefinition in room.RequestedItems)
            {
                itemsToSpawn.Add(itemDefinition);
            }
        }

        return itemsToSpawn;
    }

    private static List<ItemSpawnPoint> CollectSpawnPoints(MansionModel mansion)
    {
        List<ItemSpawnPoint> spawnPoints = new();
        HashSet<Room> visitedRooms = new();
        foreach (Room room in mansion.Rooms)
        {
            if (room == null || !room.gameObject.activeInHierarchy || !visitedRooms.Add(room))
            {
                continue;
            }

            List<ItemSpawnPoint> roomSpawnPoints = room.GetItemSpawnPoints();
            spawnPoints.AddRange(roomSpawnPoints);
        }

        return spawnPoints;
    }

    private static bool TrySelectSpawnPoint(SpawnItemDefinition itemDefinition, List<ItemSpawnPoint> availableSpawnPoints, out ItemSpawnPoint chosenSpawnPoint)
    {
        List<ItemSpawnPoint> validSpawnPoints = availableSpawnPoints.FindAll(sp => sp != null && sp.CanSpawnItem(itemDefinition));
        if (validSpawnPoints.Count == 0)
        {
            chosenSpawnPoint = null;
            return false;
        }

        chosenSpawnPoint = validSpawnPoints[Random.Range(0, validSpawnPoints.Count)];
        return true;
    }

    private static bool IsSpawnableDefinition(SpawnItemDefinition itemDefinition)
    {
        return itemDefinition != null && itemDefinition.ItemDefinition != null && itemDefinition.ItemPrefab != null;
    }

    private static string GetItemLabel(SpawnItemDefinition itemDefinition)
    {
        if (itemDefinition == null)
        {
            return "<null definition>";
        }

        if (itemDefinition.ItemPrefab != null)
        {
            return itemDefinition.ItemPrefab.name;
        }

        if (itemDefinition.ItemDefinition != null)
        {
            return itemDefinition.ItemDefinition.name;
        }

        return itemDefinition.name;
    }

    private GameObject SpawnItem(SpawnItemDefinition spawnDefinition, ItemSpawnPoint spawnPoint, ScoreManager scoreManager)
    {
        Transform placement = spawnPoint.transform;
        Quaternion rotation = spawnDefinition.UseSpawnPointRotation ? placement.rotation : Quaternion.identity;
        var instance = Instantiate(spawnDefinition.ItemPrefab, placement.position, rotation);
        // Keep the pickup at its authored world size while it follows the furniture.
        instance.transform.SetParent(placement, worldPositionStays: true);
        instance.transform.localScale *= spawnDefinition.SpawnScaleMultiplier;
        if (scoreManager != null) scoreManager.BindHierarchy(instance);
        if (instance.TryGetComponent<ITargetable>(out var targetable))
        {
            targetable.TargetID = spawnDefinition.targetID;
        }
        if (instance.TryGetComponent<KeyPickup>(out var key))
        {
            key.TargetLabel = spawnDefinition.TargetLabel;
        }
        spawnPoint.MarkAsOccupied();
        return instance;
    }
}
