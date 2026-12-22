# DEVELOPMENT LOG

## Step 0: Foundation (2026-12-19)
**Added**
- `Scripts/Input/PlayerInputHandler.cs`: all controls (keyboard/mouse + gamepad, touch-ready)
- `Scripts/Camera/PlayerLook.cs`: mouse look, shared by both cameras
- `Scripts/Camera/CameraManager.cs`: switches first/third person (V key for testing)
- `Scripts/Player/PlayerMovement.cs`: walk, run, jump, gravity
- `Scripts/UI/PauseMenu.cs`: Esc pause menu
- `Scripts/Editor/TestSceneBuilder.cs`: menu **CYBERTRACE > Build Test Scene** and **Create Folder Structure**

**Status:** tested by the group, working.
**Known issues:** none yet.
**Next:** Chapter 1 (interaction, evidence, inventory, opening cinematic).

## Step 1: Chapter 1, The Dead CEO (2026-12-19)
**Added**
- Core: `UIFocus` (menus open/closed), `StoryFlags`, `Objectives`, `SaveSystem` (JSON), `PlayerControlGate`
- Interaction: `Interactable` base, `PlayerInteractor` (camera raycast + E)
- Evidence: `EvidenceData` (ScriptableObject), `EvidenceManager`, `EvidenceItem`
- Dialogue: `DialogueData`, `DialogueTrigger`, `DialogueUI` (typewriter)
- Computers: `ComputerTerminal` + `TerminalEntry`, `ComputerUI`
- UI: prompt, objective, notifications, inspect view, journal (Tab), fader, cinematic text, `UIFactory`, `UITheme`
- Story: `ChapterOneDirector` (opening, arrival shot, receptionist, investigation, USB, ending, save)
- Player: `PlayerAnimator` (Speed/Grounded/Interact), `PoseFreezer` (body pose)
- Editor tools: Build Headquarters, Apply HQ Dressing, HQ Dressing Profile, Create Chapter 1 Story Data, Character setup (Alex, NPCs, body), Make Material From Texture Folder, Add Gameplay Systems

**Changed**
- `PlayerInputHandler`: added UI Submit (E/Enter/Space) and UI Back (Tab/Esc)
- `PlayerMovement`: scripted walking for cutscenes, `IsGrounded`
- `PauseMenu`: uses `UIFocus`, so Esc doesn't fight with other menus
- `PlayerLook`: cursor lock moved to `PlayerControlGate`

**Status:** written; waiting for the group to import assets and test.

## Step 2: Environment assets (2026-12-19)
**Added**
- Poly Haven CC0 2K textures: marble, carpet, wood floor, concrete, plaster (`Assets/Art/Textures/*`), Canary Wharf 2K HDRI
- CC0 sounds: office ambience loop (Freesound), notification + UI click (Kenney) in `Assets/Audio/`
- `Editor/EnvironmentAssetsInstaller.cs`: menu **Install Environment Assets** (materials, profile, scene update, sky, audio, check list, optional bake; downloads missing Poly Haven files)
- `Editor/AssetImportRules.cs`: automatic import settings for textures, HDRI and audio
- `Editor/BoxUVMapper.cs`: metre-based UVs so textures keep real-world size
- `UI/UIAudio.cs`, `UI/UIClickSound.cs`: click sound on every UIFactory button

**Changed**
- `EditorUtil`: Make Material code is reusable (tiling, smoothness, AO, tint); asks before overwriting an existing material
- `HeadquartersBuilder`: sky setup public and complete (lat-long mapping, ambient + reflections), `WireAudio` (one 2D ambience loop instead of three, notification, click)
- `ComputerUI`: click sound now comes from `UIAudio` (no double click); `NotificationUI`: volume field
- `GameplaySystemsInstaller`: adds `UIAudio`

**Status:** written and assets checked (sizes, checksums, loop seam). Not yet run inside Unity.

