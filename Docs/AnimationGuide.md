# Creating and editing animations in ThirteenthRoom

For Unity 6.3, project version `6000.3.28f1`.

Start with **Preview the hands on the actual character** below. The project's hand clips animate targets that a script uses to pose the arms. Selecting `Reach.anim` and playing its Inspector preview does **not** run that script, so the preview character can remain in a T-pose even when the clip works in the game.

## 1. Understand the screenshot

![Reach selected in the Animation window and Inspector](Images/AnimationGuide/editor-screenshot.png)

The three views have different jobs:

| View | What it shows |
| --- | --- |
| **Animation**, at the bottom | The selected clip's tracks and keyframes. This is where you edit a clip. |
| **Inspector preview**, at the right | A standalone preview. Useful for compatible skeletal animations, but it does not run our hand controller. |
| **Game**, in the middle | The scene camera's output. Selecting an animation asset does not make this camera preview that animation. |

Your `LeftHand : Position`, `LeftHand : Rotation`, `RightHand : Position`, and `RightHand : Rotation` tracks refer to target objects, not the character's actual `Hand_L` and `Hand_R` bones. Changing the Inspector's preview model cannot supply the missing hand controller and IK pass.

The runtime flow is:

**Hand clip → target positions and rotations → PlayerHandController → humanoid IK → character arms.**

IK means inverse kinematics: you supply the desired hand pose, and Unity positions the arm joints to reach it.

## 2. Preview the hands on the actual character

This is the currently supported way to see the complete result, including wrists, fingers, held models, and item effects. There is no dedicated Edit Mode hand-preview window or arbitrary-time model scrubber in this project yet.

### Set up the views

1. Open `GameScene`.
2. Keep **Game** and **Scene** visible together. Drag the Scene tab to another dock area to split them.
3. If entering Play Mode maximizes Game, change the Game window's **Play Maximized** setting to **Play Focused** or **Play Unfocused**, as appropriate.
4. Enter Play Mode with the top-centre **Play** button.
5. In Hierarchy, select the live **Player**, then its character child, normally `SM_Chr_Chick_01`.
6. Put the mouse over **Scene** and press **F** to frame the selected character. Orbit to the side and zoom in on the forearms and wrists.
7. Click back inside **Game** before trying gameplay controls.

### Trigger the animation

| Animation | How to see it |
| --- | --- |
| Press / Reach | Aim at a usable switch, door, or pickup and press **E**. |
| Hold start, work loop, hold end | Aim at a held interaction, such as the piano, and hold **E**. Release E to see the ending. Brewing also needs berries. |
| Grip | Assign an item in the inventory, close it, then select that shortcut with **1–9** or the mouse wheel. |
| Drink | Select a potion while stamina is below full, then press **left mouse**. |
| Fire | Select a loaded gun and press **left mouse**. |
| Reload | Select a gun with space in its magazine and reserve ammunition, then press **R**. |

For a longer pose to inspect, begin with a held interaction. A half-second Reach is harder to catch.

### Freeze and inspect a pose

1. While the animation is running, use Unity's top-centre **Pause** button. For holds, keep E pressed until you pause.
2. Inspect the frozen pose in Scene view. Orbit around it without moving the player camera.
3. Check both the side view and Game view: a pose can look acceptable from the camera while the wrist is bent badly from the side.
4. The adjacent **Step** button advances a frame. If E has been released, advancing gameplay may end a held interaction.
5. Unpause to continue, or stop Play Mode before editing scene/prefab assignments.

Pause freezes an existing pose; it does not provide backwards timeline scrubbing. Releasing E, switching items, or opening inventory can change/cancel the action when gameplay resumes.

![Side view showing the wrists during a held interaction](Images/AnimationGuide/interaction-side.png)

### Check the whole motion

Watch the start, middle, and return, rather than only the strongest pose. Check the first interaction after entering Play Mode, an interaction after holding a gun, looking up/down, and moving during an action. Confirm that the held item lowers and returns, and that the hands do not cover the crosshair.

## 3. Find the clip and its assignment

The current clips are under `Assets/PlayerHands`.

| Clip | Purpose | Where assigned |
| --- | --- | --- |
| `Reach.anim` | Short press interaction | Player → Player Hand Controller → **Press** |
| `WorkStart.anim` | Begin holding | Player Hand Controller → **Hold Start** |
| `WorkLoop.anim` | Repeating work gesture | Player Hand Controller → **Hold Loop** |
| `WorkEnd.anim` | Finish holding | Player Hand Controller → **Hold End** |
| `Grip.anim`, `GunGrip.anim` | Item holding pose | Item's Hand Presentation profile → **Grip** |
| `Drink.anim`, `Fire.anim` | Item use motion | Hand Presentation profile → **Use** |
| `Reload.anim` | Reload motion | Hand Presentation profile → **Reload** |

