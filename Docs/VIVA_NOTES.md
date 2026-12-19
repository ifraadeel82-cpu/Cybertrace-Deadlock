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