## Step 3: Chapter 2, The Encrypted Truth (2026-12-19)
**Added**
- Story: `ChapterDirector` (base class), `ChapterSequencer` (runs chapters in order, continue from save, test start), `ChapterTwoDirector`
- Puzzles: `CaesarCipher` (shift logic), `CipherPuzzleUI` (typed answer + letter wheel), `LogPuzzleUI` (pick the suspicious login)
- Interaction: `StoryDoor` (locked until a story flag), `ScriptedInteractable` (Ethan: talk, then show evidence)
- Editor: `HeadquartersChapter2Builder` (IT department, research office, doors, lights, probes, Ethan, director, sequencer), **Create Chapter 2 Story Data** (E06 + Ethan dialogues), **Set Up Ethan Cole**
- Docs: `CHAPTER2_SETUP_GUIDE.md`

**Changed**
- `ChapterOneDirector` now inherits `ChapterDirector`; its story runs from `Run()` (called by the sequencer). Sets `ch1_complete`
- `UIFocus` is an ordered stack (`IsTop`), so only the top menu reacts to keys
- `JournalUI`: "present evidence" mode. `ComputerUI`: puzzle entries, flag-locked entries, hacker takeover message
- `PlayerInputHandler`: UI Left/Right. HUD order: dialogue now draws above the computer and puzzles
- `HQDressingProfile`: Ethan, office desk, server rack, whiteboard, alert sound slots
- Fix: wall signs (NEXUS logo, checkpoint warning, DEADLOCK sign) were mirrored
- `CharacterSetupTool` warns if an import script keeps a model Generic

**Status:** written, syntax-checked. Not yet run inside Unity.

## Step 4: Chapter 3, The Network Ghost (2026-12-19)
**Added**
- Combat: `Health`, `IHittable` (interface), `PlayerCombat` (punch, block, dodge, stun), `EnemyAI` (state machine: Idle, Approach, Attack with wind-up, Stagger, Retreat, Down), `CombatHUD`
- `FacilityAlarm` (light flicker, red beacons, siren), `TriggerZone`, `ProceduralAudio` (siren, impact, block, whoosh made in code)
- `ChapterThreeDirector` (investigate, recover file, lockdown, ambush, fight with retry, E08, recording, emergency exit, save)
- Editor: **Build Server Room (Chapter 3)**, **Apply Server Room Characters**, **Create Chapter 3 Story Data** (E07, E08, dialogue), **Characters > 7. Set Up Attacker**
- Docs: `CHAPTER3_SETUP_GUIDE.md`

**Changed**
- `ChapterSequencer`: starts at the scene's first chapter, loads the next scene (Headquarters then ServerRoom)
- `StoryDoor`: can close and lock (`CloseAndLock`) and can start open
- `PlayerMovement`: face a target in fights, speed multiplier. `PlayerLook.LookAtPoint`. `PlayerAnimator`: combat triggers/bools
- `CharacterSetupTool`: combat states on Alex's Animator, Alex model remembered in the profile, exact-name clip search (Idle vs FightIdle)
- `PlayerRigBuilder`: player gets `Health` + `PlayerCombat`

**Status:** written, syntax-checked. Not yet run inside Unity.

## Step 4c: Alex fix + warning cleanup (2026-12-19)

**Changed**
- `HeadquartersBuilder.ApplyDressing`: re-attaches Alex from the profile (saved by Characters > 2), so Build Headquarters / Apply HQ Dressing no longer leave a capsule player
- Obsolete Unity 6.7 APIs replaced: `BakedEmissive` → `BakedEmission`, `FindObjectsByType(inactive, sortMode)` → `FindObjectsByType(inactive)`
- `Assets/csc.rsp`: hides the Unity 6.7 UAL0010/UAL0013 static-cleanup warnings (informational only)

## Step 5: Chapter 4 (The Betrayal) + situation-based music (2026-12-19)

**Added**
- `MusicManager` (moods, crossfade, overlays), `IMusicMoodSource`; 6 CC0 music loops in `Assets/Audio/Music` (levelled, seamless loops)
- Music cues in Chapters 1 to 3 (calm, investigation, tension, combat, reveal) and in all puzzle/computer screens
- `ChapterFourDirector`: four interviews, evidence presentation (Victoria: E09, Marcus: E08), archive, E10, save chapter 5
- Editor: **Add Chapter 4 To Open Headquarters**, **Install Music (All Scenes)**, **Create Chapter 4 Story Data** (E09, E10, dialogue), **Characters > 8, 9, 10**
- Docs: `CHAPTER4_SETUP_GUIDE.md`

