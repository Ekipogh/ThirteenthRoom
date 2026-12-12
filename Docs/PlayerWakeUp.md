# Player wake-up

Every GameScene run starts in `GameState.Starting`. GameManager generates the mansion, waits one frame for player initialization, then begins PlayerWakeUpController on Player.prefab. Restart uses the same scene-start path. Generation/setup failure leaves controls locked.

## Tuning

On Player.prefab, PlayerWakeUpController exposes Clip (Standup2), Duration (4 seconds), Settle Seconds (0.3 seconds), orbit angles/radii/height, First Person Blend Seconds (1.1 seconds), Reveal Seconds (0.35 seconds), Floor Clearance, Camera Collision Radius/Obstructions, and Head Hide Distance. The current GameScene keeps its authored eight-second Duration override; the component default remains four seconds. Angles are relative to behind the player's final north-door facing, and distances are world metres.

The full clip is sampled over Duration minus Settle Seconds. The camera reveals from black and orbits the animated torso from behind-left to behind, then smoothly approaches the normal first-person camera over the last 1.1 seconds. The StandUp layer fades over the final 0.3 seconds. The collision root stays at its spawn position and faces the starting room's north doorway. Hand IK and procedural finger poses remain inactive through the shared startup gameplay lock.

During the external shot, the existing camera temporarily includes PlayerHead so the whole character is visible. It restores its original mask before entering the head and on completion/cancellation. Camera sphere casts shorten obstructed shots against solid scenery, ignoring the player's own colliders and triggers. Pause freezes both the orbit and transition.

Standup2 imports as Humanoid / Create From This Model, with looping disabled and Root Transform Position Y baked into the pose (original Y). Keep vertical motion baked when replacing/re-exporting the animation; otherwise disabling root motion leaves the hips near the floor. Keep the existing CharacterAvatar on the player Animator.

The StandUp layer contains a dedicated WakeUp state and defaults to weight zero. A runtime override lets the Clip field replace its source motion. Remaining source-animation hand/pose refinements are intentionally deferred.

Pause with Time.timeScale = 0, or set GameState.Paused and restore GameState.Starting on resume. Neither advances the sequence. Completion restores normal camera ownership, HUD, input, and monster activity. The sequence cannot be skipped.

## Checks

WakeUpTests.StartupPauseAndRestart runs the real GameScene and checks action locking, both pause forms, aggression timing, fixed root placement, vertical body rise, external head visibility, completion and camera facing, game over/restart, and overlay cleanup. OrbitTransitionAndObstructions checks the orbit movement, continuous final camera pose, solid/trigger handling, and camera-mask/transform restoration on cancellation. Existing isolated gameplay fixtures explicitly enter Playing to bypass startup.
