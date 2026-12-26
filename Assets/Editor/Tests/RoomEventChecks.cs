#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class RoomEventChecks
{
    public static IEnumerator ExplosionAndRecovery()
    {
        var roomRoot = new GameObject("Room event test room");
        var room = roomRoot.AddComponent<Room>();
        var trigger = roomRoot.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        var player = new GameObject("Room event test player");
        player.transform.position = Vector3.right * 100f;
        var runner = player.AddComponent<RoomEventRunner>();
        var fixture = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Prefabs/Objects/CeilingLight.prefab"), roomRoot.transform).GetComponentInChildren<LightObject>();
        var roomSettings = new SerializedObject(room);
        roomSettings.FindProperty("lightObjectsParent").objectReferenceValue = fixture.gameObject;
        roomSettings.ApplyModifiedPropertiesWithoutUndo();
        var definition = Object.Instantiate(AssetDatabase.LoadAssetAtPath<LightBulbExplosionEvent>(
            "Assets/SOInstances/LightBulbExplosionEvent.asset"));
        var settings = new SerializedObject(definition);
        settings.FindProperty("chance").floatValue = 1f;
        settings.FindProperty("minRecoverySeconds").floatValue = 0.25f;
        settings.FindProperty("maxRecoverySeconds").floatValue = 0.25f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        var runnerSettings = new SerializedObject(runner);
        var events = runnerSettings.FindProperty("roomEvents");
        events.arraySize = 1;
        events.GetArrayElementAtIndex(0).objectReferenceValue = definition;
        runnerSettings.ApplyModifiedPropertiesWithoutUndo();

        GameObject effect = null;
        try
        {
            fixture.ToggleLight(true);
            fixture.SetPower(true);
            player.SendMessage("OnTriggerEnter", trigger);
            yield return null;
            Check(fixture.IsBroken && fixture.IsOn && !fixture.IsLit, "Entry bursts one lit fixture and preserves the switch.");
            effect = GameObject.Find("LightBulbExplosion(Clone)");
            Check(effect != null, "Entry instantiates the explosion effect.");
            Check(effect.GetComponentInChildren<AudioSource>().clip.name == "lightbulb", "The effect uses lightbulb.wav.");
            Check(effect.GetComponentInChildren<ParticleSystem>().emission.enabled, "Sparks can emit.");

            fixture.ToggleLight(false);
            yield return new WaitForSeconds(0.35f);
            Check(!fixture.IsBroken && !fixture.IsLit, "Repair respects the switch while it is off.");
            fixture.ToggleLight(true);
            fixture.SetPower(false);
            definition.Roll(room, RoomEventTrigger.Walking);
            Check(!fixture.IsBroken, "An unpowered fixture is ineligible.");

            fixture.SetPower(true);
            definition.Roll(room, RoomEventTrigger.Walking);
            Check(fixture.IsBroken, "A repaired fixture can burst again on a walking check.");
            yield return new WaitForSeconds(0.35f);
            Check(fixture.IsLit, "Repair relights a switched-on powered fixture.");
        }
        finally
        {
            foreach (var activeEffect in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
            {
                if (activeEffect.name == "LightBulbExplosion(Clone)")
                    Object.Destroy(activeEffect.gameObject);
            }
            Object.Destroy(definition);
            Object.Destroy(player);
            Object.Destroy(roomRoot);
        }
    }

    public static IEnumerator WalkingDispatchesPluggableEvent()
    {
        Vector3 origin = new Vector3(1000f, 20f, 1000f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = origin + Vector3.down * 0.5f;
        floor.transform.localScale = new Vector3(20f, 1f, 20f);
        var roomRoot = new GameObject("Room event test room");
        roomRoot.AddComponent<Room>();
        var trigger = roomRoot.AddComponent<BoxCollider>();
        trigger.isTrigger = true;

        var player = new GameObject("Room event test player");
        player.transform.position = origin;
        var runner = player.AddComponent<RoomEventRunner>();
        var controller = player.GetComponent<CharacterController>();
        controller.center = Vector3.up;

        var definition = ScriptableObject.CreateInstance<RoomEventProbe>();
        var settings = new SerializedObject(definition);
        settings.FindProperty("chance").floatValue = 1f;
        settings.FindProperty("walkingCheckInterval").floatValue = 0.1f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        var runnerSettings = new SerializedObject(runner);
        var events = runnerSettings.FindProperty("roomEvents");
        events.arraySize = 1;
        events.GetArrayElementAtIndex(0).objectReferenceValue = definition;
        runnerSettings.ApplyModifiedPropertiesWithoutUndo();

        try
        {
            Physics.SyncTransforms();
            player.SendMessage("OnTriggerEnter", trigger);
            controller.Move(Vector3.down * 0.25f);
            yield return new WaitForSeconds(0.2f);
            Check(definition.Entries == 1 && definition.WalkingChecks == 0,
                "The generic event receives one entry and no walking checks while idle.");

            float deadline = Time.time + 0.5f;
            while (definition.WalkingChecks == 0 && Time.time < deadline)
            {
                controller.Move(new Vector3(2f, -2f, 0f) * Time.deltaTime);
                yield return null;
            }

            Check(definition.WalkingChecks > 0, "The runner dispatches while walking inside the room.");
            int checks = definition.WalkingChecks;
            player.SendMessage("OnTriggerExit", trigger);
            deadline = Time.time + 0.2f;
            while (Time.time < deadline)
            {
                controller.Move(new Vector3(2f, -2f, 0f) * Time.deltaTime);
                yield return null;
            }
            Check(definition.WalkingChecks == checks, "Movement outside a room does not dispatch room events.");
        }
        finally
        {
            Object.Destroy(definition);
            Object.Destroy(player);
            Object.Destroy(roomRoot);
            Object.Destroy(floor);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}

public class RoomEventProbe : RoomEvent
{
    public int Entries { get; private set; }
    public int WalkingChecks { get; private set; }

    protected override void TryRun(Room room, RoomEventTrigger trigger)
    {
        if (trigger == RoomEventTrigger.Enter)
            Entries++;
        else
            WalkingChecks++;
    }
}
#endif
