#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine.TestTools;

public class RoomEventTests
{
    [UnityTest]
    public IEnumerator ExplosionAndRecovery() => Run(nameof(ExplosionAndRecovery));

    [UnityTest]
    public IEnumerator WalkingDispatchesPluggableEvent() => Run(nameof(WalkingDispatchesPluggableEvent));

    private static IEnumerator Run(string methodName)
    {
        var checks = Type.GetType("RoomEventChecks, Assembly-CSharp-Editor", true);
        return (IEnumerator)checks.GetMethod(methodName).Invoke(null, null);
    }
}
#endif
