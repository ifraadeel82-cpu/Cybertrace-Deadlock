# CYBERTRACE: DEADLOCK
3D cyber murder-mystery game · Unity 6000.7.0f1 (URP) · PC + Android

## First-time setup
1. In Unity Hub, create a **Universal 3D** project with **6000.7.0f1**.
2. Copy this repo's `Assets/Scripts`, `Assets/Art`, `Assets/Audio` and `Docs` folders (plus `.gitignore`, `.gitattributes`) into the project folder, or put the project files into your cloned repo folder.
3. In Unity: **Window > Package Manager > Unity Registry**, then install **Cinemachine** and **Input System** (Input System is usually already there).
4. **Edit > Project Settings > Player > Active Input Handling** must be **Input System Package (New)** or **Both**. Unity restarts if you change it.
5. Wait for scripts to compile (no red errors in Console).
6. Chapter 1: follow `Docs/CHAPTER1_SETUP_GUIDE.md` (assets, then **CYBERTRACE > Build Headquarters (Chapters 1, 2, 4)**).
7. Textures, city sky, sounds: **CYBERTRACE > Install Environment Assets** (`Docs/ENVIRONMENT_ASSETS.md`).
8. Chapter 2: `Docs/CHAPTER2_SETUP_GUIDE.md`.
9. Chapter 3: `Docs/CHAPTER3_SETUP_GUIDE.md`.
10. Chapter 4 + music: `Docs/CHAPTER4_SETUP_GUIDE.md`.
11. Polish (voices, seated staff, desk props, darker mood, smoother movement): `Docs/POLISH_SETUP_GUIDE.md`.
12. Chapter 5 (AI Lab, final fight, ending) + epilogue: `Docs/CHAPTER5_SETUP_GUIDE.md`.

Images and sounds are stored with **Git LFS**: after cloning, run `git lfs pull` (GitHub's "Download ZIP" gives only pointer files).

## Docs
See `Docs/`: project context, development log, system docs, level docs, viva notes, full story.
