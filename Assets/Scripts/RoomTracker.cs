using System.Collections.Generic;
using UnityEngine;

public class RoomTracker : MonoBehaviour
{
    private readonly List<(Collider Collider, Room Room)> occupiedRooms = new();

    public Room CurrentRoom { get; private set; }

    public Room OccupiedRoom
    {
        get
        {
            for (int index = occupiedRooms.Count - 1; index >= 0; index--)
            {
                var (collider, room) = occupiedRooms[index];
                if (collider != null && collider.enabled && room != null && room.isActiveAndEnabled)
                    return room;

                occupiedRooms.RemoveAt(index);
            }

            return null;
        }
    }

    public void Initialize(Room startingRoom)
    {
        if (startingRoom == null)
        {
            Debug.LogWarning("RoomTracker.Initialize: startingRoom is null.");
            return;
        }
        occupiedRooms.Clear();
        CurrentRoom = startingRoom;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<Room>(out var room))
        {
            CurrentRoom = room;
            occupiedRooms.Add((other, room));
        }
    }

    void OnTriggerExit(Collider other)
    {
        occupiedRooms.RemoveAll(entry => entry.Collider == other);
    }

    void OnDisable()
    {
        occupiedRooms.Clear();
    }
}
