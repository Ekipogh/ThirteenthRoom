#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class HandAnimationChecks
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Set(object owner,string name,object value) => owner.GetType().GetField(name,Private).SetValue(owner,value);
    static void Call(object owner,string name,params object[] args) => owner.GetType().GetMethod(name,Private).Invoke(owner,args);
    static void Check(bool value,string message) {if(!value) throw new Exception(message);}
    static ItemDefinition Load(string name) => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/SOInstances/ItemDefinitions/"+name+".asset");
    sealed class Fixture : IDisposable
    {
        readonly UnityEngine.EventSystems.EventSystem[] originalEvents = UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        public readonly GameObject Root=new GameObject("Hands fixture");
        public readonly GameManager Manager;
        public readonly PlayerItemController Items;
        public readonly PlayerController Player;
        public readonly PlayerHandController Hands;
        public readonly PlayerInteractor Interactor;
        public readonly ItemDefinition Potion=Load("PotionDefenition"),Gun=Load("GunDefiniton");
        public Fixture()
        {
            var manager=new GameObject("Manager");manager.transform.SetParent(Root.transform);
            Manager=manager.AddComponent<GameManager>();Manager.enabled=false; Manager.currentState = GameState.Playing;
            var p=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"),new Vector3(36000,0,36000),Quaternion.identity,Root.transform);
            Player=p.GetComponent<PlayerController>();p.GetComponent<PlayerWakeUpController>().enabled=false;Player.SetStartupLocked(false);Player.enabled=false;Player.PlayerCamera.enabled=false;
            Interactor=p.GetComponent<PlayerInteractor>();Interactor.enabled=false;
            p.GetComponent<UnityEngine.InputSystem.PlayerInput>().enabled=false;
            p.GetComponent<InventoryUI>().enabled=false;
            Items=p.GetComponent<PlayerItemController>();Hands=p.GetComponent<PlayerHandController>();
            foreach(var audio in p.GetComponentsInChildren<AudioSource>(true)) audio.Stop();
            Cursor.lockState=CursorLockMode.None;
        }
        public void Ready()
        {
            Set(Items,"_manager",Manager);Set(Player,"_stamina",0f);
            Items.Inventory.AddItem(Potion);Items.Inventory.AddItem(Gun);Items.Inventory.AddItems(Gun.Ammunition,12);
            Items.Slots.Assign(0,new InventoryEntry(Potion));Items.Slots.Assign(1,new InventoryEntry(Gun));
        }
        public void Dispose() {
            foreach(var events in UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if(!originalEvents.Contains(events) && !events.transform.IsChildOf(Root.transform)) UnityEngine.Object.DestroyImmediate(events.gameObject);
            Time.timeScale=1f;Items.SetInventoryOpen(false);UnityEngine.Object.DestroyImmediate(Root);}
    }
    public static IEnumerator DrinkingAndFinalFlask()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();yield return null;
            Check(f.Hands.HeldVisual!=null,"Selected potion is visible in hand");
            Check(f.Items.TryUseSelected(),"Drink starts");
            Check(!f.Items.TryUseSelected() && !f.Items.TryReload(),"Overlapping actions are rejected");
            yield return new WaitForSeconds(.4f);
            Check(f.Player.Stamina==0 && f.Items.Inventory.Quantity(f.Potion)==1,"No effect before drinking contact");
            yield return new WaitForSeconds(.6f);
            Check(f.Player.Stamina==50 && f.Items.Inventory.Quantity(f.Potion)==0,"Contact applies exactly one restoration and consumes one");
            Check(f.Items.Slots.Selected==null && f.Hands.HeldVisual!=null && f.Hands.HeldVisual.activeSelf,"Final consumed flask remains through the animation");
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Thirdparty/PolygonHorrorMansion/Prefabs/Props/SM_Prop_Exorcist_Bottle_01.prefab");
            Check(f.Hands.HeldVisual.GetComponentsInChildren<MeshFilter>(true).Length==1 &&
                f.Hands.HeldVisual.GetComponent<MeshFilter>().sharedMesh==source.GetComponent<MeshFilter>().sharedMesh &&
                f.Hands.HeldVisual.transform.Find("Cork")==null,"Drinking keeps one intact flask model without uncorking");
            yield return new WaitForSeconds(.85f);
            Check(!f.Hands.IsBusy && f.Hands.HeldVisual==null && f.Player.Stamina==50,"Animation finishes without duplicated effects or a stale flask");
        }
    }
    public static IEnumerator CancellationAndCommittedEffects()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();f.Items.Inventory.AddItem(f.Potion);
            Check(f.Items.TryUseSelected(),"First drink starts");
            yield return new WaitForSeconds(.2f);f.Items.Slots.Select(1);
            yield return new WaitForSeconds(1f);
            Check(f.Player.Stamina==0 && f.Items.Inventory.Quantity(f.Potion)==2,"Switch cancels before contact");
            f.Items.Slots.Select(0);Check(f.Items.TryUseSelected(),"Second drink starts");
            yield return new WaitForSeconds(1f);f.Items.Slots.Select(1);
            Check(f.Player.Stamina==50 && f.Items.Inventory.Quantity(f.Potion)==1,"Switch after contact retains committed effect");
            f.Items.Slots.Select(0);Check(f.Items.TryUseSelected(),"Third drink starts");f.Items.SetInventoryOpen(true);
            yield return new WaitForSeconds(1f);
            Check(f.Player.Stamina==50 && f.Items.Inventory.Quantity(f.Potion)==1 && !f.Hands.IsBusy,"Inventory cancels without delayed effect");
        }
    }
    public static IEnumerator ReloadTimingAndRevalidation()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();f.Items.Slots.Select(1);
            Check(f.Items.TryReload() && !f.Items.TryUseSelected(),"Reload starts and blocks firing");
            yield return new WaitForSeconds(.4f);
            Check(f.Items.Inventory.LoadedRounds(f.Gun)==0 && f.Items.Inventory.Quantity(f.Gun.Ammunition)==12,"Reload waits for insertion");
            f.Items.Inventory.RemoveItems(f.Gun.Ammunition,10);
            yield return new WaitForSeconds(.85f);
            Check(f.Items.Inventory.LoadedRounds(f.Gun)==2 && f.Items.Inventory.Quantity(f.Gun.Ammunition)==0,"Contact revalidates reserve and supports partial loading");
            var animator=f.Player.GetComponentInChildren<Animator>();
            foreach(var bone in new[]{HumanBodyBones.LeftHand,HumanBodyBones.RightHand})
            {
                var point=f.Player.PlayerCamera.WorldToViewportPoint(animator.GetBoneTransform(bone).position);
                Check(point.z>0 && point.x>0 && point.x<1 && point.y>0 && point.y<1,"Reload hand remains visible: "+bone+" "+point);
            }
            yield return new WaitForSeconds(.7f);
            Check(f.Items.TryUseSelected() && f.Items.Inventory.LoadedRounds(f.Gun)==1,"Fire is immediate and consumes one loaded round");
            Check(!f.Items.TryUseSelected(),"Repeated firing respects existing cooldown");
        }
    }
    public static IEnumerator PauseDisableAndFailedUse()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();Set(f.Player,"_stamina",100f);
            Check(!f.Items.TryUseSelected() && !f.Hands.IsBusy,"Full stamina does not animate or consume");
            Set(f.Player,"_stamina",0f);Check(f.Items.TryUseSelected(),"Drink starts before pause");
            f.Manager.currentState=GameState.Paused;yield return null;f.Manager.currentState=GameState.Playing;
            yield return new WaitForSeconds(1f);
            Check(f.Player.Stamina==0 && f.Items.Inventory.Quantity(f.Potion)==1,"Paused action never commits after resume");
            Check(f.Items.TryUseSelected(),"Drink starts before disable");f.Items.enabled=false;
            yield return new WaitForSeconds(1f);f.Items.enabled=true;
            Check(f.Player.Stamina==0 && !f.Hands.IsBusy,"Disable clears pending callback");
            Check(f.Items.TryUseSelected(),"Drink starts before resource revalidation");Set(f.Player,"_stamina",100f);
            yield return new WaitForSeconds(1.8f);
            Check(f.Items.Inventory.Quantity(f.Potion)==1,"Stamina becoming full before contact preserves potion");
        }
    }
    public static IEnumerator WorldInteractionLifecycle()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();yield return null;
            var camera=f.Player.PlayerCamera.transform;
            Set(f.Interactor,"headTransform",camera);
            var prompt=new GameObject("Prompt").AddComponent<TMPro.TextMeshProUGUI>();prompt.transform.SetParent(f.Root.transform);
            Set(f.Interactor,"interactionPrompt",prompt);
            var target=GameObject.CreatePrimitive(PrimitiveType.Cube);target.transform.SetParent(f.Root.transform);
            target.transform.position=camera.position+camera.forward*1.5f;
            var lab=target.AddComponent<LabDeskInteractable>();Set(lab,"berryDef",Load("FruitDefenition"));Set(lab,"potionDef",f.Potion);Set(lab,"_interactionTime",.15f);
            f.Items.Inventory.AddItem(Load("FruitDefenition"));Physics.SyncTransforms();
            Set(f.Interactor,"_isInteractPressed",true);Call(f.Interactor,"PerformPressedInteraction");
            Check(f.Hands.IsBusy && lab.IsHoldActive(f.Interactor),"Validated ray starts the hold and hands");
            Check(!f.Items.TryUseSelected(),"Hold blocks item use");
            float until=Time.time+.35f;
            while(Time.time<until) {Call(f.Interactor,"UpdateHeldInteraction");yield return null;}
            Check(!lab.IsHoldActive(f.Interactor) && f.Items.Inventory.Quantity(f.Potion)==2,"Lab hold completes once");
            Check(f.Hands.CurrentAction!=PlayerHandController.HandAction.HoldLoop,"Completion exits work loop while E remains held");
            Call(f.Interactor,"EndHeldInteraction");yield return new WaitForSeconds(.35f);
            Check(f.Hands.HeldVisual!=null && f.Hands.HeldVisual.activeSelf,"Held item restores after working");
            f.Items.Inventory.AddItem(Load("FruitDefenition"));Set(lab,"_interactionTime",5f);
            Set(f.Interactor,"_isInteractPressed",true);Call(f.Interactor,"PerformPressedInteraction");
            yield return new WaitForSeconds(.3f);
            target.transform.position+=camera.right*20;Physics.SyncTransforms();Call(f.Interactor,"CheckForInteractables");Call(f.Interactor,"UpdateHeldInteraction");
            Check(!lab.IsHoldActive(f.Interactor),"Losing target cancels actual hold");
            yield return new WaitForSeconds(.35f);
            UnityEngine.Object.DestroyImmediate(lab);
            target.transform.position=camera.position+camera.forward*1.5f;
            var pickup=target.AddComponent<ItemPickup>();Set(pickup,"itemDefinition",f.Gun);Physics.SyncTransforms();
            Call(f.Interactor,"PerformPressedInteraction");
            Check(f.Items.Inventory.Quantity(f.Gun)==2 && f.Hands.CurrentAction==PlayerHandController.HandAction.Press,"Actual pickup plays a press gesture");
        }
    }
    public static IEnumerator RejectedWorldInteractions()
    {
        using (var f = new Fixture())
        {
            yield return null; f.Ready(); yield return null;
            var camera = f.Player.PlayerCamera.transform;
            Set(f.Interactor, "headTransform", camera);
            var prompt = new GameObject("Prompt").AddComponent<TMPro.TextMeshProUGUI>();
            prompt.transform.SetParent(f.Root.transform);
            Set(f.Interactor, "interactionPrompt", prompt);
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.SetParent(f.Root.transform);
            target.transform.position = camera.position + camera.forward * 1.5f;
            Physics.SyncTransforms();
            void Press() { Set(f.Interactor, "_isInteractPressed", true); Call(f.Interactor, "PerformPressedInteraction"); }
            void Rejected(string message)
            {
                Check(!f.Hands.IsBusy && f.Hands.HeldVisual != null && f.Hands.HeldVisual.activeSelf, message);
                Call(f.Interactor, "EndHeldInteraction");
                Check(!f.Hands.IsBusy, "Rejected hold has no end gesture");
            }

            var clock = target.AddComponent<ClockInteractable>();
            var mechanism = target.GetComponent<Clock>(); mechanism.enabled = false;
            Set(mechanism, "tickingSound", target.AddComponent<AudioSource>());
            Set(clock, "_clock", mechanism);
            Press(); Rejected("Working clock leaves hands idle");
            Call(clock, "BreakClock"); Press();
            Check(f.Hands.CurrentAction == PlayerHandController.HandAction.Press && !mechanism.IsBroken, "Broken clock repairs and animates");
            f.Hands.Cancel(); UnityEngine.Object.DestroyImmediate(clock); UnityEngine.Object.DestroyImmediate(mechanism);

            var plant = target.AddComponent<PlantInteractable>();
            var fruit = new GameObject("Fruit"); fruit.transform.SetParent(target.transform);
            Set(plant, "fruitTransform", fruit); Set(plant, "fruitItemDefinition", Load("FruitDefenition"));
            var berries = f.Items.Inventory.Quantity(Load("FruitDefenition"));
            Press(); Rejected("Growing plant leaves hands idle");
            Check(f.Items.Inventory.Quantity(Load("FruitDefenition")) == berries, "Growing plant gives no fruit");
            Call(plant, "FinishGrowing"); Press();
            Check(f.Hands.CurrentAction == PlayerHandController.HandAction.Press && f.Items.Inventory.Quantity(Load("FruitDefenition")) == berries + 1, "Ripe plant harvests and animates");
            f.Hands.Cancel(); UnityEngine.Object.DestroyImmediate(plant);
            f.Items.Inventory.RemoveItem(Load("FruitDefenition"));

            var lab = target.AddComponent<LabDeskInteractable>();
            Set(lab, "berryDef", Load("FruitDefenition")); Set(lab, "potionDef", f.Potion);
            Press(); Rejected("Lab without berries has no hold gesture");
            Check(!lab.IsHoldActive(f.Interactor), "Rejected lab hold does not begin work");
            UnityEngine.Object.DestroyImmediate(lab);

            var ritual = target.AddComponent<RitualInteractable>();
            Set(ritual, "_isActive", true); Press(); Rejected("Completed ritual has no hold gesture");
            Set(ritual, "_isActive", false); Set(ritual, "ritualAudioSource", null); Press();
            Check(ritual.IsHoldActive(f.Interactor) && f.Hands.IsBusy, "Available ritual works without audio");
            ritual.HoldInteract(f.Interactor, 10f); Call(f.Interactor, "UpdateHeldInteraction");
            Check(ritual.IsComplete && !ritual.IsHoldActive(f.Interactor) &&
                f.Hands.CurrentAction == PlayerHandController.HandAction.HoldEnd, "Ritual completion ends the hold gesture");
            Call(ritual, "DeactivateRitual"); Call(f.Interactor, "UpdateHeldInteraction");
            Check((float)typeof(RitualInteractable).GetField("currentInteractionTime", Private).GetValue(ritual) == 0f,
                "Completed hold cannot restart ritual work without another press");
            Call(f.Interactor, "EndHeldInteraction"); f.Hands.Cancel();
            Check(!ritual.IsHoldActive(f.Interactor), "Release clears ritual hold state");
            UnityEngine.Object.DestroyImmediate(ritual);

            // An opened safe's physical hull must not block picking up its contents.
            var safeRoot = new GameObject("Open safe"); safeRoot.transform.SetParent(f.Root.transform);
            safeRoot.AddComponent<BoxCollider>().enabled = false;
            var safe = safeRoot.AddComponent<SafeInteractable>(); safe.enabled = false;
            var hull = GameObject.CreatePrimitive(PrimitiveType.Cube); hull.transform.SetParent(safeRoot.transform);
            hull.transform.position = camera.position + camera.forward * .7f;
            hull.transform.localScale = Vector3.one * .2f; hull.layer = 2;
            target.transform.SetParent(safeRoot.transform, true);
            Set(f.Interactor, "interactableLayerMask", (LayerMask)~(1 << 2));
            Physics.SyncTransforms();
            var pickup = target.AddComponent<ItemPickup>(); Set(pickup, "itemDefinition", f.Gun);
            var animation = target.AddComponent<InteractionHandAnimation>();
            animation.Press = new AnimationClip(); var clip = animation.Press;
            f.Hands.TryWorldInteraction(null, false);
            Press(); Check(f.Items.Inventory.Quantity(f.Gun) == 1, "Busy hands block pickup effects");
            f.Hands.Cancel(); Press();
            Check(f.Items.Inventory.Quantity(f.Gun) == 2 && f.Hands.CurrentAction == PlayerHandController.HandAction.Press,
                "Pickup from an open safe commits once and animates");
            Check((AnimationClip)typeof(PlayerHandController).GetField("_clip", Private).GetValue(f.Hands) == clip,
                "Destroyed pickup retains its animation override");
            UnityEngine.Object.DestroyImmediate(clip);
        }
    }

    public static IEnumerator HUDAndRig()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();
            var ui=f.Player.GetComponent<InventoryUI>();ui.enabled=true;
            yield return new WaitForSeconds(.5f);
            Check(ui.CanvasRect.Find("SelectedItem")==null,"Selected-item HUD card is removed");
            f.Items.SetInventoryOpen(true);yield return null;
            Check(ui.InventoryPanel.Find("ActiveSlot9")!=null && ui.IsOpen,"Inventory shortcut assignments remain available");
            f.Items.SetInventoryOpen(false);yield return new WaitForSeconds(.3f);
            // Authored grips can put the wrist below the screen while the held item remains visible.
            var planes=GeometryUtility.CalculateFrustumPlanes(f.Player.PlayerCamera);
            Check(f.Hands.HeldVisual!=null && f.Hands.HeldVisual.GetComponentsInChildren<Renderer>().Any(r=>
                r.enabled && r.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(planes,r.bounds)),
                "Selected held item is visible in the first-person view");
            Check(f.Hands.HeldVisual.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),"Held visuals cannot obstruct targeting");
            foreach(var guid in AssetDatabase.FindAssets("t:ItemDefinition",new[]{"Assets/SOInstances/ItemDefinitions"}))
                Check(AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)).HandPresentation?.HeldPrefab!=null,"Every current item has a held visual");
        }
    }
    static void CheckWrists(Fixture f,bool includeLeft=true)
    {
        var rig=f.Player.GetComponentInChildren<Animator>();
        var reference=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponentInChildren<Animator>();
        foreach(bool right in new[]{true,false})
        {
            if(!right && !includeLeft) continue;
            var handBone=right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand;
            var armBone=right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm;
            var hand=rig.GetBoneTransform(handBone);var arm=rig.GetBoneTransform(armBone);
            var bindHand=reference.GetBoneTransform(handBone);var bindArm=reference.GetBoneTransform(armBone);
            var fingerAxis=bindHand.InverseTransformDirection((bindHand.position-bindArm.position).normalized);
            float bend=Vector3.Angle(hand.TransformDirection(fingerAxis),hand.position-arm.position);
            Check(bend<=31f,"Interaction wrist follows forearm instead of hanging down: "+handBone+" bend="+bend);
        }
    }
    static Quaternion ClipRotation(AnimationClip clip,string path,float time)
    {
        var q=new Quaternion();
        for(int i=0;i<4;i++)
            q[i]=AnimationUtility.GetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),"m_LocalRotation."+"xyzw"[i])).Evaluate(time);
        return q.normalized;
    }
    static void CheckItemWrist(Fixture f,bool right,float maximum)
    {
        var rig=f.Player.GetComponentInChildren<Animator>();
        var reference=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponentInChildren<Animator>();
        var handBone=right?HumanBodyBones.RightHand:HumanBodyBones.LeftHand;var armBone=right?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm;
        var hand=rig.GetBoneTransform(handBone);var arm=rig.GetBoneTransform(armBone);var bindHand=reference.GetBoneTransform(handBone);var bindArm=reference.GetBoneTransform(armBone);
        var axis=bindHand.InverseTransformDirection((bindHand.position-bindArm.position).normalized);
        float bend=Vector3.Angle(hand.TransformDirection(axis),hand.position-arm.position);
        Check(bend<maximum,"Item motion avoids a folded wrist: "+handBone+" bend="+bend);
    }
    public static IEnumerator ItemMotionWristOrientation()
    {
        using(var f=new Fixture())
        {
            yield return null;f.Ready();yield return new WaitForSeconds(.3f);
            foreach(var pair in new[]{new{clip=f.Potion.HandPresentation.Use,grip=f.Potion.HandPresentation.Grip},
                new{clip=f.Gun.HandPresentation.Use,grip=f.Gun.HandPresentation.Grip},new{clip=f.Gun.HandPresentation.Reload,grip=f.Gun.HandPresentation.Grip}})
            {
                var grip=ClipRotation(pair.grip,"RightHand",0f);
                Check(Quaternion.Angle(grip,ClipRotation(pair.clip,"RightHand",0f))<.1f,"Motion starts in the authored grip: "+pair.clip.name);
                Check(Quaternion.Angle(grip,ClipRotation(pair.clip,"RightHand",pair.clip.length))<.1f,"Motion returns to the authored grip: "+pair.clip.name);
            }
            Check(f.Items.TryUseSelected(),"Drink starts from corrected grip");
            yield return new WaitForSeconds(.95f);CheckItemWrist(f,true,65f);
            // Opening of this authored flask, in its mesh's local coordinates.
            var camera=f.Player.PlayerCamera.transform;var bottle=f.Hands.HeldVisual.transform;
            var mouth=bottle.TransformPoint(new Vector3(0,.172f,0));
            Check(Vector3.Distance(mouth,camera.position-camera.up*.23f+camera.forward*.1f)<.4f,"Flask opening reaches the mouth at drinking contact");
            Check(Vector3.Dot(bottle.up,-camera.forward)>.35f,"Flask opening tilts toward the face");
            yield return new WaitForSeconds(.85f);f.Items.Slots.Select(1);yield return new WaitForSeconds(.3f);
            Check(f.Items.TryReload(),"Reload starts from corrected gun grip");
            yield return new WaitForSeconds(1.15f);CheckItemWrist(f,true,65f);CheckItemWrist(f,false,55f);
            yield return new WaitForSeconds(.75f);
            Check(f.Items.TryUseSelected(),"Fire starts from corrected gun grip");
            yield return new WaitForSeconds(.07f);CheckItemWrist(f,true,65f);
        }
    }
    public static IEnumerator InteractionWristOrientation()
    {
        using(var f=new Fixture())
        {
            yield return null;
            Set(f.Items,"_manager",f.Manager);
            // First action after spawning is an interaction, before any item grip can calibrate the wrists.
            Check(f.Hands.TryWorldInteraction(null,false),"Cold press starts");
            yield return new WaitForSeconds(.23f);CheckWrists(f,false);
            Check((float)typeof(PlayerHandController).GetField("_leftWeight",Private).GetValue(f.Hands)==0f,"Press leaves left-hand IK disabled");
            Check(AnimationUtility.GetCurveBindings(f.Hands.Press).All(b=>b.path!="LeftHand" && !b.path.StartsWith("LeftHand/")),"Reach has no left-hand animation tracks");
            yield return new WaitForSeconds(.35f);
            Check(f.Hands.TryWorldInteraction(null,true),"Cold hold starts");
            yield return new WaitForSeconds(.45f);CheckWrists(f);
            Check((float)typeof(PlayerHandController).GetField("_leftWeight",Private).GetValue(f.Hands)>0f,"Hold still animates both hands");
            // Exercise a different camera pitch while the work loop is active.
            var head=f.Player.HeadJoint;var rotation=head.localRotation;head.localRotation=Quaternion.Euler(-35f,0,0);
            yield return new WaitForSeconds(.2f);CheckWrists(f);head.localRotation=rotation;
            f.Hands.EndWorldHold();yield return new WaitForSeconds(.4f);
            f.Ready();f.Items.Slots.Select(1);yield return new WaitForSeconds(.3f);
            Check(f.Hands.TryWorldInteraction(null,true),"Hold after gun grip starts");
            yield return new WaitForSeconds(.45f);CheckWrists(f);
            f.Hands.EndWorldHold();yield return new WaitForSeconds(.45f);
            Check(f.Hands.HeldVisual!=null && f.Hands.HeldVisual.activeSelf && !f.Hands.IsBusy,"Gun grip restores after neutral interaction wrists");
        }
    }
}
#endif
