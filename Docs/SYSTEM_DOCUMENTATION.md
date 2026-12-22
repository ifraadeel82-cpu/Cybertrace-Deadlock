# SYSTEM DOCUMENTATION

## Player object (built by CYBERTRACE > Build Test Scene)
```
Player (tag: Player)
├─ CharacterController   height 1.8, radius 0.4, center (0, 0.9, 0)
├─ PlayerInputHandler    reads all controls
├─ PlayerLook            yaw/pitch → CameraTarget
├─ CameraManager         turns FP or TP camera on
├─ PlayerMovement        moves the CharacterController
├─ Body (capsule)        placeholder for Alex's model
└─ CameraTarget          empty, at eye height (1.65)
Main Camera              Camera + CinemachineBrain (blend: Ease In Out, 0.8 s)
FP_Camera                CinemachineCamera + Hard Lock To Target + Rotate With Follow Target
TP_Camera                CinemachineCamera + Third Person Follow (distance 3, avoid obstacles on)
UI_Canvas                Canvas Scaler 1920x1080, crosshair, hint, PausePanel, PauseMenu script
EventSystem              Input System UI Input Module
```

## How the scripts talk
- `PlayerInputHandler` is read by everyone. It never calls other scripts.
- `PlayerLook` → reads input → rotates `CameraTarget` → **both** cameras follow it.
- `PlayerMovement` → reads input, `PlayerLook.Yaw` (which way is forward) and `CameraManager.CurrentView` (how to turn the body).
- `CameraManager.SetView()` → enables one CinemachineCamera, disables the other → Brain blends.
- `PauseMenu` → `Time.timeScale = 0`, `input.SetGameplayEnabled(false)`, shows cursor.

## Controls
| Action | Keyboard/Mouse | Gamepad / future touch |
|---|---|---|
| Move | WASD | Left stick |
| Look | Mouse | Right stick |
| Run | Left Shift | Left stick press |
| Jump | Space | South button |
| Interact | E | West button |
| Punch | Left mouse | Right trigger |
| Block | Right mouse | Left trigger |
| Dodge | Q | East button |
| Evidence | Tab | Select |
| Pause | Esc | Start |
| Switch view (test) | V | D-pad up |

## Chapter 1 systems

### Menus and control (Core)
- `UIFocus`: static list of open menus. Any open means `PlayerControlGate` turns off gameplay controls and shows the cursor.
- `Objectives`: current objective text. `ObjectiveUI` displays it.
- `StoryFlags`: named story facts (e.g. `ch1_usb_email_read`).
- `SaveSystem`: `SaveData {chapter, evidenceIds, flags}` saved as JSON in `Application.persistentDataPath`.

### Interaction
- `PlayerInteractor` (on Player): raycast from the camera, 2.2 m reach. Finds an `Interactable`, shows the prompt, and E calls `Interact()`.
- `Interactable` (abstract): `actionLabel` + `displayName` form the prompt text. Subclasses: `EvidenceItem`, `DialogueTrigger`, `ComputerTerminal`.
- The Player is on the **Ignore Raycast** layer, so the ray never hits the player.

### Evidence
- `EvidenceData` assets in `Assets/Data/Evidence` (id, title, foundIn, summary, readableText, photo).
- `EvidenceManager` (GameSystems object): collected list, `EvidenceCollected` event, save/load by ID.
- `EvidenceItem`: E → `EvidenceInspectUI` → Collect → manager → notification + journal.

### Dialogue and computers
- `DialogueData` assets in `Assets/Data/Dialogue`. `DialogueUI.Play()` / `PlayAndWait()`.
- `ComputerTerminal` holds `TerminalEntry` items: content, optional lock (`requiresEvidenceId`), optional evidence (`grantsEvidence`), optional flag (`setsFlag`).

### UI (HUD_Canvas)
Each UI script builds its own layout in `Awake()` with `UIFactory`, so there are no references to forget.
Order (bottom to top): Objective, Prompt, Notifications, Inspect, Journal, Computer, CipherPuzzle, LogPuzzle, Dialogue, Fader, CinematicText.

### Chapter flow (`ChapterOneDirector`)
1. Opening message (decrypt + glitch) → 2. Arrival (third-person `Cam_Arrival`, scripted walk) → 3. Receptionist dialogue
→ 4. Wait for E01–E05 → 5. Wait for USB flag → 6. Ending lines, fade, save (chapter 2).

