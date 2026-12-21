# Chapter 5 setup and test: DEADLOCK - The Final Truth (+ epilogue)

## A. Downloads
Nothing new. Chapter 5 reuses Alex, Marcus (Characters > 10 from Chapter 4) and the Chapter 3 fight animations.
The gunshot sound and the 18 new voice lines are in this zip (`Assets/Audio/SFX`, `Assets/Audio/Voice`).

## B. Build (any scene open)
1. Unzip over the project (replace files). Wait for Unity to compile.
2. **CYBERTRACE > Build AI Lab (Chapter 5)**. It:
   - creates the Chapter 5 evidence (E11 to E14) and dialogues,
   - builds `Assets/Scenes/Levels/AILab.unity` (entry corridor, AI laboratory, AI core, central terminal, server archive,
     Adrian's cabinet, purge console, security locker) and adds it to Build Settings,
   - opens Headquarters, adds the **Epilogue** (police lights + final walk) and saves it.
3. **Ctrl+S**, then **Window > Rendering > Lighting > Generate Lighting** in AILab. Wait for it to finish before pressing Play.
4. Open **Headquarters** and Generate Lighting there too (only needed once, for the police lights).
5. If Marcus shows as a capsule: set him up first (Characters > 0 then 10), then **CYBERTRACE > Apply AI Lab Characters**.
6. Optional: **CYBERTRACE > Link Voice Lines** (the build already does this).

## C. Test Chapter 5 (AILab open, press Play)
Fast way: select **Gameplay > ChapterSequencer**, set **Test Start Chapter = 5**. You start with E01 to E10.
- [ ] "CHAPTER 5 / DEADLOCK: THE FINAL TRUTH", Alex's lines. The lab door behind you is locked
- [ ] West racks: **Server archive** console gives **E11 Contractor communication**
- [ ] **Central terminal**: puzzle "find the changed line" (6 config lines). Pick `export_target` gives **E12**
- [ ] Optional: Adrian's cabinet (east) gives **E13**, investigation archive (east) gives **E14**
- [ ] After E11 + E12: Marcus walks in, interrogation music, the confrontation
- [ ] Marcus runs to the purge console, alarm + siren. **Stop the purge on central terminal**: you have 30 seconds
      (countdown in the objective and puzzle title). Right line = purge stopped; let it run out = purge fails
- [ ] Fight (third person, same controls as Chapter 3). Get Marcus low and the fight stops. If Alex is knocked out, the fight restarts
- [ ] Final scene: Marcus shoves Alex, goes for the locker, Alex draws a pistol (camera pushes in), the last lines, gunshot with muzzle flash, blood, Marcus falls, blood pool, silence (Step 7m)
- [ ] Camera moves to the terminal: "ARCHIVE RECOVERED ... CASE CLOSED" (or "ARCHIVE CORRUPTED" if the purge failed)
- [ ] Epilogue cards (police, Victoria, Ethan, Olivia, contractor, Marcus), then Headquarters loads
- [ ] No red errors in the Console

**Endings** (from the story's ending table):
- Case Closed: purge stopped and all of E11 to E14 found.
- Incomplete: purge stopped but E13 or E14 missed.
- DEADLOCK Failure: the purge ran out.

## D. Test the epilogue (Headquarters open)
ChapterSequencer **Test Start Chapter = 6**. Police lights flash outside, Alex walks out, the phone message
"UNKNOWN SENDER: You stopped one operation. You haven't seen the whole system.", then "CYBERTRACE: DEADLOCK" and "THE END".
Set Test Start Chapter back to **0** in both scenes when done.

**Full flow:** Test Start Chapter = 0 and **CYBERTRACE > Delete Save Game** (new menu), then Play in Headquarters.
Ch1, Ch2 (HQ) > Ch3 (ServerRoom) > Ch4 (HQ) > Ch5 (AILab) > Epilogue (HQ).

## E. Common problems
- **Lag in AILab**: lighting not generated yet (step B3).
- **Marcus is a capsule**: step B5.
- **Epilogue does not play**: it only runs after Chapter 5 is finished (flag `ch5_complete`) or with Test Start Chapter = 6.
- **"Build Headquarters first for the epilogue" in the Console**: the HQ scene was not found. Build it, then rebuild AILab.

## F. Text written by Claude (please check)
E11 to E14 descriptions and the short "connecting" lines (intro, each evidence reaction, purge lines, epilogue cards) were
written by Claude to fit the story. The confrontation, struggle and final lines are from your story doc, word for word.
Edit them in `Assets/Data/Evidence` and `Assets/Data/Dialogue` (DLG_Ch5_*). Then run Tools/VoiceGen again for new voices.

## G. Step 7c fixes (objective marker, Marcus, turning)
- **Objective marker** (all chapters): a teal diamond with the distance sits on the next person, computer, door or exit.
  Off-screen, it moves to the screen edge with an arrow. It hides while a menu or dialogue is open and when you are within 2 m.
  Nothing to set up: it appears in every scene that has the HUD.
- **Marcus invisible**: Marcus only walks in after **E11 and E12** are found (follow the marker). If he still can't be seen,
  the Console now says why. Fix: select Marcus's `.fbx`, Characters > 0 then 10, open AILab, **CYBERTRACE > Apply AI Lab Characters**, Ctrl+S.
- **Turning in fights**: Alex only locks on to the enemy when within 3.5 m. Further away you can run and turn freely.

## H. Step 7d fixes (furniture in the lab, Marcus at the door, keyboards, workers)
- **HQ furniture in the AI Lab** (chairs, cups on the floor): the Characters menus re-dressed whatever scene was open.
  Now only Headquarters is ever dressed. Clean the lab once: **CYBERTRACE > Build AI Lab (Chapter 5)** > Rebuild, Ctrl+S, Generate Lighting.
- **Marcus stuck at the door**: he now walks straight through the doorway first, then to his spot.
- **Keyboards**: if the HQ_Dressing "Keyboard" slot is empty, Apply Polish / Characters > 11 fill it with a modelled keyboard + mouse,
  placed on every IT and research desk.
- **Workers all the same**: Characters > 11 now accepts the **Workers folder** itself (select the folder, run 11). It skips main characters
  and copies of the same Rocketbox person, and a popup lists who was used. 7 different people = nobody repeats.

## I. Step 7m fixes (Marcus's legs, gun ending, camera, music)

What changed:
- **Marcus's legs**: he no longer "walks on the spot" when he stops (e.g. at the purge console). `EnemyAI` now updates the Speed
  parameter every frame so it really reaches 0.
- **Ending on screen** (user request, replaces the black cut-away): Alex draws a pistol (Poly Haven "Service Pistol", CC0) and aims
  with Animator IK (`AimPose.cs`), muzzle flash light, blood spray particles and a spreading blood pool (`ShotEffects.cs`).
- **More Alex camera shots**: slow orbit around Alex at the start, shot / reverse-shot on each line in the confrontation, low push-in
  when he draws, over-the-shoulder for the shot, close-ups on Marcus down and on Alex after.
- **Music**: all 6 tracks replaced with darker, creepier CC0 mystery tracks (list in `Assets/Audio/LICENSE.txt`). Same file names,
  so no menu needs to be run for the music.

Steps:
1. Unzip `Step7m_GunEnding_Music.zip` into the project folder, choose **Replace**.
2. Wait for Unity to compile and import (the pistol and music re-import).
3. **CYBERTRACE > Build AI Lab (Chapter 5)**, choose **Rebuild** (makes `PH_PistolHeld`, the blood materials and turns on IK Pass on Alex).
4. Ctrl+S, then **Window > Rendering > Lighting > Generate Lighting**, wait until it ends.
5. ChapterSequencer > Test Start Chapter = 5, Play, and play to the end.

Check:
- [ ] Marcus stands still at the purge console (legs not moving).
- [ ] The pistol is in Alex's right hand, pointing at Marcus (not sideways or backwards).
- [ ] Flash + gunshot, red spray from Marcus's chest, he falls, a dark red pool spreads under him.
- [ ] The music sounds darker in every chapter (calm office, investigation, tension, fight, interrogation, reveal).

If the pistol points the wrong way or sits off the hand: tell us with a screenshot (its orientation is worked out from the model).
If the pool is not visible: check `Assets/Art/VFX/blood_pool.png` exists (unzip with Replace) and rebuild the lab.

## J. Step 7n fixes (Marcus jitter, lip-sync)

What changed:
- **Marcus jitter**: three causes fixed. (1) The Mixamo walk had its forward motion "baked into the pose", so a walk that is not
  "In Place" slid forward and snapped back every step. Walk/run clips are now re-imported with that off (only those files).
  (2) He moved after the cameras each frame; now he moves before them. (3) He pushed into furniture when a point was
  blocked; now he stops if he is stuck, turns before walking, slows down at the end, and walks at the speed of the animation.
- **Lip-sync** (all chapters, no setup): while a character speaks, their mouth opens and closes with the loudness of their voice.
  It uses a mouth blend shape if the model has one, otherwise the jaw bone (Rocketbox models have one).

Steps:
1. Unzip `Step7n_Jitter_LipSync.zip` into the project folder, choose **Replace**. Wait for Unity to compile.
2. **CYBERTRACE > Build AI Lab (Chapter 5)**, choose **Rebuild** (this also re-imports the walk/run animations once). Ctrl+S.
3. Generate Lighting, wait. Test Start Chapter = 5, Play.

Check:
- [ ] Marcus walks in smoothly through the door, to the purge console and toward the locker (no shaking, no sliding).
- [ ] When Marcus, Alex (in the cinematic shots) or Ethan/Olivia/Victoria speak, their mouth moves with the voice and closes after.
- If a mouth does not move, look in the Console for a line starting with "CYBERTRACE lip-sync:" and send it to us.

## K. Step 7o fixes (crime scene furniture, blood colour)

What changed:
- **CEO office (crime scene)**: your HQ_Dressing profile had no desk, sofa, coffee table, shelves or cabinet, so the room was
  bare and the monitor and keyboard floated over Adrian's body. Empty slots now get free Poly Haven (CC0) furniture in the CEO
  office only (a prefab you assign yourself still wins). Monitor, keyboard, lamp and papers sit on the desk's real top, and are
  left out if there is no desk.
- **Blood**: now a clear blood red (spray and pool). The spray was almost black because its colour was multiplied twice.

Steps:
1. Unzip `Step7o_CrimeScene_BloodRed.zip`, choose **Replace**, wait for Unity to import.
2. Open **Headquarters**, run **CYBERTRACE > Apply HQ Dressing**, Ctrl+S, Generate Lighting.
3. Open **AILab**, run **CYBERTRACE > Build AI Lab (Chapter 5)** > **Rebuild** (new blood material), Ctrl+S, Generate Lighting.

Check:
- [ ] CEO office: desk with the monitor on it, sofa + coffee table (tea set on it), shelves and a cabinet on the west wall.
- [ ] Chapter 5 ending: the blood is bright red.
- If a piece of furniture faces the wall, send a screenshot (its front is worked out from the model).

## L. Step 7p fixes (Marcus's stance and facing)

- Marcus used his boxing stance (fists up, body turned sideways) all the time. He now has his own controller (`AC_Marcus`):
  normal standing idle when he walks in, talks and starts the purge, fists up only during the fight (EnemyAI sets "Guard").
- After walking in he turns smoothly to Alex and keeps facing him for the whole conversation; at the purge console he turns
  to the console instead of snapping round.

Steps: unzip `Step7p_Marcus_Stance.zip` with **Replace**, open **AILab**, run **Build AI Lab (Chapter 5)** > **Rebuild**, Ctrl+S.
Check: Marcus stands normally and faces Alex while talking; fists only in the fight.

## M. Step 7q fix (Marcus T-pose)

- Marcus stood in a T-pose (so he slid when walking and didn't fall when shot): his model had no Animator Controller in Play mode
  ("Animator is not playing an AnimatorController"). `AC_Marcus` is now cleared and refilled instead of deleted and re-created,
  Build AI Lab checks the saved Marcus prefab and prints the result, and `EnemyAI` puts the controller back at runtime if missing.

Steps: unzip `Step7q_Marcus_TPose.zip` with **Replace**, open **AILab**, **Build AI Lab (Chapter 5)** > **Rebuild**, Ctrl+S.
In the Console you should see `CYBERTRACE: AC_Marcus built. Idle: ..., Walk: ...` and `CYBERTRACE: MarcusReed_Fighter OK`.
If a red CYBERTRACE line about Marcus appears instead, send a screenshot of it.

## N. Step 7r: full game in order + Marcus crash fix

- **Marcus crash** (the real T-pose cause): Build AI Lab stopped with "HQDressingProfile has been destroyed" right after making
  Marcus, so his animated model was never placed and the scene wasn't saved. The profile is now re-loaded before it's written.
- **Play the whole game**: new menu **CYBERTRACE > Set Up Full Game (Chapter 1 to The End)**. It turns off Test Start Chapter
  and Skip Intro in every scene, checks the links (Ch2 -> ServerRoom, Ch3 -> Headquarters, Ch4 -> AILab, Ch5 -> Headquarters
  for the epilogue), puts Headquarters, ServerRoom, AILab first in Build Settings, deletes the old save and opens Headquarters.
- When a scene is loaded from the previous chapter, it always continues from the save (a leftover Test Start Chapter can't
  break the order any more).
- LipSync warning (FindObjectsSortMode is obsolete) fixed.

Steps:
1. Unzip `Step7r_FullGame.zip` with **Replace**, wait for Unity to compile.
2. Open **AILab**, run **Build AI Lab (Chapter 5)** > **Rebuild**. The Console must show `MarcusReed_Fighter OK` and **no** red
   "has been destroyed" error. Ctrl+S, Generate Lighting.
3. Run **CYBERTRACE > Set Up Full Game (Chapter 1 to The End)**. Read the window: every line should be [OK].
4. Press **Play** in Headquarters and play: Chapter 1, 2, then the Server Room (3), back to HQ (4), the AI Lab (5), the epilogue
   and THE END. Each new scene loads by itself.

For testing one chapter again later: set Test Start Chapter on that scene's ChapterSequencer, and run the menu again before a
full play-through.

## O. Step 7s: conversation camera in every chapter

- Every face-to-face conversation (Alex questioning the receptionist, guard, Ethan, Olivia, Victoria, Marcus...) now uses
  shot / reverse shot: when the other person speaks, the camera looks at them over Alex's shoulder; when Alex speaks, it looks
  at Alex over their shoulder. The camera glides between the two. The person turns to face Alex when the talk starts.
- After the conversation it goes back to your normal first/third-person view.
- It stays out of the way in cutscenes that already have their own camera, for phone calls / recorded messages, and when Alex
  talks to himself. No setup: `ConversationCamera` is added by the dialogue box (like lip-sync).

Steps: unzip `Step7s_ConversationCamera.zip` with **Replace**, wait for Unity to compile, press Play and talk to someone.

## P. Step 7t: conversation framing, tea set

- At the start of a conversation Alex now turns to face the person (he could be looking away after walking in).
- When the two are far apart (e.g. across the reception desk), the camera uses a closer shot in front of the speaker instead of
  an over-the-shoulder shot that showed them tiny.
- The full tea set (cups, pot and saucers standing in a row) is replaced by two cups on the CEO coffee table and removed from
  the meeting tables.

Steps: unzip `Step7t_Conversation_TeaSet.zip` with **Replace**. Open **Headquarters**, run **CYBERTRACE > Apply HQ Dressing**,
Ctrl+S. Then **Set Up Full Game** and Play.

## Q. Step 7v: Chapter 3 attacker movement

- The attacker now gets the same fixes as Marcus: his own controller (`AC_AttackerCalm`, prefab `Attacker_Fighter`) with a normal
  standing idle when he walks in and talks, and fists up only in the fight. Before, the boxing idle (feet shuffling) played the
  whole time, so his legs moved while he stood. Walking uses the smooth movement from Step 7n.

Steps: unzip `Step7v_Attacker.zip` with **Replace**. Open **ServerRoom**, run **CYBERTRACE > Apply Server Room Characters**, Ctrl+S.
In the Console: `CYBERTRACE: Attacker_Fighter OK`. Then Test Start Chapter 3 (or Set Up Full Game) and Play.

## R. Step 7w: people look alive, typists on their chairs

- **Standing story characters** (Ethan, Olivia, Victoria, Marcus in Chapter 4, the receptionist and guard...) no longer stand like
  statues: they turn to face Alex when he walks up, their head follows him, they glance around now and then, and their arms
  hang relaxed (elbows a little bent). Each one's idle runs at its own speed. Added automatically (`NpcLife`), no setup.
- **Optional, makes it much better** (free on mixamo.com, *Without Skin*, FBX, into `Assets/Animations/Mixamo`):
  `Talking.fbx` (they gesture while they speak) and 2-3 extra standing idles, e.g. `Weight Shift.fbx`, `Thinking.fbx`,
  `Breathing Idle.fbx`, `Bored.fbx` (any file with "Idle" in the name also works). People switch to these now and then.
  Search those names on Mixamo; exact names there may differ slightly, just keep the file name.
- **Typists** floating in front of their chair: when the game starts, each seated person's real hip position is measured and the
  body is moved onto the chair seat (`SeatSnap`).
- Chapter 3 attacker fix from Step 7v is included.

Steps: unzip `Step7w_AliveNPCs_Seating.zip` with **Replace**. (Optional: put the Mixamo files above in place first.)
Open **Headquarters**, run **CYBERTRACE > Apply HQ Dressing**, Ctrl+S. Console: `CYBERTRACE: AC_NPC_Idle ready. ...`
(it lists Talking and how many extra idles it found). Open **ServerRoom**, run **CYBERTRACE > Apply Server Room Characters**,
Ctrl+S. Then **Set Up Full Game** and Play.

## S. Step 7x: crime scene after Chapter 1, cups, CEO sofa

- **Adrian's body** is only in his office during Chapter 1. From Chapter 2 on it is gone (the crime tape stays).
- **Cups**: the boardroom/conference cups and notepad sit well inside the table edge and are only placed where the table
  really is (one was floating past the edge). In the executive archive the cup and stationery are in front of the records
  screen, not behind it.
- **CEO office sofa** faced the wall: after placing it, the model is checked (backrest side) and turned to face into the room.

Steps: unzip `Step7x_Body_Cups_Sofa.zip` with **Replace** (includes Step 7w). Open **Headquarters**, run
**CYBERTRACE > Apply HQ Dressing**, Ctrl+S. Then **Set Up Full Game** and Play.

## T. Step 7y: natural walking legs

- Walking characters (Marcus, the attacker) had tilted, splayed legs. Two causes, both fixed:
  1. While turning or slowing down they played a **mix of the idle and the walk** (short shuffling steps, legs apart). Now they
     turn on the spot with the idle, then walk with the full walk clip, at the speed the clip's own feet move (no sliding).
  2. **Foot IK** is now on in every character controller: Mixamo clips are made for a different body than the Rocketbox people,
     and Foot IK puts the feet where the clip's feet were, so the legs line up.

Steps: unzip `Step7y_WalkingLegs.zip` with **Replace** (includes 7w and 7x). Run **Apply HQ Dressing** (Headquarters),
**Apply Server Room Characters** (ServerRoom) and **Apply AI Lab Characters** (AILab), Ctrl+S after each. Then Set Up Full Game, Play.

## U. Step 7z: Alex stuck in his model pose (arms out)

- Cause: every "Apply ... Characters / Dressing" menu deleted Alex's animation controller (`AC_Alex`) and made a new one.
  The new file has a new ID, so the scenes applied *earlier* lost their link and Alex stood in his model pose there.
  Now the controller (and every other character controller) is cleared and refilled in place, so all scenes keep the link.
- If it ever happens again the Console now says so in red: `Alex's model has no Animator Controller`.

Steps: unzip `Step7z_AlexPose.zip` with **Replace** (includes 7w-7y). Then run all three once more, Ctrl+S after each:
**Apply HQ Dressing** (Headquarters), **Apply Server Room Characters** (ServerRoom), **Apply AI Lab Characters** (AILab).
Then Set Up Full Game and Play.