**Changed**
- `ChapterDirector.sceneAfter` + `ChapterSequencer`: Headquarters (1, 2) -> ServerRoom (3) -> Headquarters (4)
- Build Headquarters is now "(Chapters 1, 2, 4)"; corridor glass wall gets doors to both meeting rooms
- `UIFocus`: `OwnersChanged` event + `OpenOwners`

**Status:** written, syntax-checked. Not yet run inside Unity. Story connecting lines and E09/E10 text written by Claude (editable assets).

## Step 5b: attacker jitter fix (2026-12-19)
- `EnemyAI`: one CharacterController.Move per frame (gravity + walking together, in LateUpdate). Before, two moves per frame made
  `isGrounded` flicker, gravity kept building while walking and the body jittered.
- Approach uses hysteresis (start chasing beyond attack range, stop at 80% of it) and slows down near the player: no start/stop flicker.
- Retreat is a short knock-back under the hit reaction (no backwards "moonwalk"); turning 360°/s; root motion forced off on the model.

## Step 6: polish pass (2026-12-19)
Asked for: characters less scattered (some sitting at computers), characters speaking, tea/coffee on tables,
darker mystery areas, player movement felt laggy.

**Added**
- AI voices: 69 dialogue lines spoken (Piper TTS, offline, one voice per character). `DialogueLine.voice`, `DialogueUI` plays it
  and `MusicManager.Duck` lowers the music while someone speaks. `VoiceLinker` (**Link Voice Lines**) matches clips by a hash of
  speaker + text. Generator: `Tools/VoiceGen/generate_voices.py` + `voices.json`.
- **Apply Polish (All Scenes)** (`PolishTool`): Poly Haven props -> prefabs (cups, tea sets, notepads, stationery, binders,
  coffee carts, wall clock) placed on desks/tables by raycast; seated staff and suspects; dark zones (local post-processing
  volumes) + dimmer lights in the corridor, CEO office, research office, archive and server hall.
- **Characters > 11. Add Selected Models As Office Workers**: typing staff (Mixamo "Typing"). Olivia types at her desk, Victoria
  and Marcus sit at the meeting tables (Mixamo "Sitting Idle"). `AnimatorRandomStart` keeps them out of sync.
- `PerformanceGuard` on GameSystems.

**Changed / fixed**
- Lag: un-baked "Baked" lights were drawn in realtime with soft shadows (228 shadow maps). `PerformanceGuard` turns their
  shadows off at runtime until lighting is baked. Also: walk 3.2, run 6, acceleration 20; third-person camera damping halved;
  `PlayerAnimator` maps real speed onto the 2.5/5 blend tree (no foot sliding).
- Global vignette 0.18 -> 0.28, contrast 8 -> 10.

**Status:** written, syntax-checked. Not yet run inside Unity.

## Step 6b: chairs and coffee (2026-12-19)
Asked for: seated people must sit on chairs, chairs for visitors, one or two people sipping coffee.
- Seated people snap to the real chair at their seat (`PolishTool.OnChair`: nearest chair, seat height from its collider).
  Empty "Office Chair" slot -> the new Poly Haven armchair is used, so nobody sits on air.
- Visitor armchairs (Poly Haven `modern_arm_chair_01`, turned by its backrest so it faces the right way): reception waiting area,
  beside Olivia's desk, beside Ethan's desk.
- Coffee drinkers: Characters > 11 now makes people 6-7 `CoffeeDrinker_*` (Mixamo "Drinking"); `HeldProp` keeps a Poly Haven cup in
  the right hand and tips it at the mouth. Placed by the reception and IT coffee carts.

