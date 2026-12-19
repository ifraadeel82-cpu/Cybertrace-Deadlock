# Environment assets (Step 2): textures, city sky, sounds

Everything is already in the repo. You run **one menu** in Unity.

## What's included
| Use | Asset (all CC0) | Folder |
|---|---|---|
| Reception + checkpoint floor | Marble 01 (Poly Haven), polished, 1.5 m tiles | `Assets/Art/Textures/Marble/` |
| Corridor + meeting rooms | Dirty Carpet (Poly Haven), tinted navy | `Assets/Art/Textures/Carpet/` |
| CEO office floor | Wood Floor (Poly Haven) | `Assets/Art/Textures/WoodFloor/` |
| Outside plaza | Concrete Pavement (Poly Haven) | `Assets/Art/Textures/Concrete/` |
| Walls, navy accent walls, ceilings | White Stucco (Poly Haven), 3 tints | `Assets/Art/Textures/Plaster/` |
| Sky + ambient light | Canary Wharf HDRI, 2K .hdr (Poly Haven) | `Assets/Art/Textures/HDRI/` |
| Office ambience (61 s seamless loop) | Freesound #541117 by Chelly01 | `Assets/Audio/Ambience/` |
| Computer notification | Kenney Interface Sounds | `Assets/Audio/SFX/` |
| Soft UI click | Kenney Interface Sounds | `Assets/Audio/UI/` |

Each folder has a `LICENSE.txt` (source link, author, licence, file checksums).

## How to install (about 5 minutes + lighting bake)
1. Copy `Assets/Art`, `Assets/Audio` and `Assets/Scripts` from the repo into your Unity project (replace `Assets/Scripts`). If you pull with Git, run `git lfs pull` so you get the real images, not tiny text pointers.
2. Wait for Unity to import and compile. No red errors in the Console.
3. **CYBERTRACE > Install Environment Assets (Textures, Sky, Audio)**
   - Makes 7 materials, fills the `HQ_Dressing` profile, updates the Headquarters scene (no rebuild, your changes stay), sets the sky and connects the sounds.
   - The Console shows a check list: every line should say `[OK]`.
4. Click **Bake now** when asked (or later: Window > Rendering > Lighting > Generate Lighting).
5. Press Play and check below.

If a texture file is missing, the tool offers to download it from Poly Haven itself.

## Test
- [ ] Lobby floor is shiny marble tiles with reflections; tiles look life-size (not stretched)
- [ ] Corridor carpet is dark navy; CEO office has wood planks; walls are smooth white plaster
- [ ] City towers and sky are visible through the lobby glass and the CEO window
- [ ] Rooms are bright enough to read; no pink materials
- [ ] Soft office hum loops with no click or gap (listen for 1–2 minutes)
- [ ] Notification beep on the opening message and when evidence is collected
- [ ] Soft click on journal, computer and pause-menu buttons

## Tweaking
- Shine: select a material (e.g. `Marble/M_Marble`) > Smoothness.
- Texture size: material > Tiling. 1 = one repeat per metre.
- Sky: `Assets/Art/Materials/Generated/M_HQ_Sky` > Exposure (brightness), Rotation (which buildings face the window).
- Volumes: `Audio_OfficeAmbience` AudioSource (0.25), `UIAudio` on GameSystems (click 0.45), `Notifications` (0.6).

## How it works (short)
- `AssetImportRules`: import settings by file name (normal maps, linear data, HDRI no mipmaps, streamed ambience).
- `EditorUtil.CreateMaterialFromTextureFolder`: the same code as **Make Material From Selected Texture Folder**, now reusable with settings.
- `BoxUVMapper`: gives the level's boxes UVs in metres, so textures keep real size on any wall or floor.
- `HeadquartersBuilder.SetupSkyAndAmbient` / `WireAudio`: sky, ambient light, sounds. Used by Build Headquarters and by the installer.
- `UIAudio` + `UIClickSound`: every UIFactory button clicks.
