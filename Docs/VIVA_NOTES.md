# VIVA NOTES

## Step 0: Foundation

**Q: How do first-person and third-person share one player?**
A: There's one player and one empty object called CameraTarget at eye height. `PlayerLook` rotates it with the mouse. The FP camera sits exactly on it; the TP camera sits behind it. Both look where it looks, so switching only changes which camera is on.

**Q: What is Cinemachine and why use it?**
A: A Unity package for smart cameras. The Cinemachine Brain on the real camera copies whichever Cinemachine Camera is active, and blends smoothly when that changes. It also stops the TP camera going through walls.

**Q: Why CharacterController instead of Rigidbody?**
A: We want exact, game-like movement, not physics pushing us around. CharacterController handles slopes, steps and collisions; we add gravity ourselves.

**Q: Why multiply by Time.deltaTime?**
A: It's the time since the last frame. Multiplying makes movement the same speed at 30 or 144 FPS.

**Q: Why a separate input script?**
A: Only one script knows about keys. Gameplay asks "is Jump pressed?", so adding touch controls for Android doesn't change gameplay code.

**Q: How does jumping work?**
A: `verticalVelocity = Mathf.Sqrt(jumpHeight * -2 * gravity)`, the speed needed to reach that height. Gravity is added every frame to pull us back down.

**Q: How does pause work?**
A: `Time.timeScale = 0` freezes everything that uses deltaTime. We also switch off gameplay controls and show the cursor.

**Q: What does the Editor script do?**
A: `[MenuItem]` adds a menu in Unity. It builds the scene and uses `SerializedObject` to fill Inspector fields, same as dragging them by hand.

**Q: Why is the near clip plane 0.05 on the FP camera?**
A: Objects closer than the near clip plane are cut off. In first person you stand close to desks and screens, so it needs to be small.

**Key methods:** `Awake`, `Start`, `Update`, `LateUpdate`, `CharacterController.Move`, `Mathf.Clamp`, `Vector3.MoveTowards`, `Quaternion.RotateTowards`, `Quaternion.Euler`.

## Step 1: Chapter 1

**Q: How does interaction work?**
A: Every frame a ray (`Physics.Raycast`) goes from the camera centre. If it hits something with an `Interactable` script within 2.2 m, we show "[E] Inspect…". Pressing E calls its `Interact()` method.

**Q: Why an abstract Interactable class?**
A: Evidence, people and computers all react to E differently, but the player script treats them the same. Each subclass overrides `Interact()`. This is inheritance and polymorphism.

**Q: What is a ScriptableObject and why use it for evidence and dialogue?**
A: A data file stored as an asset. Story text lives in the Inspector, not in code, so anyone can edit it, and many objects can share it.

**Q: How do scripts know evidence was collected?**
A: `EvidenceManager` has an event, `EvidenceCollected`. The journal and notifications subscribe to it. This is the observer pattern: the manager doesn't need to know who's listening.

**Q: What's a Singleton here?**
A: `EvidenceManager.Instance`, `DialogueUI.Instance`, etc. There's one per scene, reachable from anywhere without dragging references.

**Q: How is the opening cinematic made?**
A: A coroutine in `ChapterOneDirector`. `yield return` waits (for seconds, for a fade, for dialogue to finish) without freezing the game, so each story step runs in order.

**Q: How does the camera switch to the arrival shot?**
A: Enabling a third Cinemachine camera (`Cam_Arrival`) makes it the live one; disabling it returns to first person, and the Brain blends smoothly.

**Q: How is progress saved?**
A: `JsonUtility.ToJson` turns a `SaveData` object into text, written to `Application.persistentDataPath`, which works on PC and Android.

**Q: How do Mixamo animations work on Rocketbox characters?**
A: Both are imported as **Humanoid** rigs. Unity maps bones to a standard humanoid, so any humanoid animation plays on any humanoid character (retargeting).