### Character animation
- `AC_Alex` controller: Locomotion blend tree on **Speed** (0 idle, 2.5 walk, 5 run), Any State → Interact on the **Interact** trigger.
- `PlayerAnimator` sends `PlayerMovement.CurrentSpeed` to the Animator. Root motion is off; the script moves the character.
- In first person the body renders **shadows only** (`CameraManager`), so you see your shadow but not the inside of your head.

## Environment assets (Step 2)
- **Import rules** (`AssetImportRules`, an AssetPostprocessor): `_nor_gl` = normal map, `_rough/_ao` = linear, `.hdr` = no mipmaps + clamp V, `Audio/Ambience` = streamed Vorbis, `Audio/UI|SFX` = decompress on load.
- **Materials**: `EditorUtil.CreateMaterialFromTextureFolder(folder, name, SurfaceSettings, updateExisting)` builds URP Lit (base, normal, AO, smoothness, tint, tiling). The menu item and the installer both use it.
- **Real-world tiling**: `BoxUVMapper` swaps the cube mesh of textured boxes for a cached box mesh (`Assets/Art/Generated/Meshes`) with UVs in metres + lightmap UVs. Tiling 1 = 1 repeat per metre.
- **Sky**: `M_HQ_Sky` (Skybox/Panoramic, latitude-longitude) with the HDRI; ambient light and reflections come from the sky.
- **Audio**: `Audio_OfficeAmbience` (2D loop, volume 0.25) · `NotificationUI.sound` (evidence pop-ups) · `ChapterOneDirector.notificationSound` (story messages) · `UIAudio.clickSound` (every button with `UIClickSound`).

## Chapter 2 systems (Step 3)
- **Chapters:** `ChapterSequencer` (Gameplay) runs `ChapterOneDirector` then `ChapterTwoDirector`. **Test Start Chapter** = 2 skips to Chapter 2 (gives E01–E05 + Chapter 1 flags). Continue from save uses `ChapterSequencer.ContinueFromSave`.
- **UIFocus:** ordered stack. `IsTop(owner)` = only the top menu reads keys.
- **StoryDoor:** `unlockFlag` (IT: `ch1_complete`, research: `ch2_research_unlocked`), panel slides by `openOffset`.
- **ScriptedInteractable:** prompt + action set by code (`SetAction`, `ClearAction`). Used for Ethan.
- **Present evidence:** `JournalUI.OpenForPresent(question, callback)`; callback gets the clue or null.
- **TerminalEntry extras:** `requiresFlag`, `puzzleId` (raises `ComputerUI.PuzzleRequested`; solved flag = `puzzle_<id>_solved`), `intrusionText` + `intrusionSetsFlag` (red takeover message).
- **Puzzles:** `CipherPuzzleUI.Open(encrypted, answer, hint, onSolved)`: typed answer (case/spaces ignored), letter wheel helper. `LogPuzzleUI.Open(title, question, rows, correctRow, wrongHint, onSolved)`.
- **Chapter 2 flags:** `ch2_ethan_refused`, `ch2_ethan_agreed`, `puzzle_ch2_caesar_solved`, `puzzle_ch2_logs_solved`, `ch2_research_unlocked`, `ch2_intrusion_seen`, `ch2_ethan_confronted`, `ch2_complete`. Save: chapter 3.

## Chapter 3 systems (Step 4)
- **Health:** `maxHealth`, `TakeDamage()`, `ResetHealth()`, events `Changed(0..1)`, `Damaged(amount)`, `Died`.
- **PlayerCombat** (on Player, inactive until `BeginCombat(enemy)`): punch 14 dmg / 1.35 m reach, block = 20% damage when facing, dodge 2.6 m in 0.3 s (no damage), stun 0.35 s. Animator: `Punch`, `Dodge`, `Hit` triggers, `Block`, `KnockedOut` bools.
- **EnemyAI:** detect 8 m, speed 2.4, punch 12 dmg after 0.55 s wind-up, retreats after 3 hits in a row. `Engage()`, `WalkTo()`, `ResetTo()`. Animator: `Speed`, `Punch`, `Hit`, `KnockedOut`.
- **CombatHUD:** `Show(playerHealth, enemy, name)`, `Hide()`.
- **FacilityAlarm:** `Flicker(seconds)`, `SetAlarm(on)`, `SetSirenVolume()`, `RestoreLights()`.
- **StoryDoor:** `Open()`, `CloseAndLock()`, `startOpen`.
- **ChapterSequencer:** `nextSceneName` (Headquarters → ServerRoom). Play in a scene starts its first chapter.
- **Chapter 3 flags:** `ch3_access_records_read`, `ch3_devices_seen`, `ch3_recovery_started`, `ch3_attacker_down`, `ch3_recording_heard`, `ch3_exit_reached`, `ch3_complete`. Save: chapter 4.