## Step 7: Chapter 5 "DEADLOCK: The Final Truth" + epilogue (2026-12-19)
Asked for: the next (final) chapter. Gunshot shown as a cut-away to black, no gun model (user's choice).

**Added**
- **Build AI Lab (Chapter 5)** (`AILabBuilder`): new `AILab` scene (corridor, laboratory with AI core, central terminal,
  server archive racks, Adrian's cabinet, purge console, security locker), alarm lights, dark post-processing, Marcus as a fighter.
  Also adds the epilogue to Headquarters. **Apply AI Lab Characters**, **Delete Save Game**.
- Story data: E11 to E14, DLG_Ch5_* dialogues; 18 new voice lines (87 total). Gunshot SFX (Freesound CC0).
- `ChapterFiveDirector`: evidence loop (E11 + E12 required), Marcus arrives, confrontation, timed purge puzzle (30 s),
  fight, final cinematic (shove, locker, last lines, black + gunshot), terminal shot, 3 endings, epilogue cards, save chapter 6.
- `EpilogueDirector` (Headquarters, chapter 6): police lights (`FlashingLight`), Alex walks out, unknown-sender message, THE END.
- `EnemyAI.HoldStill / KnockDown / PlayTrigger`; `LogPuzzleUI.Open` overload (custom button and solved text) + `SetTitle`.

**Status:** written, syntax-checked. Not yet run inside Unity.

## Step 7b: seating fix (2026-12-19)
Reported: seated people had no chair, new office workers did not appear.
- Every seated person now gets a chair: if none is found at the seat, one is placed (office chair, or the Poly Haven armchair).
- Characters > 11 imports the chairs and cups first if the profile has none (no need to run Apply Polish before it).
- Characters > 11 and Apply Polish refuse to run in Play mode (Unity throws away scene changes made while playing).

## Step 7c: player guidance, Marcus visibility, free turning (2026-12-20)
Reported: Marcus not visible in Chapter 5, Alex's movement not 360 degrees, players feel lost.
- `ObjectiveMarkerUI` (created by `ObjectiveUI`): always-on marker + distance + edge arrow (user chose "always on").
  `Objectives.Set(text, targets...)`: scene object names in order; "Name|E03" skips once E03 is collected,
  "Name|flag_a,flag_b" once those flags are set; collected evidence / opened doors are skipped automatically.
  Targets added to every objective in Chapters 1 to 5.
- `PlayerMovement.faceTargetRange` (3.5 m): combat lock-on only up close.
- Chapter 5: Marcus's renderers forced on (`updateWhenOffscreen`), clear Console error if he has no model.

## Step 7d: lab clean-up, Marcus door path, keyboards, worker variety (2026-12-20)
Reported: Marcus can't come through the door, typists have no keyboard, side characters all the same, cups without a table in the AI Lab.
- `HeadquartersBuilder.HeadquartersIsOpen()`: ApplyDressing (and the Characters menus that call it) only dress Headquarters.
  Cause: Characters > 10/11 were run with AILab open, which also has a "Dressing" group.
- `ChapterFiveDirector.MarcusArrives`: waits for the door, walks to a point just inside the doorway, then to his stop point.
- `PolishTool.MakeKeyboard`: keyboard + mouse modelled in code (no CC0 keyboard on Poly Haven) fills the empty Keyboard slot.
- `PolishTool.SelectedPeople`: Characters > 11 takes a folder or models, skips animation-only FBX, main characters and duplicates; popup lists them.

## Step 7e: meeting table, seating by hips, worker variety (2026-12-20)
Reported: Victoria not on her chair, cups with no table in the conference room, workers all the same after running 11 one model at a time.
- `PolishTool.MakeMeetingTable`: modern walnut boardroom table (fills the empty Meeting Table slot).
- `RootForSeat` / `SeatedHipsOffset`: samples the seated clip (AnimationMode) to find the hips, then moves the body so the hips sit
  9 cm above the cushion at the chair's visible centre. Falls back to the old height if the pose can't be measured.
- Characters > 11 now adds to the earlier workers (max 7, no repeats); Characters > 12 clears them.

## Step 7h: Victoria clear of the table, Ethan seated, coffee drinkers standing (2026-12-20)
Reported: Victoria's legs pass through the table and she isn't on her chair; Ethan stands in a random spot; a coffee drinker sits on
nothing and sips non-stop.
- Meeting table: 0.95 m deep, legs moved between the chairs (they were exactly where Victoria's knees go). Refreshed on each Apply Polish.
- Victoria and Marcus: their chair is pulled back 25 cm from the table before they are seated.
- Ethan: sits (Sitting Idle) in the visitor chair beside his desk (`ethanSeated` profile slot), leaving his screen free for the player.
- Coffee drinkers: standing idle with the cup in hand (the Mixamo "Drinking" clip is a seated loop).

## Step 7i: story NPCs stand, no coffee drinkers (2026-12-20)
User: don't seat Ethan or make anyone drink coffee (animations didn't look right); characters Alex talks to in Chapter 4 should not
be animated sitting/typing. `StandNpc` puts Ethan, Olivia, Victoria and Marcus back on their original spots with their standing
idle model (also undoing the earlier seat moves saved in the scene). Coffee drinkers are no longer placed. Typing background staff stay.
- 7j: a coffee/office worker made from the same Rocketbox model as Ethan looked like "Ethan drinking coffee" (and had no E prompt,
  because it isn't Ethan). Characters > 11 now skips any model whose file name matches a main character's, in any folder.
- 7k: `PlayerInteractor` now looks through invisible trigger volumes (dark-zone post-processing boxes) instead of stopping at them,
  so the E prompt can't be hidden by a zone between Alex and a person or computer. Solid walls still block.

- 7l: reception waiting-area visitor chairs and floor tea set removed (user request).

## Step 7m: Marcus's legs, gun ending on screen, Alex camera shots, creepier music (2026-12-20)
User feedback: Marcus's legs kept walking while he stood at the purge console; show the gun in Alex's hand and blood from Marcus
at the end; show Alex more in the cinematics; the music didn't feel like a creepy mystery.
- `EnemyAI`: Speed is applied every frame in `LateUpdate` (damped `SetFloat` called once never reached 0).
- New `AimPose` (Animator IK aim + pistol on the hand) and `ShotEffects` (muzzle flash, blood spray, blood pool).
- `ChapterFiveDirector`: intro orbit shot, shot/reverse-shot via `DialogueUI.LineStarted`, new on-screen ending (replaces the
  "cut-away, no gun shown" choice, as the user asked). `PolishTool.MakePistol` builds `PH_PistolHeld` from Poly Haven
  service_pistol (CC0) with the grip as pivot; `AILabBuilder` wires the pistol, blood materials, and turns on IK Pass.
- Blood pool texture made by us (procedural). Music: 6 new CC0 Freesound tracks (see Assets/Audio/LICENSE.txt).

## Step 7n: Marcus jitter, lip-sync (2026-12-20)
User: Marcus's walk still jitters; characters should lip-sync the dialogue.
- `CharacterSetupTool.PrepareMixamo`: walk/run clips no longer bake root XZ into the pose (drift + snap with non-in-place Mixamo
  walks); only changed files are re-imported; Build AI Lab runs it.
- `EnemyAI`: moves in `Update` (before the cameras), scripted walk turns first, eases out, stops when stuck, walks at 1.45 m/s
  with the walk clip at full weight. Purge point moved 0.3 m back from the console.
- New `LipSync` (added by `DialogueUI`): finds the speaker in the scene by name, drives a mouth blend shape or the jaw bone from
  the voice clip's loudness (text-typing chatter if there is no clip).

## Step 7o: crime scene furniture, blood red (2026-12-20)
User screenshots: CEO office bare (monitor/keyboard floating over the body, tea set on the floor); blood should be blood red.
Cause: the user's HQ_Dressing profile had empty desk/sofa/coffee-table/bookshelf/cabinet slots (filled by hand in Chapter 1).
`PolishTool.CeoFallback` makes Poly Haven CC0 prefabs for those slots, CEO office only; desk-top items use the desk's real top
and are skipped without a desk. Blood: particle material white (it multiplied the start colour), red start colours, brighter
pool texture.

## Step 7p: Marcus's stance and facing (2026-12-20)
User: Marcus's standing pose looked weird (entering, purge) and he didn't face Alex while talking. Cause: AC_Attacker's idle is the
Mixamo FightIdle (sideways boxing stance). `BuildFighterController(name, calmIdle)` makes AC_Marcus with a Calm (Idle/Walk) and a
Guard (FightIdle/Walk) blend tree switched by a "Guard" bool that `EnemyAI.SetState` sets while fighting. `EnemyAI.FacePlayer` +
`TurnToFace` turn him smoothly. Chapter 3's attacker keeps AC_Attacker unchanged.

## Step 7q: Marcus T-pose (2026-12-21)
User: Marcus T-posed in Chapter 5 (robotic walk, no fall). Console: "Animator is not playing an AnimatorController".
Exact cause not reproducible here; most likely deleting and re-creating AC_Marcus in the same step left the prefab's controller
reference missing. Now the asset is cleared in place (`FreshController`), the prefab is verified after saving (controller +
Humanoid avatar), and `EnemyAI.fallbackController` (wired by the builder) is assigned at runtime if the Animator has none.

## Step 7r: full game in order, Marcus crash (2026-12-21)
User's Console: MissingReferenceException "HQDressingProfile has been destroyed" at AILabBuilder.ApplyCharacters after
FighterVariant: saving the controller/prefab unloaded the profile instance, the build aborted before Marcus was placed (T-pose).
Fix: reload the profile (`if (p == null) p = GetOrCreateProfile()`). User asked for chapter-by-chapter continuity: new
`FullGameSetup` menu; `ChapterSequencer` prefers the save when a scene is loaded by the previous chapter.

## Step 7s: conversation camera (2026-12-21)
User: in all chapters, conversations should cut between Alex and the other person. New `ConversationCamera` (added by
`DialogueUI`): a runtime CinemachineCamera placed over the listener's shoulder on each `LineStarted`, Brain blends; speaker found
with `LipSync.FindSpeaker`; skipped when a cutscene camera is live or nobody is within 6 m; NPC root turns to face Alex;
camera kept in front of walls with a raycast.

## Step 7t: conversation framing, tea set (2026-12-21)
User screenshots: receptionist conversation showed Alex far away with his back turned; tea set laid out in a row on the CEO
coffee table. ConversationCamera turns Alex (root + PlayerLook) to the speaker and uses a single shot when > 2.6 m apart.
Tea set replaced by two PH_CoffeeCup on the CEO table; removed from meeting tables.

## Step 7u: E02 note on the desk (2026-12-21)
User: the paper evidence (E02) was not visible or collectable. The Poly Haven desk top (0.79 m) was above the paper (0.765 m),
so it was hidden inside the desk. Apply HQ Dressing now lifts Evidence_E02_Note onto the measured desk top, A4-sized paper,
bigger pick-up box.

## Step 7v: Chapter 3 attacker (2026-12-21)
User: attacker jittered and his legs moved while standing (during the ambush dialogue). Same cause as Marcus (FightIdle everywhere).
`ServerRoomBuilder.ApplyCharacters` now makes `Attacker_Fighter` with `AC_AttackerCalm` via the shared
`AILabBuilder.FighterVariant(standing, name, controller)`; profile values read before asset saves.

## Step 7w: living NPCs, typist seating (2026-12-21)
User: Victoria/Ethan (and Victoria in the conference room, Marcus in the boardroom) stand stiffly "so unreal"; a typist floated in
front of her chair. New `NpcLife` (runtime, all NPC_* humanoids): body turns to Alex within 3.5 m, head/neck look-at, glances,
relaxed arms (LateUpdate bone tweak), Talking clip while that NPC speaks (`DialogueUI.CurrentSpeaker/Speaking`), random extra
idles. `CharacterSetupTool.RefreshNpcIdleController` rebuilds AC_NPC_Idle in place (Idle + optional Talking + IdleVarN).
New `SeatSnap` on seated staff: measures the hips at runtime and moves the body so they sit on the chair seat.
Includes Step 7v (attacker).

## Step 7x: body after Ch1, cups, CEO sofa (2026-12-21)
User: Adrian's body stayed in the office for the whole game; cup behind the archive monitor; CEO sofa facing the wall; (boardroom
screenshots: cup past the table edge). ChapterSequencer hides `AdrianCross_BodySpot` for chapters > 1. Meeting/archive table props
use requireHit and sit inside the table / in front of the screen. `PolishTool.TurnBackTo` turns the placed sofa so the side with
more high vertices (backrest) faces the wall.

## Step 7y: walking legs (2026-12-21)
User: walking characters' legs tilted (Marcus entering the AI lab). EnemyAI.WalkTo no longer blends idle+walk (turn in place at
Speed 0, then full walk); scripted walk speed taken from the walk clip's averageSpeed x humanScale. Foot IK (AnimatorState.iKOnFeet)
on all states of AC_Marcus / AC_AttackerCalm / AC_NPC_Idle / Alex's controller.

## Step 7z: Alex A-pose (2026-12-21)
User: Alex stood with arms out in Headquarters after applying 7y in all three scenes. BuildLocomotionController deleted and re-created
AC_Alex on every AttachAlex, giving it a new GUID; the scenes applied earlier pointed to the deleted asset. Now uses FreshController
(clear in place) for AC_Alex, AC_DeadPose and every fighter controller. PlayerAnimator logs an error if the controller is missing.

## Step 8: CEO office, reception, Marcus interrogation, one-day timeline (2026-12-21)
User: cups beside saucers; CEO sofa still facing away; CEO office too bare; typist's hand off the mouse; blank screens; Ethan/Olivia
"numb"/floating, Victoria/Marcus standing at random spots; wants a seated interrogation with Marcus under dim light; telephone at
reception, no trolley, real reception furniture; a night ending with emotion; the case lasts one day.
- Props (Poly Haven CC0): desk lamp, photo frame, wall art, encyclopedia books, floor/desk plants; code-made desk phone and mouse
  (`PolishTool.Office.cs`). `PlaceOnSurface` keeps props inside a surface and away from each other.
- Cups stacked on saucers (`StackCupOnSaucer`). Sofa facing: backrest found by central-band height, not vertex count.
- Screens: 8 generated 1024x576 images (Tools/ScreenGen) as URP Unlit materials, chosen by room (`AddScreenContent`).
- `SeatSnap.FollowHand` keeps the mouse under the typist's palm.
- Ethan at the network wall, Olivia at the server racks; Victoria and Marcus seated at their tables.
- `SeatedMeeting`: fade, Alex sits opposite (new "Seated" state in AC_Alex, Sitting Idle clip), conversation, stand up. Marcus:
  spot lamp + dark mood volume. ConversationCamera/NpcLife don't turn seated people.
- `DayCycle` per chapter: morning, noon, afternoon, golden hour, dusk, night (sun, sky exposure/tint, ambient).
- Epilogue: "11:42 PM" card, silent close-up, slow turn, walk out, looks back at the building, message, THE END. No new dialogue.

## Step 9: refinement pass (2026-12-21)
User list (screenshots): Ethan/Olivia "T-pose" and robotic turning; Victoria/Marcus floating, standing up, walking, drinking in a
loop; Alex should walk to his chair and stay seated with them; laptops; mirrored/upside-down screens; live CCTV wall; server-room
logs; green research terminals; DEADLOCK defence wall; AI-lab screens; coffee trolley looked like lab equipment; company sign
clipped; tables/photo frame; dark gunshot scene; Alex should speak for Adrian at the end, camera pulls away; Marcus walked in a curve.
- Cause of the seated loop: the sitting clip was picked by "contains sitting" and never updated (first clip found stayed in
  the controller forever). Now `FindSittingIdle` (strict) + controllers refilled in place every Apply. Victoria/Marcus use
  AC_NPC_SeatedWork (Seated = typing on a laptop, SitIdle when Alex is there). AC_NPC_Idle only takes standing idles.
- NpcLife: turning with small steps (TurnStep = walk clip at 0.55 speed, eased), arms brought in (no "A" pose), avatar/clip checks.
- SeatedMeeting: Alex walks round the table (corner waypoints from the table bounds), sits (hips snapped, camera lowered), both
  stay seated for the whole conversation. Mouse no longer follows the typist's hand.
- Screens: picture quads on the front face of every screen box (`BoxOverlay`), monitor models measured in their own axes.
  ScreenScroll = running logs. CctvWall = 12 live RenderTexture feeds, 2 cameras per frame, only near the wall.
- IT corner: network cabinet + printer (code-made). Logo centred above the checkpoint opening. Coffee tables centred on sofas.
- Ch5: fill lights + dark zones off for the final scene. EnemyAI walks only once facing the point (straight line).
- Epilogue: step turns (no spin), Alex's farewell (DLG_Epilogue_Farewell, written by Claude at the user's request, Piper voice),
  face close-up, crane pull-out with the last message.

