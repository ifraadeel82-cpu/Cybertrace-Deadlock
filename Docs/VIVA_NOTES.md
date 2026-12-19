# VIVA NOTES

## Step 0: Foundation

**Q: How do first-person and third-person share one player?**
A: There's one player and one empty object called CameraTarget at eye height. `PlayerLook` rotates it with the mouse. The FP camera sits exactly on it; the TP camera sits behind it. Both look where it looks, so switching only changes which camera is on.

**Q: What is Cinemachine and why use it?**
A: A Unity package for smart cameras. The Cinemachine Brain on the real camera copies whichever Cinemachine Camera is active, and blends smoothly when that changes. It also stops the TP camera going through walls.

**Q: Why CharacterController instead of Rigidbody?**
A: We want exact, game-like movement, not physics pushing us around. CharacterController handles slopes, steps and collisions; we add gravity ourselves.

**Q: Why multiply by Time.deltaTime?**
A: It's the time since the last frame. Multiplying makes movement the same speed at 30 or 144 FPS.

**Q: Why a separate input script?**
A: Only one script knows about keys. Gameplay asks "is Jump pressed?", so adding touch controls for Android doesn't change gameplay code.

**Q: How does jumping work?**
A: `verticalVelocity = Mathf.Sqrt(jumpHeight * -2 * gravity)`, the speed needed to reach that height. Gravity is added every frame to pull us back down.

**Q: How does pause work?**
A: `Time.timeScale = 0` freezes everything that uses deltaTime. We also switch off gameplay controls and show the cursor.

**Q: What does the Editor script do?**
A: `[MenuItem]` adds a menu in Unity. It builds the scene and uses `SerializedObject` to fill Inspector fields, same as dragging them by hand.

**Q: Why is the near clip plane 0.05 on the FP camera?**
A: Objects closer than the near clip plane are cut off. In first person you stand close to desks and screens, so it needs to be small.

**Key methods:** `Awake`, `Start`, `Update`, `LateUpdate`, `CharacterController.Move`, `Mathf.Clamp`, `Vector3.MoveTowards`, `Quaternion.RotateTowards`, `Quaternion.Euler`.

## Step 1: Chapter 1

**Q: How does interaction work?**
A: Every frame a ray (`Physics.Raycast`) goes from the camera centre. If it hits something with an `Interactable` script within 2.2 m, we show "[E] Inspect…". Pressing E calls its `Interact()` method.

**Q: Why an abstract Interactable class?**
A: Evidence, people and computers all react to E differently, but the player script treats them the same. Each subclass overrides `Interact()`. This is inheritance and polymorphism.

**Q: What is a ScriptableObject and why use it for evidence and dialogue?**
A: A data file stored as an asset. Story text lives in the Inspector, not in code, so anyone can edit it, and many objects can share it.

**Q: How do scripts know evidence was collected?**
A: `EvidenceManager` has an event, `EvidenceCollected`. The journal and notifications subscribe to it. This is the observer pattern: the manager doesn't need to know who's listening.

**Q: What's a Singleton here?**
A: `EvidenceManager.Instance`, `DialogueUI.Instance`, etc. There's one per scene, reachable from anywhere without dragging references.

**Q: How is the opening cinematic made?**
A: A coroutine in `ChapterOneDirector`. `yield return` waits (for seconds, for a fade, for dialogue to finish) without freezing the game, so each story step runs in order.

**Q: How does the camera switch to the arrival shot?**
A: Enabling a third Cinemachine camera (`Cam_Arrival`) makes it the live one; disabling it returns to first person, and the Brain blends smoothly.

**Q: How is progress saved?**
A: `JsonUtility.ToJson` turns a `SaveData` object into text, written to `Application.persistentDataPath`, which works on PC and Android.

**Q: How do Mixamo animations work on Rocketbox characters?**
A: Both are imported as **Humanoid** rigs. Unity maps bones to a standard humanoid, so any humanoid animation plays on any humanoid character (retargeting).

**Q: What is a Blend Tree?**
A: It mixes animations using a parameter. Our "Speed" goes from 0 (idle) to 2.5 (walk) to 5 (run), so the walk smoothly becomes a run.

**Q: Why baked lighting and probes?**
A: Baking calculates light and shadows once into textures, so it looks realistic and runs fast (important for Android). Light probes light moving characters; reflection probes give floors and glass correct reflections.

**Key methods:** `Physics.Raycast`, `GetComponentInParent`, `StartCoroutine`, `WaitForSecondsRealtime`, `JsonUtility.ToJson/FromJson`, `Animator.SetFloat`, `ScriptableObject.CreateInstance`, `[MenuItem]`, `SerializedObject`.

## Step 2: Environment assets

**Q: What is PBR and which maps do we use?**
A: Physically Based Rendering: the material describes the real surface and the light does the rest. Base colour (diff), normal map (small bumps), ambient occlusion (dark cracks), smoothness (how shiny).

**Q: Why do the textures not stretch on big floors?**
A: A scaled cube stretches one texture over each face. `BoxUVMapper` gives every face UVs measured in metres, so one tile of marble is always 1.5 m, like the real scan.

**Q: What is an HDRI and why use it?**
A: A 360° photo that stores real light brightness. As the skybox it shows the city through the windows, and Unity also uses it for ambient light and reflections (image-based lighting).

**Q: Why stream the ambience but decompress the click?**
A: Long loops would waste memory if fully loaded, so they stream from disk. Short UI sounds must play instantly, so they are decompressed when the scene loads.

**Q: What is an AssetPostprocessor?**
A: An editor callback that runs when Unity imports a file. We use it to set import settings automatically (normal map, sRGB off, no mipmaps for the sky).

## Step 3: Chapter 2

**Q: How does the Caesar cipher work?**
A: Every letter moves the same number of places in the alphabet (shift 3: A→D, W→Z). To decode, move back 3. In code: `(letter - 'A' - shift + 26) % 26 + 'A'`. The `% 26` wraps Z back to A.

**Q: How do chapters follow each other?**
A: `ChapterSequencer` holds a list of `ChapterDirector`s and runs each one's `Run()` coroutine in order (`yield return chapter.Run()`). Each chapter is its own class that inherits the same base class: inheritance and polymorphism.

**Q: How does a door stay locked until the right moment?**
A: `StoryDoor` subscribes to the `StoryFlags.FlagSet` event. When its flag is set (e.g. `ch1_complete`), it slides the panel open with a coroutine. Observer pattern again.

**Q: How does "show evidence to Ethan" work?**
A: The journal opens in a special mode and returns the chosen clue through a callback (`Action<EvidenceData>`). The director checks its ID: E01 convinces Ethan, anything else doesn't.

**Q: Why is UIFocus a stack?**
A: Menus can open on top of each other (computer → cipher → dialogue). Only the top one (`IsTop`) reacts to keys, so one key press never triggers two menus.

**Q: How do the puzzles talk to the computer?**
A: A computer entry has a `puzzleId`. Opening it raises a static event; the chapter director listens, opens the puzzle, and when solved sets a flag and shows the entry. The computer doesn't need to know any puzzle.

**Key methods:** `event Action<…>`, `yield return` (nested coroutines), `InputField`, `Keyboard.current`, `Transform.localPosition` (door slide), `[DefaultExecutionOrder]`.
