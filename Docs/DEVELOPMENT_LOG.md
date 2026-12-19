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
