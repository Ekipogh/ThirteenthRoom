using System.Collections.Generic;
using UnityEngine;

public class AltarInteractable : MonoBehaviour, IScoreReceiver
{
    [SerializeField] private List<Transform> AltarPedistals;
    [SerializeField] private List<SpawnItemDefinition> AltarItems;
    private List<ItemDefinition> _choosenItems;
    [SerializeField] private SpawnItemDefinition PoemSpawnDefinition;

    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private float _altarScore = 150f;
    public void BindScoreManager(ScoreManager manager) => scoreManager = manager;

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

    void SpawnPoem(Room room)
    {
        if (room != null && AltarItems != null && AltarItems.Count >= 3)
        {
            //  Chose 3 items of of AltarItems
            _choosenItems = ChooseItems();
            string poemText = $"You'll find the {_choosenItems[0].DisplayName} and seek {_choosenItems[1].DisplayName} around. Look for {_choosenItems[2].DisplayName} and split your group apart to cover more ground";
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
