# Chapter 2 setup and test: The Encrypted Truth

No new downloads are needed. Ethan uses a Rocketbox character, like the others.

## A. Before you start
- In your `FixRocketboxMaxImport.cs`, Rocketbox models must import as **Human** (not Generic), or Mixamo animations can't play:
  `importer.animationType = ModelImporterAnimationType.Human;` and `importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;`
- Copy one more Rocketbox avatar folder into `Assets/Art/Characters/Rocketbox/` for **Ethan Cole** (a man in his 30s, casual IT clothes).

## B. Add Chapter 2 to the level
Pick one:
- **Rebuild everything:** **CYBERTRACE > Build Headquarters (Chapters 1, 2, 4)**, then **Install Environment Assets**. Your HQ_Dressing profile is kept, so furniture and characters come back.
- **Keep your scene:** open Headquarters, run **CYBERTRACE > Add Chapter 2 Rooms To Open Headquarters**.

Then:
1. Select Ethan's `.fbx` in the Project window, then **CYBERTRACE > Characters > 6. Set Up Ethan Cole**.
2. Optional: in the **HQ_Dressing** profile, fill **Office Desk**, **Server Rack**, **Whiteboard**. Run **Apply HQ Dressing**. Empty slots use the built-in desks/racks.
3. **Save** (Ctrl+S), then **Generate Lighting** again (new rooms).

## C. Test (press Play)
Fast way: select **Gameplay > ChapterSequencer**, set **Test Start Chapter = 2**. You start in the corridor with Chapter 1 evidence. Set it back to **0** when done.
- [ ] "CHAPTER 2 / THE ENCRYPTED TRUTH", then the IT department door (corridor, left side) is open
- [ ] Talk to Ethan: he refuses. The prompt changes to **Show evidence to Ethan**
- [ ] Show the wrong clue: he shrugs. Show **E01 Encrypted USB**: he agrees
- [ ] Ethan's workstation > **USB** entry opens the cipher screen. Type `THE ENEMY IS INSIDE` and press Enter. **E06** is collected
- [ ] **Admin login records**: flag the line from outside the network (`admin-ecole  185.220.101.7`)
- [ ] The research office door opens. Research terminal > **DEADLOCK configuration archive**: the red hacker message appears
- [ ] Talk to Ethan again: "I noticed something wrong weeks ago..."
- [ ] Security alert, then "CHAPTER 2 COMPLETE"
- [ ] No red errors in the Console

Normal play (Test Start Chapter = 0) runs Chapter 1 and goes straight into Chapter 2.