## Step 10 — Android / phone controls (2026-12-21)
- TouchControls (runtime, auto on phones): OnScreenStick + OnScreenButtons act as a virtual gamepad, so PlayerInputHandler's existing gamepad bindings drive the game. Three layouts: explore, fight (when CombatHUD shows), menu (when UIFocus is open).
- TouchLookArea: finger drag on the right of the screen for looking. Full stick = run.
- MobileSettings: render scale 0.8, 60 FPS, no sleep (phone builds only). CCTV wall cheaper on phones.
- AndroidBuildTool menus: Apply Android Settings (IL2CPP, ARM64, landscape), Build APK, Build And Run.
- Guide: Docs/ANDROID_GUIDE.md. Untested on a device.
- 10b: user saw portrait on the phone. Landscape now forced before every Android build (IPreprocessBuildWithReport) and at game start (MobileSettings.LockLandscape).

## Step 11 — Intro cinematic + main menu (2026-12-21)
- User shared a concept (dark investigation room, CCTV wall, cyan/red, menu 01–06) and an intro plan (boot sequence, CCTV breach, case file, glitch title).
- New MainMenu scene built by CYBERTRACE > Build Main Menu: 3D room from Poly Haven props + code-made props; CCTV stills rendered from Headquarters cameras; post-processing (bloom, grain, vignette, chromatic aberration, DoF).
- MainMenuController: intro timeline (skippable), menu with New Investigation / Continue / Chapter Select / Evidence Archive / Settings / Exit; keyboard, mouse, gamepad, touch.
- LoadingScreen (LoadSceneAsync) used for every scene change; Pause > Main Menu; THE END returns to the menu.
- SaveSystem remembers furthest chapter + all evidence ever found (PlayerPrefs) for Chapter Select / Archive. GameSettings (volumes, look speed, invert).
- Untested in Unity.
- 11b: intro boot/log screen only showed on the first Play: static introSeen survived between Play presses (Enter Play Mode Options, no domain reload). Statics now reset at SubsystemRegistration.

