#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine.TestTools;

public class HandAnimationTests
{
    static IEnumerator Run(string name)
    {
        var iterator=(IEnumerator)Type.GetType("HandAnimationChecks, Assembly-CSharp-Editor",true).GetMethod(name).Invoke(null,null);
        try {while(iterator.MoveNext()) yield return iterator.Current;}
        finally {(iterator as IDisposable)?.Dispose();}
    }
    [UnityTest] public IEnumerator DrinkingAndFinalFlask()=>Run(nameof(DrinkingAndFinalFlask));
    [UnityTest] public IEnumerator CancellationAndCommittedEffects()=>Run(nameof(CancellationAndCommittedEffects));
    [UnityTest] public IEnumerator ReloadTimingAndRevalidation()=>Run(nameof(ReloadTimingAndRevalidation));
    [UnityTest] public IEnumerator PauseDisableAndFailedUse()=>Run(nameof(PauseDisableAndFailedUse));
    [UnityTest] public IEnumerator WorldInteractionLifecycle()=>Run(nameof(WorldInteractionLifecycle));
    [UnityTest] public IEnumerator RejectedWorldInteractions()=>Run(nameof(RejectedWorldInteractions));
    [UnityTest] public IEnumerator HUDAndRig()=>Run(nameof(HUDAndRig));
    [UnityTest] public IEnumerator InteractionWristOrientation()=>Run(nameof(InteractionWristOrientation));
    [UnityTest] public IEnumerator ItemMotionWristOrientation()=>Run(nameof(ItemMotionWristOrientation));
}
#endif
