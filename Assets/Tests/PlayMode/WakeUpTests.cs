#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine.TestTools;
public class WakeUpTests
{
    [UnityTest] public IEnumerator OrbitTransitionAndObstructions() => Run(nameof(OrbitTransitionAndObstructions));
    [UnityTest] public IEnumerator StartupPauseAndRestart() => Run(nameof(StartupPauseAndRestart));
    static IEnumerator Run(string name)
    {
        var iterator=(IEnumerator)Type.GetType("WakeUpChecks, Assembly-CSharp-Editor",true).GetMethod(name).Invoke(null,null);
        try { while(iterator.MoveNext()) yield return iterator.Current; }
        finally { UnityEngine.Time.timeScale=1; (iterator as IDisposable)?.Dispose(); }
    }
}
#endif
