using UnityEngine;

[CreateAssetMenu(fileName = "SpawnItemDefinition", menuName = "Scriptable Objects/SpawnItemDefinition")]
public class SpawnItemDefinition : ScriptableObject
{
    public ItemDefinition ItemDefinition;
    public GameObject ItemPrefab;
    public bool UseSpawnPointRotation;
    [Min(0.01f)] public float SpawnScaleMultiplier = 1f;
    public string targetID;
    [System.NonSerialized] public string TargetLabel;
}
