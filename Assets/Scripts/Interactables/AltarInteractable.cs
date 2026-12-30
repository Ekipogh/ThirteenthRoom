using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct AltarPoint
{
    public Transform transform;
    public bool occupied;
    public GameObject glowEffect;
    public GameObject failEffect;
}

public class AltarInteractable : MonoBehaviour, IScoreReceiver, IInteractable
{
    [SerializeField] private List<AltarPoint> AltarPedistals;
    [SerializeField] private List<SpawnItemDefinition> AltarItems;
    private List<ItemDefinition> _choosenItems;
    [SerializeField] private SpawnItemDefinition PoemSpawnDefinition;
    [SerializeField] AgitationEmitter agitationEmitter;

    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private float _altarScore = 150f;
    public void BindScoreManager(ScoreManager manager) => scoreManager = manager;

    private readonly HashSet<ItemDefinition> _placedItems = new();

    public string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        if (!HasUnoccupiedAltarPoint()) return "The Altar is complete";

        ItemDefinition heldItem = GetHeldItem(playerInteractor);
        if (heldItem == null) return "Choose an offering for the altar";

        return FindOffering(heldItem) != null
            ? "Place your offering on the altar"
            : "The altar does not accept the offering";
    }

    public bool Interact(PlayerInteractor playerInteractor)
    {
        ItemDefinition heldItem = GetHeldItem(playerInteractor);
        SpawnItemDefinition offering = heldItem != null ? FindOffering(heldItem) : null;
        if (offering == null || _choosenItems == null || _placedItems.Contains(heldItem) ||
            !TryGetRandomUnoccupiedAltarPoint(out int pointIndex))
            return false;

        bool correct = _choosenItems.Contains(heldItem);
        if (correct && offering.ItemPrefab == null)
        {
            Debug.LogWarning($"Altar item '{heldItem.name}' has no spawn prefab.", this);
            return false;
        }

        if (!playerInteractor.Inventory.RemoveItem(heldItem)) return false;

        AltarPoint point = AltarPedistals[pointIndex];
        if (!correct)
        {
            if (point.failEffect != null)
            {
                point.failEffect.SetActive(false);
                point.failEffect.SetActive(true);
            }

            agitationEmitter?.Emit();
            return true;
        }

        GameObject display = Instantiate(
            offering.ItemPrefab,
            point.transform.position,
            point.transform.rotation,
            point.transform);
        foreach (Collider collider in display.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;

        if (point.failEffect != null) point.failEffect.SetActive(false);
        if (point.glowEffect != null) point.glowEffect.SetActive(true);
        point.occupied = true;
        AltarPedistals[pointIndex] = point;
        _placedItems.Add(heldItem);

        if (_placedItems.Count == _choosenItems.Count)
            scoreManager?.AddScore(_altarScore);

        return true;
    }

    private static ItemDefinition GetHeldItem(PlayerInteractor playerInteractor)
    {
        if (playerInteractor == null || playerInteractor.Inventory == null) return null;

        var selected = playerInteractor.GetComponent<PlayerItemController>()?.Slots?.Selected;
        return selected is InventoryEntry entry && playerInteractor.Inventory.Quantity(entry) > 0
            ? entry.Definition
            : null;
    }

    private SpawnItemDefinition FindOffering(ItemDefinition item)
    {
        return AltarItems?.Find(candidate => candidate != null && candidate.ItemDefinition == item);
    }

    private bool HasUnoccupiedAltarPoint()
    {
        if (AltarPedistals == null) return false;

        foreach (AltarPoint point in AltarPedistals)
        {
            if (!point.occupied && point.transform != null)
                return true;
        }

        return false;
    }

    private bool TryGetRandomUnoccupiedAltarPoint(out int pointIndex)
    {
        if (AltarPedistals == null)
        {
            pointIndex = -1;
            return false;
        }

        var unoccupiedPoints = new List<int>();
        for (int i = 0; i < AltarPedistals.Count; i++)
        {
            AltarPoint point = AltarPedistals[i];
            if (!point.occupied && point.transform != null)
                unoccupiedPoints.Add(i);
        }

        if (unoccupiedPoints.Count == 0)
        {
            pointIndex = -1;
            return false;
        }

        pointIndex = unoccupiedPoints[Random.Range(0, unoccupiedPoints.Count)];
        return true;
    }

    internal IReadOnlyList<SpawnItemDefinition> Offerings => AltarItems;
    internal SpawnItemDefinition Poem => PoemSpawnDefinition;

    internal string CreatePoem()
    {
        _choosenItems ??= ChooseItems();
        return "Three gifts shall wake the sleeping stone.\n" +
            "Bring what these verses make known.\n\n" +
            string.Join("\n\n", _choosenItems.ConvertAll(item => item.AdditionalInformation));
    }

    private List<ItemDefinition> ChooseItems()
    {
        var candidates = new List<SpawnItemDefinition>(AltarItems);
        var chosenItems = new List<ItemDefinition>(3);

        for (int i = 0; i < 3; i++)
        {
            int selectedIndex = Random.Range(i, candidates.Count);
            (candidates[i], candidates[selectedIndex]) = (candidates[selectedIndex], candidates[i]);
            chosenItems.Add(candidates[i].ItemDefinition);
        }

        return chosenItems;
    }
    void Awake()
    {
        if (AltarItems == null || AltarItems.Count == 0) return;

        var room = GetComponentInParent<Room>();
        if (room == null)
        {
            Debug.LogWarning("AltarInteractable is not inside a Room. Cannot spawn items.");
            return;
        }

        foreach (var item in AltarItems)
        {
            room.RequestItem(item);
        }
        SpawnPoem(room);

    }

    void SpawnPoem(Room room)
    {
        if (room != null && AltarItems != null && AltarItems.Count >= 3)
        {
            string poemText = CreatePoem();
            room.RequestTrackedItem(PoemSpawnDefinition, result =>
            {
                if (result.Status != ItemSpawnStatus.Spawned ||
                !result.Instance.TryGetComponent<DocumentInteractable>(out var document))
                    return;

                document.SetTextOverride(poemText);
            });
        }
        else
        {
            Debug.LogWarning("Cannot spawn poem document. Ensure there are at least 3 altar items.");
        }
    }
}