**Q: What is a Blend Tree?**
A: It mixes animations using a parameter. Our "Speed" goes from 0 (idle) to 2.5 (walk) to 5 (run), so the walk smoothly becomes a run.

**Q: Why baked lighting and probes?**
A: Baking calculates light and shadows once into textures, so it looks realistic and runs fast (important for Android). Light probes light moving characters; reflection probes give floors and glass correct reflections.

**Key methods:** `Physics.Raycast`, `GetComponentInParent`, `StartCoroutine`, `WaitForSecondsRealtime`, `JsonUtility.ToJson/FromJson`, `Animator.SetFloat`, `ScriptableObject.CreateInstance`, `[MenuItem]`, `SerializedObject`.

## Step 2: Environment assets

**Q: What is PBR and which maps do we use?**
A: Physically Based Rendering: the material describes the real surface and the light does the rest. Base colour (diff), normal map (small bumps), ambient occlusion (dark cracks), smoothness (how shiny).

**Q: Why do the textures not stretch on big floors?**
A: A scaled cube stretches one texture over each face. `BoxUVMapper` gives every face UVs measured in metres, so one tile of marble is always 1.5 m, like the real scan.

**Q: What is an HDRI and why use it?**
A: A 360° photo that stores real light brightness. As the skybox it shows the city through the windows, and Unity also uses it for ambient light and reflections (image-based lighting).

**Q: Why stream the ambience but decompress the click?**
A: Long loops would waste memory if fully loaded, so they stream from disk. Short UI sounds must play instantly, so they are decompressed when the scene loads.

**Q: What is an AssetPostprocessor?**
A: An editor callback that runs when Unity imports a file. We use it to set import settings automatically (normal map, sRGB off, no mipmaps for the sky).

## Step 3: Chapter 2

**Q: How does the Caesar cipher work?**
A: Every letter moves the same number of places in the alphabet (shift 3: A→D, W→Z). To decode, move back 3. In code: `(letter - 'A' - shift + 26) % 26 + 'A'`. The `% 26` wraps Z back to A.

**Q: How do chapters follow each other?**
A: `ChapterSequencer` holds a list of `ChapterDirector`s and runs each one's `Run()` coroutine in order (`yield return chapter.Run()`). Each chapter is its own class that inherits the same base class: inheritance and polymorphism.

**Q: How does a door stay locked until the right moment?**
A: `StoryDoor` subscribes to the `StoryFlags.FlagSet` event. When its flag is set (e.g. `ch1_complete`), it slides the panel open with a coroutine. Observer pattern again.

**Q: How does "show evidence to Ethan" work?**
A: The journal opens in a special mode and returns the chosen clue through a callback (`Action<EvidenceData>`). The director checks its ID: E01 convinces Ethan, anything else doesn't.

**Q: Why is UIFocus a stack?**
A: Menus can open on top of each other (computer → cipher → dialogue). Only the top one (`IsTop`) reacts to keys, so one key press never triggers two menus.

**Q: How do the puzzles talk to the computer?**
A: A computer entry has a `puzzleId`. Opening it raises a static event; the chapter director listens, opens the puzzle, and when solved sets a flag and shows the entry. The computer doesn't need to know any puzzle.

**Key methods:** `event Action<…>`, `yield return` (nested coroutines), `InputField`, `Keyboard.current`, `Transform.localPosition` (door slide), `[DefaultExecutionOrder]`.

## Step 4: Chapter 3

**Q: How does the enemy AI work?**
A: A finite state machine. The enemy is always in one state (Idle, Approach, Attack, Stagger, Retreat, Down), and an `enum` + `switch` in `Update()` decides what it does. Events (seeing the player, getting hit, health 0) move it to another state.

**Q: How does the player know when to block?**
A: Every enemy punch has a wind-up (0.55 s). During it, `EnemyAI.IsWindingUp` is true and the HUD shows "INCOMING". Hitting the enemy during the wind-up interrupts it.

