# Intro + Main Menu — Step 11

## What you get
- **Intro (about 15 s, skippable with any key / tap):**
  1. Boot sequence: terminal lines, "INITIALIZING CYBERTRACE SYSTEM...".
  2. The incident: live CCTV wall, one camera glitches, red alarm, "SECURITY BREACH DETECTED".
  3. Evidence: camera on the desk, "CASE FILE 001 — CLASSIFIED".
  4. Title: glitch, sound cut, CYBERTRACE: DEADLOCK + "EVERY SYSTEM HAS A WEAKNESS."
- **Main menu** over a 3D investigation room (slow camera drift, flickering CCTV, scrolling logs, blinking server lights, pulsing red light, dust in the lamp light, night city through the window):
  01 New Investigation · 02 Continue · 03 Chapter Select · 04 Evidence Archive · 05 Settings · 06 Exit
- **Loading screen** ("case file" progress bar) between every scene.
- **Pause menu** has a new **Main Menu** button. After THE END the game returns to the menu.
- Works with mouse, keyboard (arrows/W/S, Enter, Esc), gamepad and **touch** (landscape phones).

## Files
| File | What it does |
|---|---|
| `Scripts/Menu/MainMenuController.cs` | Intro timeline, menu, sub-panels (chapters, archive, settings) |
| `Scripts/Menu/MenuCamera.cs` | Cinematic camera shots + slow drift |
| `Scripts/Menu/CctvFeeds.cs` | CCTV monitors switching cameras through static |
| `Scripts/Menu/LightPulse.cs`, `LedBlink.cs` | Red security light, server lights |
| `Scripts/UI/LoadingScreen.cs` | Loading screen (LoadSceneAsync) + menu fonts |
| `Scripts/Core/GameSettings.cs` | Volume, music, look speed, invert (saved) |
| `Scripts/Core/GameScenes.cs` | Which scene each chapter is in, chapter names |
| `Scripts/Editor/PolishTool.MainMenu.cs` | Menu **CYBERTRACE > Build Main Menu (Intro + Menu)** |
| `Art/Menu/*`, `Audio/Menu/*`, `Resources/Fonts/*` | Pictures, sounds, fonts (made for the project / free fonts) |

## Set it up (once)
1. Copy the zip into the project (replace files). Wait for Unity to compile.
2. **CYBERTRACE > Build Main Menu (Intro + Menu)**. It opens Headquarters for a moment (takes CCTV pictures from its cameras), then builds and saves `Assets/Scenes/MainMenu.unity` as the **first scene** in Build Settings.
3. **CYBERTRACE > Set Up Full Game** (keeps MainMenu first, then Headquarters, ServerRoom, AILab).
4. Open MainMenu and press **Play**.

## Test
- Intro plays, then the menu. Press any key in the intro to skip it.
- **New Investigation** → loading screen → Chapter 1.
- Esc in game → **Main Menu** → menu comes back (short intro). **Continue** is now enabled.
- **Chapter Select**: in the Editor and Development builds every chapter is open; in a normal build only chapters you reached.
- **Evidence Archive**: collected evidence shows its details, the rest says ENCRYPTED.
- **Settings**: change Music volume and hear it change; Look speed works in game.
- Phone: Device Simulator (landscape) → tap the menu items.

## Common problems
- *CCTV monitors show the same placeholder picture*: Headquarters wasn't built when you ran the menu. Run Build Main Menu again.
- *CCTV pictures are very dark*: bake Headquarters lighting first (Window > Rendering > Lighting > Generate), then run Build Main Menu again.
- *Game still starts in Headquarters*: run Set Up Full Game again; MainMenu must be at the top of File > Build Profiles > Scene List.
- *Menu text looks plain*: the fonts must be in `Assets/Resources/Fonts` (from the zip).
