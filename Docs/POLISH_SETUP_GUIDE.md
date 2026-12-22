# Polish setup (Step 6): voices, seated staff, desk props, darker mood, smoother movement

## 1. Copy the update
Unzip `Step6_Polish.zip` over your project (say **Yes** to replace). Wait for scripts to compile.

## 2. Download 3 Mixamo animations (free)
mixamo.com, no character selected (Y Bot is fine), **FBX for Unity, Without Skin**, put them in `Assets/Animations/Mixamo/`:
- **Typing** (seated typing at a desk) -> keep the file name `Typing.fbx`
- **Sitting Idle** -> rename to `Sitting Idle.fbx` if needed
- **Drinking** (standing, sipping from a cup) -> keep the file name `Drinking.fbx`

## 3. Office workers (people typing at the IT desks)
1. Download **7** extra Rocketbox people (not the main characters) into `Assets/Art/Characters/Rocketbox/Workers/`.
2. Click the Workers folder, type `t:Model` in the Project search box, Ctrl+click all 7 .fbx files.
3. **CYBERTRACE > Characters > 11. Add Selected Models As Office Workers**.
   People 1-5 type at the desks, people 6-7 stand by the coffee carts sipping coffee.
   (Fewer than 7 also works: some faces repeat.)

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
- [ ] Everyone seated sits ON a chair (if your HQ_Dressing "Office Chair" slot is empty, a Poly Haven armchair is used)
- [ ] Visitor armchairs: 2 in the reception waiting area, 1 beside Olivia's desk, 1 beside Ethan's desk
- [ ] Two people sip coffee by the coffee carts (reception and IT), cup in hand
- [ ] Cups, tea sets, notepads, pens and binders on desks and tables; coffee carts in reception and IT; a clock above the reception sofas
- [ ] Corridor, CEO office, research office, archive and server hall are darker and colder than reception
- [ ] Walking and running feel quicker; the camera follows without lag

## If something is off
- **A prop floats or sinks**: move it in the scene (it's under `Dressing`), or tell me which one.
- **Seated people float or sink in the chair**: select them and change Y a little (e.g. -0.05). They snap to the chair's seat
  height automatically, but every chair model is different.
- **The cup is a bit off the hand**: that's normal for different hand sizes; tell me and I'll adjust the grip.
- **No voices**: run **CYBERTRACE > Link Voice Lines**. Dialogue text you edited yourself has no voice (the clip matches the text).
- **Want a different voice for someone**: change the speaker number in `Tools/VoiceGen/voices.json` and ask me to regenerate.

## Files in this update
- `Editor/PolishTool.cs`: Apply Polish menu, props, seated people, dark zones, mood lights, movement tuning
- `Editor/VoiceLinker.cs`: Link Voice Lines menu
- `Gameplay/AnimatorRandomStart.cs`: people don't type in sync
- `Gameplay/HeldProp.cs`: keeps the coffee cup in the drinker's hand, tips it at the mouth
- `Core/PerformanceGuard.cs`: stops the shadow overload (the lag)
- `Core/MusicManager.cs`: music ducks under voices
- `UI/DialogueUI.cs`, `Gameplay/Dialogue/DialogueData.cs`: voice clip per line
- `Player/PlayerMovement.cs`, `Player/PlayerAnimator.cs`: faster, smoother movement
- `Assets/Audio/Voice/`: 69 voice lines. `Assets/Art/Props/PolyHaven/`: 6 Poly Haven models (CC0)
- `Tools/VoiceGen/`: the voice generator (not needed inside Unity)

## If people have no chair or the new workers don't appear
1. Stop Play mode (scene changes made while playing are lost when you stop).
2. Project search `t:Model`, click the **'Workers'** scope (not "In Assets"), Ctrl+A, **Characters > 11**.
3. **Ctrl+S**. The Console line "N office worker(s) and N coffee drinker(s) ... seated at the desks" confirms it.

## Step 7e: meeting table, seated suspects, different workers
1. Unzip (replace files). Open Headquarters.
2. **CYBERTRACE > Apply Polish (All Scenes)**. It makes the meeting table (if the Meeting Table slot is empty) and the keyboard,
   and seats everyone by measuring where their sitting clip puts the hips, so they land on the cushion.
3. Workers: **Characters > 12. Clear Office Workers**. Then click the **Workers folder** in the Project window and run **Characters > 11** once.
   The popup lists the people used. Running 11 again with one model ADDS that person (up to 7) instead of replacing everyone.
4. Ctrl+S, then Generate Lighting.

## Step 7h
Unzip (replace), open Headquarters, run **CYBERTRACE > Apply Polish (All Scenes)** (it saves the scenes), then Generate Lighting.
Check: Victoria and Marcus sit back from the table, Ethan sits beside his desk, coffee drinkers stand holding a cup.


## Step 8: office essentials, Marcus interrogation, night ending
1. Close Play mode. Unzip `Step8_Office_Meeting_Night.zip` into the project folder, choose **Replace all**.
2. Make sure `Assets/Animations/Mixamo/Sitting Idle.fbx` exists (Humanoid, Loop Time on). Alex needs it to sit opposite Marcus.
3. **CYBERTRACE > Apply Polish (All Scenes)** (re-makes the cup prefab, adds the new props, screens, seats).
4. **CYBERTRACE > Set Up Full Game**, then Play from Chapter 1 (or ChapterSequencer > Test Start Chapter 4 / 6).
Check: cups on saucers, CEO sofa faces the coffee table, phone on the reception desk, screens show pictures, Marcus sits and Alex
sits opposite under a lamp when you question him, the sky gets darker each chapter, and the ending is at night.

## Step 9: refinement pass
1. Close Play mode. Unzip `Step9_Refinement.zip` into the project folder, choose **Replace all**.
2. **CYBERTRACE > Apply Polish (All Scenes)** (re-makes the seated controllers, screens in all 3 scenes, the CCTV wall).
3. **CYBERTRACE > Set Up Full Game**, then Play.
4. If a character still stands in a stiff pose, copy the Console lines starting with `CYBERTRACE:` (the report lists your
   Mixamo files and which clips were chosen).