**Q: How do punches hit?**
A: At the moment the fist lands, `Physics.OverlapSphere` checks a small sphere in front of the attacker. Anything with an `IHittable` component gets `ReceiveHit()`.

**Q: Why an interface (IHittable)?**
A: The player and the enemy react to hits differently (block, dodge, stagger), but the puncher treats them the same. An interface is a contract: "I can be hit", without sharing a base class.

**Q: How do block and dodge work?**
A: Block: while held, damage is multiplied by 0.2 if Alex faces the attacker. Dodge: a 0.3 s dash with `CharacterController.Move`; during it, hits are ignored (invulnerability frames).

**Q: How do the health bars update?**
A: `Health` raises a `Changed` event; `CombatHUD` listens and resizes the bar. Observer pattern, no checking every frame.

**Q: How is the camera switched for the fight?**
A: `CameraManager.SetView(ThirdPerson)` turns on the third-person Cinemachine camera; the Brain blends from first person. After the fight it switches back.

**Q: Where do the alarm and punch sounds come from?**
A: They are generated in code: `AudioClip.Create` + `SetData` with a sine/square wave (siren) or filtered noise (punch). No file needed.

**Q: Why can't the flickering lights be baked?**
A: Baked light is stored in textures and can't change while playing. The server-room lights are **Mixed**, so their direct light is real-time and can flicker.

**Q: How do chapters move between scenes?**
A: The sequencer saves, sets `ContinueFromSave`, and calls `SceneManager.LoadScene("ServerRoom")`. The new scene's sequencer reads the save and restores evidence and flags.

**Key methods:** `Physics.OverlapSphere`, `CharacterController.Move`, `Animator.SetTrigger/SetBool`, `SceneManager.LoadScene`, `AudioClip.Create`, `Light.intensity`, `Quaternion.RotateTowards`.

## Step 5: Chapter 4 and situation-based music
- **Adaptive audio**: music follows the game state. Two AudioSources crossfade (one fades out while the other fades in), so there is never a hard cut.
- **Priority layers**: a base mood plus a stack of overlays. The newest overlay wins (a fight beats an alarm); when it ends, the music falls back to the one below. This is the same idea as the UIFocus menu stack.
- **Interface (`IMusicMoodSource`)**: any menu can ask for a mood just by implementing one property. The MusicManager does not need to know the puzzle or computer classes (loose coupling).
- **Observer pattern**: the MusicManager listens to `UIFocus.OwnersChanged` instead of every menu calling it.
- **Unscaled time**: the fade uses `Time.unscaledDeltaTime`, so it still works when the pause menu sets `timeScale = 0`.
- **Streaming audio**: long music files use Load Type = Streaming (read from disk while playing), which keeps memory low on Android.
- **Data-driven scene flow**: each chapter names the scene that follows it (`sceneAfter`), so the order Headquarters -> ServerRoom -> Headquarters is set in data, not hard-coded.
- **Evidence presentation**: the same "show evidence" journal mode from Chapter 2 is reused for Victoria (E09) and Marcus (E08). Reuse instead of new code.

