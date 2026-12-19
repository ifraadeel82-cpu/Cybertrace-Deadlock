# SYSTEM DOCUMENTATION

## Player object (built by CYBERTRACE > Build Test Scene)
```
Player (tag: Player)
├─ CharacterController   height 1.8, radius 0.4, center (0, 0.9, 0)
├─ PlayerInputHandler    reads all controls
├─ PlayerLook            yaw/pitch → CameraTarget
├─ CameraManager         turns FP or TP camera on
├─ PlayerMovement        moves the CharacterController
├─ Body (capsule)        placeholder for Alex's model
└─ CameraTarget          empty, at eye height (1.65)
Main Camera              Camera + CinemachineBrain (blend: Ease In Out, 0.8 s)
FP_Camera                CinemachineCamera + Hard Lock To Target + Rotate With Follow Target
TP_Camera                CinemachineCamera + Third Person Follow (distance 3, avoid obstacles on)
UI_Canvas                Canvas Scaler 1920x1080, crosshair, hint, PausePanel, PauseMenu script
EventSystem              Input System UI Input Module
```

## How the scripts talk
- `PlayerInputHandler` is read by everyone. It never calls other scripts.
- `PlayerLook` → reads input → rotates `CameraTarget` → **both** cameras follow it.
- `PlayerMovement` → reads input, `PlayerLook.Yaw` (which way is forward) and `CameraManager.CurrentView` (how to turn the body).
- `CameraManager.SetView()` → enables one CinemachineCamera, disables the other → Brain blends.
- `PauseMenu` → `Time.timeScale = 0`, `input.SetGameplayEnabled(false)`, shows cursor.

## Controls
| Action | Keyboard/Mouse | Gamepad / future touch |
|---|---|---|
| Move | WASD | Left stick |
| Look | Mouse | Right stick |
| Run | Left Shift | Left stick press |
| Jump | Space | South button |
| Interact | E | West button |
| Punch | Left mouse | Right trigger |
| Block | Right mouse | Left trigger |
| Dodge | Q | East button |
| Evidence | Tab | Select |
| Pause | Esc | Start |
| Switch view (test) | V | D-pad up |
