# Playing on a phone (Android) — Step 10

## What was added
| File | What it does |
|---|---|
| `Assets/Scripts/Input/TouchControls.cs` | On-screen controls. Creates itself on a phone, no scene setup. |
| `Assets/Scripts/Core/MobileSettings.cs` | Lighter graphics on a real phone (80% resolution, 60 FPS, screen stays on). |
| `Assets/Scripts/Editor/AndroidBuildTool.cs` | Menus: CYBERTRACE > Android > 1 / 2 / 3. |
| `PlayerInputHandler.cs` | Adds finger-drag look; push the stick all the way = run. |

## Touch controls
- **Left thumb stick**: walk. Push it to the edge to run.
- **Drag on the right side**: look around.
- **USE**: interact (same as E). **JUMP**, **JOURNAL** (Tab), **VIEW** (camera), **II** (pause).
- **In the fight**: ATTACK, BLOCK (hold), DODGE.
- **In dialogue / menus**: CONTINUE, BACK, `<` `>` for dials. You can also tap the dialogue box and menu buttons.
- Cipher answer box opens the phone keyboard.

## Test in Unity first (no phone needed)
1. Window > General > **Device Simulator**. Pick a phone (e.g. Samsung Galaxy S10), turn it sideways.
2. Press Play. The buttons appear. Click/drag with the mouse to act as a finger.

## Put it on a phone
1. **Unity Hub** > Installs > 6000.7.0f1 > gear > **Add modules** > tick **Android Build Support** (+ OpenJDK + SDK & NDK). Restart Unity.
2. Run **CYBERTRACE > Set Up Full Game** (puts the scenes in the build list) if not done.
3. **CYBERTRACE > Android > 1. Apply Android Settings** > "Switch now". Wait for the re-import (first time is slow).
4. Choose one:
   - **USB**: on the phone, Settings > About phone > tap *Build number* 7 times > Developer options > **USB debugging** on. Plug in, allow the prompt, then **CYBERTRACE > Android > 3. Build And Run On Phone**.
   - **APK file**: **CYBERTRACE > Android > 2. Build APK**. The folder with `CybertraceDeadlock.apk` opens. Send it to the phone, open it, allow "Install unknown apps".

## Common problems
- *"Android Build Support missing"* dialog: do step 1.
- *Phone not found*: try another USB cable, pick "File transfer" mode, accept the USB debugging prompt.
- *Game shows upright (portrait)*: fixed in Step 10b. Any Android build is now forced to landscape, and the game turns sideways on start.
- *Slow on the phone*: close other apps; older phones may struggle with the HQ lighting.
- Google Play later needs a `.aab` with your own keystore (Publishing Settings). Not needed for the viva.
