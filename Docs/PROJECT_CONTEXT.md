# PROJECT CONTEXT: CYBERTRACE: DEADLOCK

**What:** 3D cyber murder-mystery game. Player is Alex Morgan, a digital forensic investigator, solving the murder of NEXUS CEO Adrian Cross. Full story: `Docs/Story.md`.
**Engine:** Unity 6000.7.0f1, Universal 3D (URP) template.
**Platforms:** Windows PC first, then Android.
**Timeline:** 3 weeks. Group of 3, plus a final viva on the Unity concepts used.

## Key decisions
| Decision | Why |
|---|---|
| One player, two cameras (first + third person) | Both cameras follow one `CameraTarget`, so there's no second player system to maintain |
| Cinemachine for cameras | Smooth blends between views, built-in wall collision for third person |
| Input System, all input in `PlayerInputHandler` | Android touch buttons can plug in later without changing gameplay scripts |
| CharacterController (not Rigidbody) for the player | Simple, predictable movement; handles slopes and steps |
| 4 scenes: MainMenu, Headquarters, ServerRoom, AILab | Fewer scenes = lighter project, easier to manage |
| Legacy UI Text | Covered in the course; no extra setup |
| Editor menu tools build scenes | Repeatable setup, fewer mistakes, and "Editor automation" for the viva |

## Conventions
- Namespaces: `Cybertrace.Controls`, `Cybertrace.Cameras`, `Cybertrace.Player`, `Cybertrace.UI`, `Cybertrace.EditorTools`
- Private fields with `[SerializeField]` for Inspector values
- Evidence IDs E01–E14 (see story file)
