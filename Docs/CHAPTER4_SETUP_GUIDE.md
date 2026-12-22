# Chapter 4 setup and test: The Betrayal (+ situation-based music)

## A. Downloads (free)
1. **Three Rocketbox characters** (github.com/microsoft/Microsoft-Rocketbox, MIT). Put each in its own folder under
   `Assets/Art/Characters/Rocketbox/` (like Alex), with its `Export` and `Textures` folders:
   - **Victoria Hayes** (CTO, 39): a business woman, e.g. `Business_Female_01`
   - **Olivia Park** (junior developer, 24): a young casual woman, e.g. one of the `Female_Adult_` models
   - **Marcus Reed** (CFO, 45): an older business man, e.g. `Business_Male_01`
   Any Rocketbox model works; these are suggestions.
2. **Music**: nothing to download. The six mood tracks are in `Assets/Audio/Music/` (in this zip and the repo).

## B. Build (Headquarters open)
1. **CYBERTRACE > Add Chapter 4 To Open Headquarters**. It adds the conference room and boardroom doors, the executive archive,
   the suspects' spots and Chapter 4, saves, and also tells the ServerRoom to return to Headquarters after Chapter 3.
   (A full **Build Headquarters (Chapters 1, 2, 4)** does the same from scratch.)
2. For each new character: select its `.fbx`, **Characters > 0** (Humanoid), then
   **8** Victoria, **9** Olivia, **10** Marcus. They appear in the scene straight away.
3. **CYBERTRACE > Install Music (All Scenes)**. It adds the MusicManager to Headquarters and ServerRoom and saves both.
4. **Ctrl+S**, then **Window > Rendering > Lighting > Generate Lighting** (new room).

## C. Test (press Play)
Fast way: select the child **Gameplay > ChapterSequencer** (NOT the Gameplay object), set **Test Start Chapter = 4**.
You start in the corridor with E01 to E08. Set it back to **0** when done.
- [ ] "CHAPTER 4 / THE BETRAYAL", then Alex's lines. Music: investigation
- [ ] IT department: **Question Ethan**. Music changes to the ticking interrogation track while you talk
- [ ] Research office computer: **Recycle store: deleted project files** gives **E09**
- [ ] The **Conference room** door (corridor, right side) opens. Question **Victoria**: she denies it.
      **Show evidence**: wrong clue = "nothing to do with me", **E09** = she admits
- [ ] IT department: question **Olivia** (backdoor, USB, contractor)
- [ ] The **Executive boardroom** door opens. Question **Marcus**, then show him **E08 Contractor access card**.
      He ends the interview and the screen fades: he is gone
- [ ] Boardroom back wall: **Use access card on executive archive**. Records terminal >
      **Restricted ledger: external payments** gives **E10**. Music: reveal
- [ ] Alex's lines about the AI laboratory, then "CHAPTER 4 COMPLETE", then "To be continued" (Chapter 5 comes next)
- [ ] No red errors in the Console

**Full flow:** Test Start Chapter = 0. Chapter 1, Chapter 2, then ServerRoom (Chapter 3), then back to Headquarters for Chapter 4.

## D. Music check (any chapter)
- Walking around: calm piano. After the first clue in Chapter 1: investigation.
- Any puzzle screen (cipher, login records): tension. Any computer: investigation.
- Chapter 3 alarm: tension. The fight: combat. Interviews: interrogation. Chapter endings: reveal.
- Changes fade over 2 seconds. Volumes: select **GameSystems > Music Manager** (per mood + master).

## E. If something is off
- **A suspect is invisible**: run their Characters menu (8, 9 or 10) with Headquarters open. The interview still works without a model.
- **ServerRoom doesn't go back to Headquarters**: run **Add Chapter 4 To Open Headquarters** once (it fixes the link), and check both scenes are in File > Build Profiles > Scene List.
- **No music**: run **Install Music (All Scenes)**. The report in the Console lists any missing file.
