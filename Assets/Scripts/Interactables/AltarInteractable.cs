using System.Collections.Generic;
using UnityEngine;

public class AltarInteractable : MonoBehaviour, IScoreReceiver
{
    [SerializeField] private List<Transform> AltarPedistals;
    [SerializeField] private List<SpawnItemDefinition> AltarItems;
    [SerializeField] private SpawnItemDefinition PoemDocument;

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

    void SpawnPoem(Room room)
    {
        if (room != null && AltarItems != null && AltarItems.Count >= 3)
        {
            string poemText = $"You'll find the {AltarItems[0].ItemDefinition.DisplayName} and seek {AltarItems[1].ItemDefinition.DisplayName} around. {AltarItems[1].ItemDefinition.DisplayName} will make you split apart to cover more ground";
            PoemDocument.ItemPrefab.GetComponent<DocumentInteractable>().SetTextOverride(poemText);
            room.RequestItem(PoemDocument);
        }
        else
        {
            Debug.LogWarning("Cannot spawn poem document. Ensure there are at least 3 altar items.");
        }
    }
}
