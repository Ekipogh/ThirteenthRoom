#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

public static class WakeUpChecks
{
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    public static IEnumerator StartupPauseAndRestart()
    {
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        PlayerWakeUpController wake = null;
        for (int i=0;i<20;i++) { wake=UnityEngine.Object.FindFirstObjectByType<PlayerWakeUpController>(); if(wake!=null && wake.IsRunning) break; yield return null; }
        Check(wake != null && wake.IsRunning,"Wake-up starts after scene load");
        var player=wake.GetComponent<PlayerController>();
        var items=wake.GetComponent<PlayerItemController>();
        var manager=UnityEngine.Object.FindFirstObjectByType<GameManager>();
        Check(manager.currentState==GameState.Starting && player.StartupLocked,"Startup owns gameplay lock");
        Check(!items.GameplayActive && !items.TryUseSelected() && !items.TryReload(),"Item actions rejected");
        items.SetInventoryOpen(true); Check(!items.IsInventoryOpen,"Inventory rejected");
        var position=player.transform.position; var rotation=player.transform.rotation;
        float aggression=manager.Aggression.ElapsedSeconds;
        float elapsed=wake.Elapsed;
        var openingCamera=player.PlayerCamera;
        Vector3 orbitStart=openingCamera.transform.position;
        Check(Vector3.Distance(orbitStart,player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position)>2f,"Opening starts outside the player");
        int headMask=1<<LayerMask.NameToLayer("PlayerHead");
        Check((openingCamera.cullingMask & headMask)!=0,"External shot includes the visible head");
        Time.timeScale=0;
        yield return new WaitForSecondsRealtime(.15f);
        Check(Mathf.Approximately(wake.Elapsed,elapsed),"Time-scale pause freezes wake-up");
        Check(Vector3.Distance(openingCamera.transform.position,orbitStart)<.001f,"Pause freezes the camera orbit");
        Time.timeScale=1;
        manager.currentState=GameState.Paused;
        yield return new WaitForSecondsRealtime(.15f);
        Check(Mathf.Approximately(wake.Elapsed,elapsed),"State pause freezes wake-up");
        manager.currentState=GameState.Starting;
        yield return new WaitForSeconds(.3f);
        Check(manager.Aggression.ElapsedSeconds==aggression,"Startup does not advance aggression clock");
        Check(Vector3.Distance(player.transform.position,position)<.001f && Quaternion.Angle(player.transform.rotation,rotation)<.01f,"Root placement held");
        // Sampling late in the clip must raise the actual body, not only the camera.
        float highBefore=player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position.y;
        yield return new WaitForSeconds(Mathf.Max(.1f, wake.Duration - wake.Elapsed - .4f));
        float highAfter=player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position.y;
        Check(highAfter > highBefore + 1f,"Vertical root motion remains in the rising body pose");
        yield return new WaitForSeconds(.6f);
        Check(manager.currentState==GameState.Playing && !player.StartupLocked && !wake.IsRunning,"Completion restores gameplay");
        Check(items.GameplayActive,"Items active after completion");
        Check((openingCamera.cullingMask & headMask)==0,"First-person handoff restores head exclusion");
        Check(Vector3.Dot(player.PlayerCamera.transform.forward,player.transform.forward)>.98f,"Gameplay camera matches final facing");
        var animator=player.GetComponentInChildren<Animator>();
        Check(animator.GetLayerWeight(animator.GetLayerIndex("StandUp"))==0,"Stand-up layer released");
        Check(!player.GetComponentInChildren<WakeUpEyelids>(true).gameObject.activeInHierarchy,"Eyelids removed");
        if(player.StartingRoomForWakeUp.TryGetDoorPosition(RoomDirection.North,out var door))
            Check(Vector3.Dot(player.transform.forward,(door-player.transform.position).normalized)>.98f,"Faces north doorway");
        manager.OnPlayerDeath(); Check(manager.currentState==GameState.GameOver,"Capture keeps game-over screen");
        manager.RestartGame();
        yield return null; yield return null; yield return null;
        var next=UnityEngine.Object.FindFirstObjectByType<PlayerWakeUpController>();
        Check(next!=null && next!=wake && next.IsRunning,"Restart creates and runs a fresh wake-up");
        Check(next.GetComponent<PlayerController>().StartupLocked,"Restart locks controls again");
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        yield return null; yield return null;
        Check(UnityEngine.Object.FindObjectsByType<WakeUpEyelids>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==1,"Scene unload leaves exactly one new overlay");
        Time.timeScale=1;
    }
    public static IEnumerator OrbitTransitionAndObstructions()
    {
        yield return SceneManager.LoadSceneAsync("Assets/Scenes/GameScene.unity");
        PlayerWakeUpController wake=null;
        for(int i=0;i<20;i++) { wake=UnityEngine.Object.FindFirstObjectByType<PlayerWakeUpController>(); if(wake!=null && wake.IsRunning) break; yield return null; }
        Check(wake!=null && wake.IsRunning,"Orbit sequence starts");
        var camera=wake.GetComponent<PlayerController>().PlayerCamera;
        var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var sample=typeof(PlayerWakeUpController).GetMethod("Sample",flags);
        var follow=typeof(PlayerWakeUpController).GetMethod("FollowCamera",flags);
        var elapsed=typeof(PlayerWakeUpController).GetProperty("Elapsed");
        var originalPosition=(Vector3)typeof(PlayerWakeUpController).GetField("cameraLocalPosition",flags).GetValue(wake);
        var originalRotation=(Quaternion)typeof(PlayerWakeUpController).GetField("cameraLocalRotation",flags).GetValue(wake);
        int originalMask=(int)typeof(PlayerWakeUpController).GetField("originalCullingMask",flags).GetValue(wake);
        Time.timeScale=0;
        Vector3 initial=camera.transform.position;
        elapsed.SetValue(wake,1.5f); sample.Invoke(wake,null); follow.Invoke(wake,null);
        Check(Vector3.Distance(initial,camera.transform.position)>.5f,"Orbit moves around the animated body");
        elapsed.SetValue(wake,wake.Duration-.001f); sample.Invoke(wake,null); follow.Invoke(wake,null);
        Check(Vector3.Distance(camera.transform.position,camera.transform.parent.TransformPoint(originalPosition))<.02f,"Approach reaches first-person position without a final jump");
        Check(Quaternion.Angle(camera.transform.rotation,camera.transform.parent.rotation*originalRotation)<.1f,"Approach reaches gameplay facing");
        Check(camera.cullingMask==originalMask,"Head hidden before entering first person");
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
        try {
            Vector3 target=new Vector3(45000,10,45000);
            wall.transform.position=target+Vector3.back*3f; wall.transform.localScale=new Vector3(4,4,.5f);
            Physics.SyncTransforms();
            var resolve=typeof(PlayerWakeUpController).GetMethod("ResolveCameraObstructions",flags);
            Vector3 position=(Vector3)resolve.Invoke(wake,new object[]{target,target+Vector3.back*8f});
            Check(Vector3.Distance(position,target)<3f,"Solid obstruction shortens camera distance");
            wall.GetComponent<Collider>().isTrigger=true; Physics.SyncTransforms();
            position=(Vector3)resolve.Invoke(wake,new object[]{target,target+Vector3.back*8f});
            Check(Vector3.Distance(position,target)>7.9f,"Trigger volumes do not obstruct the shot");
        } finally { UnityEngine.Object.DestroyImmediate(wall); }
        wake.enabled=false;
        Check(camera.cullingMask==originalMask && Vector3.Distance(camera.transform.localPosition,originalPosition)<.001f,"Cancellation restores camera mask and local position");
        Check(Quaternion.Angle(camera.transform.localRotation,originalRotation)<.01f,"Cancellation restores camera local rotation");
        Time.timeScale=1;
    }

}
#endif