The profiles are also in `Assets/PlayerHands`, for example `PotionDefenitionHands.asset` and `GunDefinitonHands.asset`. Item definitions refer to them through **Hand Presentation**.

The custom controller samples a Grip at **time zero only**. Adding movement later in a Grip clip does not create an idle loop. Work Loop repetition is also controlled by the hand controller; checking **Loop Time** on Reach does not turn a press interaction into a hold.

## 4. Make an editable copy of a hand animation

For a new hand gesture, duplicate an existing clip of the same kind. This keeps the required target bindings and a suitable starting wrist orientation.

1. Stop Play Mode.
2. Select `Reach.anim` in Project and duplicate it with **Ctrl+D**.
3. Rename the copy, for example `Reach_Switch.anim`. Keep custom clips in a separate folder if useful.
4. Create an empty scene object called `HandClipAuthoring`. Leave its position and rotation at zero and scale at one.
5. Add two empty children named **exactly** `RightHand` and `LeftHand`. They must be direct children of the authoring root.
6. In Project, create a temporary **Animator Controller**, for example `HandClipAuthoring.controller`.
7. Add an **Animator** to `HandClipAuthoring` and assign that temporary controller. Leave its Avatar unassigned; this root is only a target-editing hierarchy.
8. Open the **Animator** window and drag `Reach_Switch.anim` into this temporary controller's graph.
9. Select `HandClipAuthoring` in Hierarchy, open **Window → Animation → Animation**, and select `Reach_Switch` in the clip dropdown.

The hierarchy is:

```text
HandClipAuthoring       ← select this root in the Animation window
├── RightHand           ← animate this target
└── LeftHand            ← animate this target
```

The temporary controller is **not** the player's locomotion controller. Do not assign it to the player. These two empty targets will move when previewed, but the authoring hierarchy does not contain a working character/IK setup. Use section 2 to inspect the resulting arms on the real model.