## Step 6: Polish (voices, seated staff, mood, performance)
- **AudioSource + ducking**: `DialogueUI` has a 2D AudioSource (spatialBlend 0) for voice lines. While it plays,
  `MusicManager.Duck` lowers the music (a "ducking" set of owners, volume eased in LateUpdate so fades and ducking don't fight).
- **Data-driven linking**: each voice file is named by a hash (FNV-1a) of speaker + text, so the Editor tool can match clips to
  ScriptableObject dialogue lines automatically. Edit the text and the old clip no longer matches (no wrong audio).
- **Animator reuse**: one seated controller (Mixamo "Typing", Humanoid retargeting) drives several different Rocketbox people.
  `AnimatorRandomStart` calls `animator.Play(state, layer, randomTime)` so they don't move in sync.
- **Local post-processing volumes**: a Volume with a trigger BoxCollider and `isGlobal = false` only affects the camera inside it;
  `blendDistance` fades it in over 1.5 m. This is how rooms get darker without changing the whole game.
- **Baked vs realtime lights**: "Baked" lights cost nothing after Generate Lighting, but before the bake Unity draws them in
  realtime; with soft shadows each point light needs 6 shadow maps (cube map). 38 lights x 6 = 228 maps = lag.
  `PerformanceGuard` checks `light.bakingOutput` at runtime and drops shadows on un-baked lights.
- **Raycasts in Editor tools**: props are placed with `Physics.RaycastAll` down onto desk colliders, so they sit on any desk model.
- **Bones from the avatar**: `HeldProp` uses `Animator.GetBoneTransform(HumanBodyBones.RightHand)` so the same script holds a cup for
  any Humanoid character, and it runs in `LateUpdate` (after the Animator poses the hand) so the cup never lags a frame behind.

## Step 7: Chapter 5 and the ending
- **Coroutines as a story script**: `ChapterFiveDirector.Run` is one long coroutine; each stage `yield return`s another coroutine,
  a `WaitUntil` (e.g. evidence found, puzzle solved) or a timer. Easy to read top to bottom like the story.
- **Timed puzzle**: the countdown is a loop that subtracts `Time.deltaTime`, updates the objective and puzzle title, and stops
  when the puzzle's solved flag is set. Timeout = a story flag, which picks the ending later (branching by data, not by scene).
- **Cinemachine priority**: the cutscene camera is a disabled CinemachineCamera; enabling it makes it the newest live camera, so
  the Brain blends to it (EaseInOut 0.8 s). Disabling it blends back to the player camera.
- **Gunshot ending (Step 7m, replaced the first black-screen cut-away)**: the shot is shown on screen with a pistol, muzzle flash and blood.
- **Three endings**: chosen from flags (purge failed? E13/E14 found?), matching the story's ending table.
- **Save between scenes**: the chapter number is saved to JSON (`Application.persistentDataPath`) before `SceneManager.LoadScene`,
  so Headquarters knows to play the epilogue (chapter 6).

## Step 7c: objective marker
- **World to screen**: `Camera.WorldToScreenPoint` gives the target's pixel position; `z < 0` means it is behind the camera,
  so the point is mirrored. Off-screen points are pushed along the line from the screen centre to the edge, and the arrow is
  rotated with `Atan2`. `RectTransformUtility.ScreenPointToLocalPointInRectangle` converts pixels to canvas units.
- **Data-driven targets**: each objective lists object names; the marker picks the first one that is still to do, so the
  story scripts don't need any extra code to move it.
- **Sampling an animation in the Editor**: `AnimationMode.SampleAnimationClip` poses a character at a clip time without playing,
  so an Editor tool can read a bone position (`Animator.GetBoneTransform(HumanBodyBones.Hips)`) and line the body up with a chair.


## Step 7m: gun ending, camera shots, music
- **Animator IK** (`AimPose.cs`): with "IK Pass" on the controller's base layer, Unity calls `OnAnimatorIK` after the animation is
  evaluated. `SetIKPosition(AvatarIKGoal.RightHand, ...)` pulls the hand toward a point, the weight (0 to 1) blends it in, so Alex
  raises the pistol without a new animation clip. `SetLookAtPosition` turns his head toward Marcus.
- **Attaching a prop to a bone**: the pistol follows `GetBoneTransform(HumanBodyBones.RightHand)` in `LateUpdate`, which runs after
  the Animator, so it never lags one frame behind the hand.
- **Particle System from code** (`ShotEffects.BloodSpray`): a burst (`emission.SetBursts`), a cone shape and a gravity modifier.
  The muzzle flash is a point light whose intensity drops to 0 in 0.08 s.
- **Alpha clipping** (blood pool): a Lit material with `_AlphaClip` cuts pixels whose texture alpha is under 0.5, giving a ragged
  edge without transparency sorting problems; high smoothness makes it look wet. The quad grows with an ease-out curve.
- **Damped Animator parameters**: `SetFloat(name, value, dampTime, deltaTime)` only moves part of the way each call, so it must be
  called every frame. Calling it once left Marcus's Speed above 0, which played the walk while he stood still (the bug we fixed).
- **Cinematography**: shot / reverse shot (camera cuts to whoever speaks, using a `DialogueUI.LineStarted` event), a push-in for
  tension, an over-the-shoulder shot for the gunshot. One Cinemachine camera is moved between shots; the Brain blends them.
- **Music and mood**: the `MusicManager` picks a track per situation (calm, investigation, tension, combat, interrogation, reveal).
  Tracks are levelled to the same loudness (-18 LUFS) so switching mood doesn't jump in volume.

## Step 7n: smooth walking and lip-sync
- **Root motion and "Bake Into Pose"**: with `applyRootMotion` off, a Humanoid clip's forward motion is dropped and the body stays
  on the GameObject, which our script moves. Baking XZ into the pose instead keeps the motion in the body, so a non-in-place walk
  drifts ahead of the GameObject and snaps back when the loop restarts (visible jitter).
- **Execution order**: `Update` -> coroutines -> `LateUpdate` (Cinemachine moves cameras here). Moving characters in `Update`
  means the camera always sees their final position for the frame.
- **Lip-sync from audio**: `AudioSource.GetOutputData` gives the samples being played; their RMS (root mean square) is the loudness.
  It is smoothed (fast open, slower close) and drives a blend shape (`SetBlendShapeWeight`) or rotates the jaw bone in `LateUpdate`,
  after the Animator, so the animation doesn't overwrite it.

## Step 7p: animator states for mood
- **State machine transitions on a bool**: Marcus's controller has two blend trees (Calm and Guard). A "Guard" bool parameter
  switches between them with a short cross-fade, so the same character can talk normally and then raise his fists to fight.
  The AI's own state machine (Approach, Attack, ...) decides the bool, keeping gameplay logic and animation separate.

## Step 7s: conversation camera
- **Shot / reverse shot** (film grammar): the camera alternates between the two speakers, always on the same side of the line
  between them (the 180-degree rule), over the listener's shoulder. In Unity: one CinemachineCamera moved per line; the
  Cinemachine Brain blends from the old position to the new one, so it reads as a camera move.
- **Events decouple systems**: DialogueUI only announces "a line started, speaker = X" (C# event). LipSync and
  ConversationCamera listen; the dialogue code doesn't know they exist.
- **Camera collision**: a raycast from the face to the camera position; if a wall is in between, the camera moves in front of it.

## Step 7w: living NPCs
- **Procedural animation on top of clips**: the Animator writes the pose, then `LateUpdate` adds small bone rotations
  (head look-at, bent elbows). Script execution order: Update -> Animator -> LateUpdate, so our changes are not overwritten.
- **Animator.CrossFade**: switching Idle -> Talking -> Idle with a blend time, chosen from code (no transition arrows needed).
- **Measuring instead of guessing**: `SeatSnap` reads the real hip bone position after the animation has run and moves the
  body so it lands on the seat, so any sitting clip / character size works.
- **Foot IK on a state**: humanoid retargeting moves a clip to a body with different proportions; "Foot IK" corrects the legs so
  the feet land where they did in the original clip (no splayed or crossed legs).
- **1D blend tree pitfall**: a Speed value between idle (0) and walk (2.4) mixes both poses; good for short transitions, bad if held.
- **Asset references are GUIDs**: a scene stores the .meta GUID of the controller, not its name. Deleting and re-creating a file with
  the same name gives a new GUID, so old references break ("Missing"). Edit assets in place to keep references.

## Step 8: lighting as storytelling, seated interrogation
- **DayCycle**: one static class changes the directional light (rotation, colour, intensity), a runtime *copy* of the skybox
  material (`_Exposure`, `_Tint`) and `RenderSettings.ambientIntensity`, then `DynamicGI.UpdateEnvironment()`. Copying the material
  means the asset on disk never changes. The player feels the day pass from morning to night without a clock.
- **SeatedMeeting**: a coroutine that wraps another coroutine (the dialogue). It turns off the CharacterController (otherwise the
  capsule pushes Alex out of the chair), sets an Animator bool, then moves the model so the hips bone sits on the cushion.
- **Interrogation mood**: a global URP Volume (lower exposure, more contrast, less colour, vignette) whose `weight` is faded 0 to 1,
  plus a realtime spot light over the table. Post-processing as atmosphere.
- **Epilogue close-up**: a CinemachineCamera created in code with a higher Priority, so the Brain switches to it; destroying it
  hands control back.

## Step 9: render textures, UV-safe screens, scripted paths
- **CCTV wall**: each Camera renders into a RenderTexture shown on a quad. Only 2 cameras render per frame (round robin) and
  only when the player is near: the classic way to keep many cameras cheap.
- **Screen quads**: a Unity cube's faces have their own UV directions (some upside down). Putting a Quad on the face, rotated
  with `Quaternion.LookRotation(-front, up)`, guarantees the picture reads correctly from the front.
- **Scrolling logs**: only the material's texture offset changes (`_BaseMap_ST`), stepped by whole lines like a terminal.
- **Walking round a table**: line-vs-bounds test, then two corner waypoints. Simple path finding without a NavMesh.
- **Animation selection**: choosing clips by strict rules matters: a wrong "sitting" clip made characters stand up and drink.

## Step 10 — Phone controls
- **Why a virtual gamepad?** Unity's On-Screen Stick/Button pretend to be a gamepad. Our input script already had gamepad bindings from day one, so touch needed no changes in movement, combat or UI code. This is the benefit of one input script (single responsibility).
- **Why IL2CPP + ARM64?** Google Play requires 64-bit apps; IL2CPP turns C# into native C++ code for that.
- **Why render scale 0.8?** Phones have small screens but weak GPUs: drawing fewer pixels keeps 60 FPS with little visible loss.

## Step 11 — Intro + main menu
- **Scene management:** the menu is its own scene (index 0 in Build Settings). `SceneManager.LoadSceneAsync` loads the next scene in the background while the loading screen animates; `allowSceneActivation` waits until the bar is full.
- **Static data between scenes:** `ChapterSequencer.RequestedChapter` / `ContinueFromSave` are static, so they survive the scene change and tell the new scene where to start.
- **Persistence:** save file (JSON) for the current game; `PlayerPrefs` for settings and "furthest chapter / evidence ever found".
- **Coroutines:** the intro is one coroutine (a timeline of waits, fades and camera moves); skipping = StopAllCoroutines + jump to the final state.
- **Render to texture:** the CCTV pictures were taken by an editor script with a camera rendering into a RenderTexture, then saved as PNG.
- **Post-processing (URP Volume):** bloom, film grain, vignette, chromatic aberration, depth of field give the cinematic look.

## Step 12 — Difficulty and emotion
- **Game balance through data:** fight difficulty is a handful of numbers on EnemyAI (damage taken, block chance, combo chance, aggression), so it can be tuned in the Inspector without code changes.
- **Randomness:** `Random.value < guardChance` makes the enemy less predictable; the player has to read wind-ups instead of spamming punches.
- **Audio-visual storytelling:** the alert combines UI (flashing edges), sound (siren) and lighting (red light) to create urgency; the farewell uses music, slower voice and desaturation (post-processing Volume weight) to create sadness.

**Q: How do you stop a character losing its animation in a cutscene?**
A: Animator culling mode AlwaysAnimate (Unity can stop animating characters it thinks are off-screen), and a watchdog coroutine that checks every frame that a clip is playing; if not, `Animator.Rebind()` restarts it.
