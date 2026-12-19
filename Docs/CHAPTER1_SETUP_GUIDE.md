# Chapter 1 setup guide
Follow in order. Total: about 1–2 hours, mostly downloads and the lighting bake.

## A. Update the scripts
1. Close Unity. Delete your project's `Assets/Scripts` folder, then copy in the new `Assets/Scripts` from the zip.
2. Open Unity and wait for it to compile. The Console should have **no red errors**. Send me any you see.

## B. Download and import assets (all free)
**1. Rocketbox characters** (github.com/microsoft/Microsoft-Rocketbox, MIT licence)
- The full repo is very large, so download only the 4 characters you need:
  ```
  git clone --filter=blob:none --sparse https://github.com/microsoft/Microsoft-Rocketbox
  cd Microsoft-Rocketbox
  git sparse-checkout set Assets/Avatars/Adults/<Folder1> Assets/Avatars/Adults/<Folder2> Assets/Avatars/Adults/<Folder3> Assets/Avatars/Adults/<Folder4>
  ```
  Browse `Assets/Avatars/Adults` on GitHub first to pick folder names (the names describe the outfit).
- On GitHub, use the repo's file search (press `t`) to find **FixRocketboxMaxImport.cs**, download it, and put it in your project's `Assets/Editor/` folder **before** importing the characters. It fixes their materials.
- Then copy 4 avatar folders into `Assets/Art/Characters/Rocketbox/`:
  - **Alex**: young man, smart-casual
  - **Adrian Cross**: older man in a suit
  - **Receptionist**: woman, business outfit
  - **Security guard**: man in uniform or a dark suit

**2. Mixamo animations** (mixamo.com, free Adobe account)
- On any character, download: **Idle**, **Walking**, **Running**, **Picking Up**, **Dying**.
- Settings: Format **FBX for Unity**, Skin **Without Skin**. Tick **In Place** for Walking and Running.
- Rename the files to `Idle.fbx`, `Walking.fbx`, `Running.fbx`, `PickingUp.fbx`, `Dying.fbx` and put them in `Assets/Animations/Mixamo/`.

**3. Unity Asset Store furniture**
- Search for and click "Add to My Assets" on **Office Pack Free** (by nappin) and **Free Sci-Fi Office Pack** (by Terresquall).
- In Unity: Window > Package Manager > **My Assets** > Download > Import.
- If materials look **pink**: Window > Rendering > Render Pipeline Converter > Built-in to URP > tick Material Upgrade > Initialize And Convert.

**4. Poly Haven textures + city sky** (polyhaven.com, CC0)
- Textures (2K, JPG): a polished **marble** floor, a dark **carpet/fabric**, a **wood floor**, **concrete** (outside), a smooth **plaster** wall.
  - Put each in its own folder in `Assets/Art/Textures/` (e.g. `Assets/Art/Textures/Marble/`).
  - Select the folder in Unity and click **CYBERTRACE > Make Material From Selected Texture Folder**.
- HDRI (2K, .hdr): a city view (search "city" or "rooftop"). Put it in `Assets/Art/Textures/HDRI/`.

**5. Sounds** (freesound.org or pixabay.com/sound-effects)
- An office ambience loop, a notification beep and a soft UI click, in `Assets/Audio/`.

## C. Build the level
1. **CYBERTRACE > Build Headquarters (Chapter 1)**. The **HQ_Dressing** profile gets selected in the Inspector.
2. Fill the profile: drag in your materials, the HDRI, sounds and furniture prefabs (desk, chairs, sofa, plants, monitor, bookshelf...). Leave empty anything you don't have.
3. Run **Build Headquarters** again, so it uses the materials, sky and sounds.
4. Characters: select each Rocketbox model (the `.fbx` in its folder) in the Project window, then use:
   - **CYBERTRACE > Characters > 2. Set Up Alex (Player)**
   - **3. Set Up Receptionist**, **4. Set Up Security Guard**, **5. Set Up Adrian Cross (Body)**

   They're placed in the scene automatically.
5. If a piece of furniture faces the wrong way, rotate it in the Scene, or tell me its name.
6. **Save** the scene (Ctrl+S).
7. Lighting: Window > Rendering > **Lighting** > click New Lighting Settings if asked > **Generate Lighting**. This takes a few minutes.

## D. Test (press Play)
- [ ] Black screen, then Adrian's message "decrypts", glitches out, then URGENT INVESTIGATION REQUEST
- [ ] Third-person shot of Alex walking in, then a smooth blend into first person
- [ ] Receptionist dialogue (E / Space to continue), then an objective appears top-left
- [ ] Security checkpoint: **Use security terminal**, open the access log, and **E03** is collected
- [ ] CEO office: **E02** note on the desk, **E05** broken glass on the floor, **E01** "Search desk drawer" (behind the desk), **E04** login history on the computer
- [ ] **Tab** opens the journal with every collected clue
- [ ] Computer > **USB: A.C. BACKUP** opens after E01. Read it, press Tab, and Alex's ending lines play, then "Chapter 1 complete"
- [ ] No red errors in the Console

Tip: to test faster, select **Gameplay > ChapterOneDirector** and tick **Skip Intro**.
