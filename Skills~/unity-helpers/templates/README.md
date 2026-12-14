# Templates

Starting points for the project-side scripts that use the Helpers components. Replace the
placeholders, rename the file to `{Name}.cs`, and move it to the user's scripts folder and namespace.

| Placeholder | Meaning |
|---|---|
| `__NAMESPACE__` | The user's namespace (match neighbouring files) |
| `__NAME__` | The new class name (PascalCase) |
| `__LISTENER__` | `ContactListener3D` or `ContactListener2D` |

| File | Uses | Purpose |
|---|---|---|
| `ContactHandler.cs.txt` | `ContactListener3D` / `ContactListener2D` | Subscribes to Enter/Stay/Exit and resolves the other `GameObject` whatever the contact mode |
| `CountdownTimer.cs.txt` | `Countdown` | Component that owns and ticks a timer, with start/pause/restart, unscaled option and an end event |
| `SlowMotionController.cs.txt` | `SlowMotion` | Single owner of slow motion with real-time durations, restored on disable |

Remember to tell the user which Inspector fields to fill in (listener reference, Contact Type,
Contactable Tags, durations).
