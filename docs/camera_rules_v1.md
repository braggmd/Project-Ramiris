# Camera rules v1

Paper only. No camera-system rewrite.

- The orbit stays on the player. Yaw is the body. Pitch is the rig. The boom is a spring arm.
- Whiskers are the spring arm's collision margin. The camera slides in when the boom hits something. It does not clip through a wall.
- The stick always wins. Look input is not filtered by movement, combat, or a boundary push.
- Comfort lives in Settings: field of view, shake amount, head bob, and motion blur. They do not change the orbit rules.
- A soft boundary pushes the body. It does not move the camera on its own and it does not cap a jump away from the edge.
- No new camera mode, lock, or cinematic path in this pass.