## Chapter 4 + music systems (Step 5)
- **MusicManager** (`Core/MusicManager.cs`, on GameSystems): one looping track per mood (Calm, Investigation, Tension, Combat,
  Interrogation, Reveal), two AudioSources crossfading over 2 s (unscaled time, keeps playing in the pause menu).
  - Base mood: set by the chapter scripts (`MusicManager.SetBase`).
  - Overlays win while they last (`Push(owner, mood)` / `Pop(owner)`): PlayerCombat (Combat), FacilityAlarm (Tension),
    Chapter 4 interviews (Interrogation), the Chapter 2 hacker message (Tension).
  - Open menus that implement `IMusicMoodSource` are overlays automatically: puzzle screens = Tension, computers = Investigation.
  - `UIFocus.OwnersChanged` tells the MusicManager when a menu opens or closes.
- **Editor**: `MusicInstaller` (menu Install Music (All Scenes)); every scene builder adds the MusicManager too.
- **ChapterFourDirector**: Ethan -> E09 -> Victoria (present E09) -> Olivia -> Marcus (present E08) -> archive -> E10 -> save chapter 5.
- **ChapterDirector.sceneAfter**: the scene to load when a chapter ends (Chapter 2 -> ServerRoom, Chapter 3 -> Headquarters,
  Chapter 4 -> AILab later). `ChapterSequencer` runs the scene's chapters in number order and follows `sceneAfter`.
- **Editor**: `HeadquartersChapter4Builder` (menu Add Chapter 4 To Open Headquarters), Characters menus 8 to 10, Create Chapter 4 Story Data.

## Polish systems (Step 6)
- `DialogueLine.voice` (AudioClip) -> `DialogueUI.PlayVoice` (2D AudioSource, skipped lines stop their clip) -> `MusicManager.Duck(owner, on)`.
- `VoiceLinker` (Editor): **CYBERTRACE > Link Voice Lines**; also run by every Create Story Data menu and by Apply Polish.
  Clips: `Assets/Audio/Voice/VO_<Speaker>_<fnv1a8>.ogg`, made by `Tools/VoiceGen/generate_voices.py` (Piper TTS, cast in `voices.json`).
- `PolishTool` (Editor): **Apply Polish (All Scenes)**. `ApplyPolishDressing` runs at the end of `ApplyDressing` (props, office workers,
  seated Olivia/Victoria/Marcus by moving their NPC spot to a seat); `TuneOpenScene` (mood light intensities by light name, `DarkZones`
  local volumes using `PP_DarkZone`, PlayerMovement speeds, TP camera damping, PerformanceGuard) runs from ApplyDressing and the ServerRoom builder.
- HQ_Dressing profile: new slots `officeWorkers[]`, `oliviaSeated`, `victoriaSeated`, `marcusSeated`, `coffeeCup`, `teaSet`, `notepads`,
  `stationery`, `binder`, `coffeeCart`, `wallClock`.
- `PerformanceGuard` (GameSystems): mobile 60 fps cap; shadows off on un-baked point/spot lights (keeps 2).
## Chapter 5 systems (Step 7)
- `ChapterFiveDirector` (AILab): coroutine stages Intro > Evidence loop (E11 + E12 required, E13/E14 optional) > MarcusArrives >
  Purge (timed `LogPuzzleUI`, 30 s, sets `ch5_purge_failed` on timeout) > Fight (`PlayerCombat` / `EnemyAI`, ends at 35% health) >
  FinalCinematic (cinematic camera, black screen + gunshot) > Ending (flag `ending_case_closed` / `ending_incomplete` /
  `ending_deadlock_failure`) > Epilogue cards > save chapter 6 > load Headquarters.
- `EpilogueDirector` (HQ, chapter 6): needs `ch5_complete`; police lights (`FlashingLight`), scripted walk, phone message, THE END, `game_complete`.
- `EnemyAI`: `HoldStill()` (stop and freeze for cutscenes), `KnockDown()` (to Down state), `PlayTrigger(name)`.
- `LogPuzzleUI.Open(title, question, rows, correct, wrongHint, solved, buttonText, solvedText)` + `SetTitle` (live countdown).
- Editor: `AILabBuilder` (Build AI Lab, Apply AI Lab Characters, Delete Save Game, `AddEpilogue` for HQ). HQ_Dressing slot `marcusFighter`.
