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
- [ ] Final scene: Marcus shoves Alex, goes for the locker, the last lines, **cut to black + gunshot** (no gun is shown), silence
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
