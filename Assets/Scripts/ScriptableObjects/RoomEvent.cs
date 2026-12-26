using UnityEngine;

public enum RoomEventTrigger
{
    Enter,
    Walking
}

public abstract class RoomEvent : ScriptableObject
{
    [SerializeField, Range(0f, 1f)] private float chance = 0.05f;
    [SerializeField, Min(0.1f)] private float walkingCheckInterval = 5f;

    public float WalkingCheckInterval => Mathf.Max(0.1f, walkingCheckInterval);

    public void Roll(Room room, RoomEventTrigger trigger)
    {
        if (chance > 0f && (chance >= 1f || Random.value < chance))
            TryRun(room, trigger);
    }

    protected abstract void TryRun(Room room, RoomEventTrigger trigger);
}