## Step 12 — Harder fights, breach alert, emotional farewell (2026-12-22)
- User: Ch3 attacker and Ch5 Marcus lose health too fast. EnemyAI "Challenge" fields (new fields, so existing scenes get the defaults): takes 55% damage, blocks 30% of punches then counters, 45% chance to power through a hit while winding up, 35% combo punch, +30% damage, attacks 1.5x as often.
- User: Ch2 server warning should be a real alert with emergency sound. BreachAlertUI: full-screen red flashing edges, shaking SECURITY ALERT panel, intrusion log lines, siren (ProceduralAudio.Alarm), red pulsing light in the room, music ducked.
- User: more emotion in Alex's goodbye. EpilogueMood: rain + city rain sound outside, sad piano (CC0 Freesound 330599), colour drains from the picture; farewell lines re-voiced slower/softer (Piper length 1.25, light echo); each line gets its own shot (face, push-in, over the shoulder up at the building, very close for the last goodbye) with pauses. Story lines unchanged.

## Step 12b: epilogue without rain, Alex always animated
- User: no rain. Rain particles, rain sound and the rain audio file removed (piano, colour fade and per-line shots stay).
- User: Alex sometimes loses his animation in the epilogue. `EpilogueDirector.KeepAlexAnimated` runs for the whole epilogue: Animator set to AlwaysAnimate (no off-screen culling in the far shots), leftover Seated/Block/Guard/KnockedOut bools cleared, AimPose/PoseFreezer switched off, Animator kept enabled at normal speed, and restarted (Rebind) if no clip plays for 0.25 s. Each fix logs a CYBERTRACE warning so the real cause shows in the Console.