Unity's Animation window uses the selected GameObject and its animation clips as the editing context. See [Unity's Animation window guide](https://docs.unity3d.com/6000.3/Documentation/Manual/animeditor-UsingAnimationEditor.html).

## 5. Edit keyframes

Start by changing **position only** on the duplicated Reach. Keep its existing wrist rotation until the movement looks right.

1. In Animation, enable **Preview** and move the playhead to the key you want to change.
2. Enable the red **Record** button.
3. Select the `RightHand` child and change its **local Position** in Inspector, or move it with the Scene gizmo. Lock the Animation window to the authoring root if selecting a child changes its context.
4. Unity records a key at the playhead. Repeat at another time to create another pose.
5. Turn **Record** off when finished. Scrub or play the clip to inspect target movement.

In **Dopesheet**, move keys horizontally to change timing. In **Curves**, adjust the position curves and their tangents to change acceleration/deceleration. If a curve overshoots, use gentler tangents or linear interpolation for that segment. [Unity's recording workflow](https://docs.unity3d.com/6000.3/Documentation/Manual/animeditor-AnimatingAGameObject.html) and [curve guide](https://docs.unity3d.com/6000.3/Documentation/Manual/animeditor-AnimationCurves.html) describe these controls.

### Understand time and coordinates

- At **60 samples per second**, frame 12 is `0.2` seconds and frame 30 is `0.5` seconds. A ruler label such as `0:12` is seconds and frames, not twelve seconds.
- Target **X** means left/right relative to the player camera; **Y** means up/down; **Z** means forward/back.
- Runtime multiplies these positions by the character's scale. Begin with small changes, such as `0.01`, and inspect the model.
- Increasing Z too much makes the arms stretch toward an unreachable target. These shared clips do not automatically place fingertips on a switch's precise world position.
- The Inspector preview-speed slider only changes that preview's playback speed. It does not retime the gameplay action.

### First exercise

In the copied Reach, change the forward-reaching right-hand keys around **0.16 and 0.32 seconds** from Z `0.32` to `0.30`. Leave the first/last positions and rotations unchanged. Assign the copy using section 6 and compare it on the character. You have now made a new animation with a slightly shorter reach.

Keep the first and last poses compatible with the surrounding animations. For a work loop, match its beginning and ending poses so repetition does not jump.

### Wrist rotation

Use the Rotate gizmo or the existing Rotation track, rather than typing arbitrary quaternion components. The two hands are mirrored and do not use identical local axes. An upright item grip is not the correct reference for a forward-reaching interaction.

World interactions currently have a **30-degree Interaction Wrist Limit** on Player Hand Controller. The final model pose can therefore differ from an extreme rotation recorded in the target clip. Keep this protection while learning; judge the result on the actual model, not just the target gizmo.

## 6. Assign your new animation

Do this **outside Play Mode** so the component assignment persists.

**Use it for all press interactions:** open `Assets/Prefabs/Player.prefab`, select its root, and replace **Press** on **Player Hand Controller** with your copied clip. Saving this prefab changes its default. An assignment made only on the scene's Player can instead be a scene override.

**Use it for one kind of object:** open that object's prefab, add **Interaction Hand Animation** to the GameObject containing its interactable script, then assign **Press** or the hold clips. Unassigned fields fall back to the player's defaults.

**Use it for an item:** open its **Hand Presentation** profile and replace **Use**, **Reload**, or **Grip**. If only one item should change, duplicate the profile too and assign the copy to that item definition.

Enter Play Mode, trigger the action, pause, and inspect it using section 2. Stop Play Mode before making the next assignment change.

## 7. Adjust item timing and attachment

These profile settings affect the final result separately from the arm clip:

| Setting | What to edit |
| --- | --- |
| **Held Prefab** | The visual-only model held in the hand. |
| **Attachment Position / Euler / Scale** | How that model sits relative to the wrist socket. Change these if the model floats or is too large; do not distort the arm animation to compensate. |
| **Finger Curl** | The current procedural right-hand grip curl. It is not a full per-finger animation clip. |
| **Use Effect Time** | Potion effect/consumption time, currently `0.9` seconds. Keep it aligned with drinking. |
| **Reload Effect Time** | Ammunition insertion time, currently `1.1` seconds. |
| **Removable Cap Path / Cap Removal Time** | Optional cap child and opening time; the potion uses `Cork` at `0.3` seconds. |

**Gun firing remains immediate.** Its Use Effect Time field does not delay a shot; the Use clip supplies recoil. Extending a clip's duration also does not automatically move potion/reload effect times. Use effect times within the intended clip duration.

A new animation/profile changes presentation. Adding a completely new gameplay effect still requires implementing that effect in the item-use code.

## 8. Ordinary animations and imported character animations

For a simple object such as a door, you can learn the standard workflow directly: select the scene object, open Animation, click **Create**, save a clip, and record its local rotation at two times. Unity supplies the basic animation setup when one is missing. This is appropriate for ordinary Transform animation. [Create a new Animation Clip](https://docs.unity3d.com/6000.3/Documentation/Manual/animeditor-CreatingANewAnimationClip.html).

For full-body humanoid character animation, Blender or another character-animation tool is generally the practical authoring route. Import the animated FBX into Unity, configure its **Rig** as **Humanoid**, and check the Avatar mapping. Preview its skeletal clips in the FBX **Animation** tab. Expand the preview area, choose a compatible model with the Avatar/model selector, then play or drag the preview timeline. [Humanoid import setup](https://docs.unity3d.com/6000.3/Documentation/Manual/ConfiguringtheAvatar.html) and [Animation-tab preview controls](https://docs.unity3d.com/6000.3/Documentation/Manual/class-AnimationClip.html).

Full-body clips belong in an appropriate character Animator setup. Do not put an arbitrary imported skeletal clip into a Hand Presentation profile: the current hand system expects the `RightHand`/`LeftHand` target bindings instead.

## 9. Troubleshooting and saving

| Symptom | What to check |
| --- | --- |
| Inspector model stays in a T-pose | If it is Reach/Work/Drink, use runtime preview. The standalone preview does not run our IK controller. |
| Preview/Record/Add Property is unavailable | Select the authoring root in Hierarchy, ensure its Animator has the temporary controller, and select the clip from that object's Animation dropdown. |
| Keys move but the model does not | The hand-target authoring hierarchy only previews targets. Assign the clip and test the live player. |
| An edit has no effect in gameplay | Check which clip/profile is actually assigned, including any per-object Interaction Hand Animation override. |
| Hands bend downward | Use a neutral interaction clip as the starting point; inspect wrist rotation from the side and keep the wrist limit enabled. |
| Potion does not play | Full stamina rejects use. Check ownership and the selected shortcut too. |
| Reload does not play | Check reserve ammunition and magazine space. |
| Paused pose changes when stepping | Input release or action completion can end an interaction on the next gameplay frame. |
| Camera shows sky instead of the model | Game view shows the scene camera. Frame the model in Scene view, or run the game for the actual player camera. |

Animation assets and ScriptableObject profiles can retain edits made during Play Mode; scene-component changes usually revert. **Author and assign outside Play Mode** to avoid mixing the two kinds of changes. Save the clip assets, and save/apply the intended prefab or scene assignments separately.

Do not run `BuildHands.Build()` from `Tools/BuildPlayerHands.cs` after hand-tuning the generated clips unless you intend to regenerate them: it overwrites their authored defaults and profiles. `FixInteractionRotations()` also overwrites rotation curves on the four standard interaction clips. Keep custom copies separate.

When finished, turn Record/Preview off and remove the temporary authoring scene object/controller if no longer needed. Removing that temporary setup does not remove a separately saved custom clip.
