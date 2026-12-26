using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RoomTracker), typeof(CharacterController))]
public class RoomEventRunner : MonoBehaviour
{
    [SerializeField] private RoomEvent[] roomEvents;

    private readonly Dictionary<RoomEvent, float> walkingTime = new();
    private RoomTracker roomTracker;
    private CharacterController player;
    private PlayerController playerController;
    private Room lastRoom;

    private void Awake()
    {
        roomTracker = GetComponent<RoomTracker>();
        player = GetComponent<CharacterController>();
        playerController = GetComponent<PlayerController>();
    }

    private void OnDisable()
    {
        lastRoom = null;
        walkingTime.Clear();
    }

    private void LateUpdate()
    {
        if (Time.deltaTime <= 0f || roomEvents == null)
            return;

        if (playerController != null && (!playerController.IsInitialized || playerController.GameplayInputBlocked))
            return;

        Room room = roomTracker.OccupiedRoom;
        bool entered = room != lastRoom;
        if (entered)
        {
            lastRoom = room;
            walkingTime.Clear();
        }

        if (room == null)
            return;

        Vector3 velocity = player.velocity;
        velocity.y = 0f;
        bool walking = player.enabled && player.isGrounded && velocity.sqrMagnitude > 0.01f;
        if (!entered && !walking)
            return;

        for (int index = 0; index < roomEvents.Length; index++)
        {
            RoomEvent roomEvent = roomEvents[index];
            if (roomEvent == null || System.Array.IndexOf(roomEvents, roomEvent) != index)
                continue;

            if (entered)
            {
                roomEvent.Roll(room, RoomEventTrigger.Enter);
                continue;
            }

            walkingTime.TryGetValue(roomEvent, out float elapsed);
            elapsed += Time.deltaTime;
            if (elapsed >= roomEvent.WalkingCheckInterval)
            {
                elapsed = 0f;
                roomEvent.Roll(room, RoomEventTrigger.Walking);
            }

            walkingTime[roomEvent] = elapsed;
        }
    }
}
