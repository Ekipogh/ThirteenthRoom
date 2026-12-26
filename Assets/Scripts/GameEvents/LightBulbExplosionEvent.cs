using UnityEngine;

[CreateAssetMenu(menuName = "Room Events/Lightbulb Explosion")]
public class LightBulbExplosionEvent : RoomEvent
{
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField, Min(0f)] private float minRecoverySeconds = 45f;
    [SerializeField, Min(0f)] private float maxRecoverySeconds = 75f;
    [SerializeField, Min(0.1f)] private float effectLifetime = 3f;

    protected override void TryRun(Room room, RoomEventTrigger trigger)
    {
        if (explosionPrefab == null)
            return;

        var fixtures = room.GetLightObjects();
        fixtures.RemoveAll(fixture => fixture == null || !fixture.IsLit);
        if (fixtures.Count == 0)
            return;

        LightObject fixture = fixtures[Random.Range(0, fixtures.Count)];
        float delay = Random.Range(minRecoverySeconds, Mathf.Max(minRecoverySeconds, maxRecoverySeconds));
        Vector3 position = fixture.BulbPosition;
        if (fixture.TryBreakLight(delay))
        {
            GameObject effect = Instantiate(explosionPrefab, position, Quaternion.identity);
            Destroy(effect, effectLifetime);
        }
    }
}
