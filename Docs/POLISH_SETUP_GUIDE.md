# Polish setup (Step 6): voices, seated staff, desk props, darker mood, smoother movement

## 1. Copy the update
Unzip `Step6_Polish.zip` over your project (say **Yes** to replace). Wait for scripts to compile.

## 2. Download 2 Mixamo animations (free)
mixamo.com, no character selected (Y Bot is fine), **FBX for Unity, Without Skin**, put them in `Assets/Animations/Mixamo/`:
- **Typing** (seated typing at a desk) -> keep the file name `Typing.fbx`
- **Sitting Idle** -> rename to `Sitting Idle.fbx` if needed

## 3. Office workers (people typing at the IT desks)
1. In `Assets/Art/Characters/Rocketbox/`, Ctrl+click **2 to 5** people who are NOT already a main character
   (e.g. `Male_Adult_02`, `Female_Adult_03`, `Business_Male_04`).
2. **CYBERTRACE > Characters > 11. Add Selected Models As Office Workers**.

## 4. One click for everything else
**CYBERTRACE > Apply Polish (All Scenes)**. It updates Headquarters and ServerRoom, then shows a dialog.
The Console lists [OK] / [MISS] lines (MISS = something to download, the rest still works).

## 5. Bake, then play
Open Headquarters: **Window > Rendering > Lighting > Generate Lighting**. Wait until the progress bar at the
bottom right is gone, THEN press Play. Same for ServerRoom.
(Playing while it bakes is what made the game lag. Now it stays smooth anyway, just without some shadows.)

## What to check
- [ ] Every dialogue line is spoken (music gets quieter while someone talks). E / Space skips the line.
- [ ] 4 people typing at the IT desks, 1 in the research office; Olivia types at her desk (talk to her in Chapter 4)
- [ ] Victoria and Marcus sit at the meeting tables, facing the door
- [ ] Cups, tea sets, notepads, pens and binders on desks and tables; coffee carts in reception and IT; a clock above the reception sofas
- [ ] Corridor, CEO office, research office, archive and server hall are darker and colder than reception
- [ ] Walking and running feel quicker; the camera follows without lag

## If something is off
- **A prop floats or sinks**: move it in the scene (it's under `Dressing`), or tell me which one.
- **Seated people float or sink in the chair**: select them and change Y a little (e.g. -0.05).
- **No voices**: run **CYBERTRACE > Link Voice Lines**. Dialogue text you edited yourself has no voice (the clip matches the text).
- **Want a different voice for someone**: change the speaker number in `Tools/VoiceGen/voices.json` and ask me to regenerate.

## Files in this update
- `Editor/PolishTool.cs`: Apply Polish menu, props, seated people, dark zones, mood lights, movement tuning
- `Editor/VoiceLinker.cs`: Link Voice Lines menu
- `Gameplay/AnimatorRandomStart.cs`: people don't type in sync
- `Core/PerformanceGuard.cs`: stops the shadow overload (the lag)
- `Core/MusicManager.cs`: music ducks under voices
- `UI/DialogueUI.cs`, `Gameplay/Dialogue/DialogueData.cs`: voice clip per line
- `Player/PlayerMovement.cs`, `Player/PlayerAnimator.cs`: faster, smoother movement
- `Assets/Audio/Voice/`: 69 voice lines. `Assets/Art/Props/PolyHaven/`: 6 Poly Haven models (CC0)
- `Tools/VoiceGen/`: the voice generator (not needed inside Unity)
