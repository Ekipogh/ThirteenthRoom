using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class BuildHands
{
    const string Folder = "Assets/PlayerHands";
    static Vector3 R = new Vector3(.16f,-.09f,.26f), L = new Vector3(-.16f,-.11f,.25f);
    static Vector3 RE = new Vector3(0,-90,-90), LE = new Vector3(0,-90,90);
    public static object Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "PlayerHands");
        var grip = Clip("Grip", new[]{0f,.1f},new[]{new Vector3(.12f,-.09f,.26f),new Vector3(.12f,-.09f,.26f)});
        var gunGrip = Clip("GunGrip", new[]{0f,.1f},new[]{R,R});
        var press = Clip("Reach", new[]{0f,.16f,.32f,.5f}, new[]{R,new Vector3(.08f,-.08f,.32f),new Vector3(.08f,-.08f,.32f),R}, null,
            new[]{L,new Vector3(-.22f,-.3f,.12f),new Vector3(-.22f,-.3f,.12f),L});
        var start=Clip("WorkStart",new[]{0f,.25f},new[]{R,new Vector3(.16f,-.09f,.28f)},null,new[]{L,new Vector3(-.16f,-.09f,.28f)});
        var loop=Clip("WorkLoop",new[]{0f,.3f,.6f,.9f,1.2f},new[]{new Vector3(.16f,-.09f,.28f),new Vector3(.16f,-.07f,.29f),new Vector3(.16f,-.09f,.28f),new Vector3(.16f,-.11f,.27f),new Vector3(.16f,-.09f,.28f)},null,
            new[]{new Vector3(-.16f,-.09f,.28f),new Vector3(-.16f,-.11f,.27f),new Vector3(-.16f,-.09f,.28f),new Vector3(-.16f,-.07f,.29f),new Vector3(-.16f,-.09f,.28f)});
        var end=Clip("WorkEnd",new[]{0f,.25f},new[]{new Vector3(.16f,-.09f,.28f),R},null,new[]{new Vector3(-.16f,-.09f,.28f),L});
        FixInteractionRotations();
        var drink=Clip("Drink",new[]{0f,.3f,.65f,.9f,1.25f,1.65f},
            new[]{R,new Vector3(.13f,-.12f,.23f),new Vector3(.08f,-.09f,.19f),new Vector3(.06f,-.06f,.18f),new Vector3(.08f,-.09f,.19f),R},
            new[]{RE,RE,Tilt(-35),Tilt(-65),Tilt(-35),RE});
        var fire=Clip("Fire",new[]{0f,.05f,.14f,.28f},new[]{R,R+new Vector3(0,.035f,-.07f),R+new Vector3(0,.015f,-.025f),R},new[]{RE,Tilt(-12),Tilt(-4),RE});
        var reload=Clip("Reload",new[]{0f,.3f,.8f,1.1f,1.4f,1.75f},
            new[]{R,new Vector3(.1f,-.06f,.24f),new Vector3(.1f,-.06f,.24f),new Vector3(.1f,-.06f,.24f),new Vector3(.13f,-.06f,.25f),R},
            new[]{RE,(Quaternion.Euler(0,0,40)*Quaternion.Euler(RE)).eulerAngles,(Quaternion.Euler(0,0,40)*Quaternion.Euler(RE)).eulerAngles,(Quaternion.Euler(0,0,40)*Quaternion.Euler(RE)).eulerAngles,RE,RE},
            new[]{L,new Vector3(-.05f,-.08f,.25f),new Vector3(.02f,-.04f,.25f),new Vector3(.02f,-.04f,.25f),new Vector3(-.05f,-.08f,.25f),L});
        // Isolate player changes from the imported locomotion controller.
        var prefab=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
        try
        {
            var animator=prefab.GetComponentInChildren<Animator>();
            string controllerPath=Folder+"/PlayerLocomotion.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller==null)
            {
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController),controllerPath);
                controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            }
            var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder+"/Arms.mask");
            if (mask==null)
            {
                mask=new AvatarMask();
                for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++) mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,false);
                foreach(var part in new[]{AvatarMaskBodyPart.LeftArm,AvatarMaskBodyPart.RightArm,AvatarMaskBodyPart.LeftFingers,AvatarMaskBodyPart.RightFingers,AvatarMaskBodyPart.LeftHandIK,AvatarMaskBodyPart.RightHandIK}) mask.SetHumanoidBodyPartActive(part,true);
                AssetDatabase.CreateAsset(mask,Folder+"/Arms.mask");
            }
            if (!controller.layers.Any(x=>x.name=="Hands"))
            {
                controller.AddLayer("Hands"); var layers=controller.layers; var layer=layers[layers.Length-1];
                layer.avatarMask=mask;layer.defaultWeight=1f;layer.iKPass=true;layer.stateMachine.AddState("HandIK");
                controller.layers=layers;EditorUtility.SetDirty(controller);
            }
            animator.runtimeAnimatorController=controller;
            var hands=prefab.GetComponent<PlayerHandController>() ?? prefab.AddComponent<PlayerHandController>();
            hands.Press=press;hands.HoldStart=start;hands.HoldLoop=loop;hands.HoldEnd=end;
            var relay=animator.GetComponent<PlayerHandIK>() ?? animator.gameObject.AddComponent<PlayerHandIK>();relay.Owner=hands;
            PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Prefabs/Player.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }

        foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/SOInstances/ItemDefinitions"}))
        {
            var item=AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            string source=null;
            if(item.UseEffect==ItemUseEffect.StaminaPotion) source="Assets/Thirdparty/PolygonHorrorMansion/Prefabs/Props/SM_Prop_Exorcist_Bottle_01.prefab";
            else
            {
                var spawn=AssetDatabase.FindAssets("t:SpawnItemDefinition",new[]{"Assets/SOInstances"}).Select(g=>AssetDatabase.LoadAssetAtPath<SpawnItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(s=>s.ItemDefinition==item && s.ItemPrefab!=null);
                if(spawn!=null) source=AssetDatabase.GetAssetPath(spawn.ItemPrefab);
            }
            GameObject model=source!=null?AssetDatabase.LoadAssetAtPath<GameObject>(source):null;
            if(item.ItemId=="fruit")
            {
                var plant=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Objects/Plant.prefab").GetComponent<PlantInteractable>();
                model=(GameObject)new SerializedObject(plant).FindProperty("fruitTransform").objectReferenceValue;
            }
            if(model==null) throw new Exception("No held model for "+item.DisplayName);
            var visual=Visual(item.ItemId,model);
            string path=Folder+"/"+item.name+"Hands.asset";
            var profile=AssetDatabase.LoadAssetAtPath<HandPresentationProfile>(path);
            if(profile==null) {profile=ScriptableObject.CreateInstance<HandPresentationProfile>();AssetDatabase.CreateAsset(profile,path);}
            profile.HeldPrefab=visual;profile.Grip=item.UseEffect==ItemUseEffect.Gun?gunGrip:grip;
            // Wrist local +X points along the fingers; orient the prop upright and forward in camera space.
            profile.AttachmentEuler=Quaternion.Inverse(Quaternion.Euler(RE)).eulerAngles;
            profile.AttachmentPosition=new Vector3(.06f,-.025f,0f);
            var renderers=visual.GetComponentsInChildren<Renderer>(true);
            var bounds=renderers[0].bounds;foreach(var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            float maxSize=Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
            float desired=item.ItemId=="fruit"?.18f:item.UseEffect==ItemUseEffect.StaminaPotion?.14f:.24f;
            profile.AttachmentScale=Vector3.one*(item.UseEffect==ItemUseEffect.Gun?1f:Mathf.Min(1f,desired/Mathf.Max(.001f,maxSize)));
            if(item.UseEffect==ItemUseEffect.Gun) {profile.Use=fire;profile.Reload=reload;profile.ReloadEffectTime=1.1f;}
            if(item.UseEffect==ItemUseEffect.StaminaPotion) {profile.Use=drink;profile.UseEffectTime=.9f;}
            EditorUtility.SetDirty(profile);item.HandPresentation=profile;EditorUtility.SetDirty(item);
        }
        AssetDatabase.SaveAssets();
        return "Player arms, clips, visual-only held prefabs and item profiles authored.";
    }
    static GameObject Visual(string id,GameObject original)
    {
        var root=UnityEngine.Object.Instantiate(original);root.name=id+"Held";
        try
        {
            root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);root.transform.localScale=Vector3.one;
            root.SetActive(true);
            foreach(var component in root.GetComponentsInChildren<Component>(true).Reverse())
                if(!(component is Transform) && !(component is MeshFilter) && !(component is Renderer)) UnityEngine.Object.DestroyImmediate(component);
            foreach(var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=2;
            return PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+id+"Held.prefab");
        }
        finally {UnityEngine.Object.DestroyImmediate(root);}
    }
    static AnimationClip Clip(string name,float[] times,Vector3[] right,Vector3[] euler=null,Vector3[] left=null)
    {
        string path=Folder+"/"+name+".anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip==null) {clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);} else clip.ClearCurves();
        clip.frameRate=60f;
        Curves(clip,"RightHand","m_LocalPosition",times,right,false);
        Curves(clip,"LeftHand","m_LocalPosition",times,left??times.Select(_=>L).ToArray(),false);
        Rotations(clip,"RightHand",times,euler??times.Select(_=>RE).ToArray());
        Rotations(clip,"LeftHand",times,times.Select(_=>LE).ToArray());
        clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);return clip;
    }
    // Rotation-only repair: preserve clip positions, timing, item profiles and importer settings.
    public static object FixInteractionRotations()
    {
        var player=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        var animator=player.GetComponentInChildren<Animator>();
        var right=NeutralReachRotation(animator,HumanBodyBones.RightHand,HumanBodyBones.RightLowerArm,player.transform.up);
        var left=NeutralReachRotation(animator,HumanBodyBones.LeftHand,HumanBodyBones.LeftLowerArm,player.transform.up);
        foreach(var name in new[]{"Reach","WorkStart","WorkLoop","WorkEnd"})
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+name+".anim");
            if(clip==null) throw new Exception("Missing interaction clip: "+name);
            var times=new[]{0f,clip.length};
            Rotations(clip,"RightHand",times,new[]{right.eulerAngles,right.eulerAngles});
            if(name!="Reach") Rotations(clip,"LeftHand",times,new[]{left.eulerAngles,left.eulerAngles});
            clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);
        }
        MakeReachRightHandOnly();
        AssetDatabase.SaveAssets();
        return "Updated interaction wrists to the rig's neutral forward reach.";
    }
    public static object MakeReachRightHandOnly()
    {
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/Reach.anim");
        if(clip==null) throw new Exception("Missing Reach clip");
        int removed=0;
        foreach(var binding in AnimationUtility.GetCurveBindings(clip))
            if(binding.path=="LeftHand" || binding.path.StartsWith("LeftHand/",StringComparison.Ordinal))
            { AnimationUtility.SetEditorCurve(clip,binding,null); removed++; }
        EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
        return new {removedLeftHandCurves=removed,remainingCurves=AnimationUtility.GetCurveBindings(clip).Length,clip.length};
    }
    static Quaternion NeutralReachRotation(Animator animator,HumanBodyBones handBone,HumanBodyBones forearmBone,Vector3 up)
    {
        var hand=animator.GetBoneTransform(handBone);var forearm=animator.GetBoneTransform(forearmBone);
        return Quaternion.Inverse(Quaternion.LookRotation(hand.position-forearm.position,up))*hand.rotation;
    }
    // Correct motion rotations/contact without changing authored grips, attachments or effect timing.
    public static object RetargetItemMotionRotations()
    {
        var rig=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponentInChildren<Animator>();
        var left=Quaternion.AngleAxis(-25f,Vector3.right)*NeutralReachRotation(rig,HumanBodyBones.LeftHand,HumanBodyBones.LeftLowerArm,rig.transform.up);
        var result=new System.Collections.Generic.List<object>();
        foreach(var name in new[]{"Drink","Fire","Reload"})
        {
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+name+".anim");
            var grip=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+(name=="Drink"?"Grip":"GunGrip")+".anim");
            float corrected=RetargetRotation(clip,"RightHand",ReadRotation(grip,"RightHand",0f));
            if(name=="Drink") AlignDrinkContact(clip,ReadRotation(grip,"RightHand",0f));
            if(name=="Reload") RetargetRotation(clip,"LeftHand",left);
            clip.EnsureQuaternionContinuity();EditorUtility.SetDirty(clip);AssetDatabase.SaveAssetIfDirty(clip);
            result.Add(new{name,correctedDegrees=corrected});
        }
        return result;
    }
    static void AlignDrinkContact(AnimationClip clip,Quaternion grip)
    {
        // The corrected flask attachment needs a closer, lower hand and a gentler tilt.
        // Keep the existing action/effect times and the first/last holding poses.
        var binding=EditorCurveBinding.FloatCurve("RightHand",typeof(Transform),"m_LocalRotation.x");
        var times=AnimationUtility.GetEditorCurve(clip,binding).keys.Select(k=>k.time).ToArray();
        var rotations=times.Select(t=>Quaternion.AngleAxis(Mathf.Abs(t-.9f)<.001f?-30f:
            Mathf.Abs(t-.65f)<.001f || Mathf.Abs(t-1.25f)<.001f?-15f:0f,Vector3.right)*grip).ToArray();
        for(int i=0;i<4;i++)
        {
            binding.propertyName="m_LocalRotation."+"xyzw"[i];var curve=AnimationUtility.GetEditorCurve(clip,binding);var keys=curve.keys;
            for(int k=0;k<keys.Length;k++){var key=keys[k];key.value=rotations[k][i];keys[k]=key;}
            curve.keys=keys;AnimationUtility.SetEditorCurve(clip,binding,curve);
        }
        foreach(var axis in new[]{'y','z'})
        {
            binding.propertyName="m_LocalPosition."+axis;var curve=AnimationUtility.GetEditorCurve(clip,binding);var keys=curve.keys;
            for(int k=0;k<keys.Length;k++)
            {
                var key=keys[k];
                if(Mathf.Abs(key.time-.9f)<.001f) key.value=axis=='y'?-.18f:.10f;
                else if(Mathf.Abs(key.time-.65f)<.001f || Mathf.Abs(key.time-1.25f)<.001f) key.value=axis=='y'?-.16f:.13f;
                keys[k]=key;
            }
            curve.keys=keys;AnimationUtility.SetEditorCurve(clip,binding,curve);
        }
    }
    static Quaternion ReadRotation(AnimationClip clip,string path,float time)
    {
        var value=new Quaternion();
        for(int i=0;i<4;i++)
        {
            var curve=AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[i]));
            if(curve==null) throw new Exception("Missing quaternion curve: "+clip.name+"/"+path);
            value[i]=curve.Evaluate(time);
        }
        return value.normalized;
    }
    static float RetargetRotation(AnimationClip clip,string path,Quaternion target)
    {
        var source=ReadRotation(clip,path,0f);float difference=Quaternion.Angle(source,target);
        if(difference<.01f) return 0f;
        var offset=Quaternion.Inverse(source)*target;
        var bindings=Enumerable.Range(0,4).Select(i=>EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[i])).ToArray();
        var curves=bindings.Select(b=>AnimationUtility.GetEditorCurve(clip,b)).ToArray();
        var keys=curves.Select(c=>c.keys).ToArray();
        for(int i=0;i<4;i++)
            if(keys[i].Length!=keys[0].Length || keys[i].Where((key,k)=>key.time!=keys[0][k].time).Any())
                throw new Exception("Quaternion channels need matching key times: "+clip.name+"/"+path);
        for(int k=0;k<keys[0].Length;k++)
        {
            var value=new Quaternion(keys[0][k].value,keys[1][k].value,keys[2][k].value,keys[3][k].value)*offset;
            var incoming=new Quaternion(keys[0][k].inTangent,keys[1][k].inTangent,keys[2][k].inTangent,keys[3][k].inTangent)*offset;
            var outgoing=new Quaternion(keys[0][k].outTangent,keys[1][k].outTangent,keys[2][k].outTangent,keys[3][k].outTangent)*offset;
            for(int i=0;i<4;i++)
            {
                var key=keys[i][k];key.value=value[i];key.inTangent=incoming[i];key.outTangent=outgoing[i];keys[i][k]=key;
            }
        }
        for(int i=0;i<4;i++){curves[i].keys=keys[i];AnimationUtility.SetEditorCurve(clip,bindings[i],curves[i]);}
        return difference;
    }
    static Vector3 Tilt(float degrees) => (Quaternion.Euler(degrees,0,0)*Quaternion.Euler(RE)).eulerAngles;
    static void Rotations(AnimationClip clip,string path,float[] times,Vector3[] euler)
    {
        var rotations=euler.Select(Quaternion.Euler).ToArray();
        for(int axis=0;axis<4;axis++)
        {
            int a=axis;var curve=new AnimationCurve(times.Select((t,i)=>new Keyframe(t,rotations[i][a])).ToArray());
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[axis]),curve);
        }
    }
    static void Curves(AnimationClip clip,string path,string property,float[] times,Vector3[] values,bool unused)
    {
        for(int axis=0;axis<3;axis++)
        {
            int a=axis;var curve=new AnimationCurve(times.Select((t,i)=>new Keyframe(t,values[i][a])).ToArray());
            AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),property+"."+"xyz"[axis]),curve);
        }
    }
}
