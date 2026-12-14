# Helpers API reference

Package: `com.emreemiroglu.helpers` · Assembly: `Helpers.Runtime` (auto-referenced, no editor
assembly) · Namespace: `Helpers.Runtime` for every type · Unity 6000.2+. Main thread only.

## Contents
- [Enums](#enums)
- [ContactListener, ContactListener2D, ContactListener3D](#contactlistener-contactlistener2d-contactlistener3d)
- [Countdown](#countdown)
- [Exploder](#exploder)
- [Follower](#follower)
- [Rotator](#rotator)
- [SlowMotion](#slowmotion)
- [Time scale interactions](#time-scale-interactions)
- [Extending without editing the package](#extending-without-editing-the-package)
- [Testing](#testing)

## Enums

| Enum | Values | Used by |
|---|---|---|
| `ContactTypes` | `Trigger`, `Collision` | `ContactListener.contactType` |
| `ContactStatusTypes` | `Enter`, `Stay`, `Exit` | `ContactListener.ContactStatus(...)` |
| `PiecesFindingTypes` | `Inspector`, `Physic` | `Exploder.findingType` |
| `RefreshTypes` | `NonSmooth`, `Smooth` | `Exploder.refreshType` |
| `FollowTypes` (`[Flags]`) | `None = 0`, `Position = 1`, `Rotation = 2`, `Everything = 3` | `Follower.followType` |
| `LerpTypes` | `Lerp`, `NonLerp` | `Follower` position/rotation lerp type |

Spaces use `UnityEngine.Space` (`World`, `Self`).

## ContactListener, ContactListener2D, ContactListener3D

`abstract class ContactListener : MonoBehaviour` with two sealed implementations:
- `ContactListener3D` — `[RequireComponent(typeof(Rigidbody))]`; handles `OnTriggerEnter/Stay/Exit(Collider)`
  and `OnCollisionEnter/Stay/Exit(Collision)`.
- `ContactListener2D` — `[RequireComponent(typeof(Rigidbody2D))]`; handles the `…2D` messages.

### Serialized settings (Inspector only, no code setters)
| Field | Type | Meaning |
|---|---|---|
| `contactType` | `ContactTypes` | `Trigger`: only trigger messages are forwarded. `Collision`: only collision messages. Default `Trigger` (first enum value). |
| `contactableTags` | `string[]` | Tags that are forwarded. Exact, case-sensitive string comparison with the other object's tag. |

### Public members
| Member | Behaviour |
|---|---|
| `Action<Collision, Collision2D, Collider, Collider2D> EnterCallBack` | Invoked on Enter for a contactable tag. Public field: use `+=`/`-=`. |
| `Action<…> StayCallBack` | Invoked every physics step while touching (Stay). |
| `Action<…> ExitCallBack` | Invoked on Exit. |
| `void ContactStatus(ContactStatusTypes status, string tagName, Collision = null, Collision2D = null, Collider = null, Collider2D = null)` | What the physics messages call. Checks `tagName` against `contactableTags`, then invokes the matching callback with the arguments as given. Public, so tests (or custom code) can simulate a contact. |

### Which argument is set
| Listener / Contact Type | Argument passed | Tag that is compared |
|---|---|---|
| 3D / Trigger | `Collider` (3rd) | `collider.gameObject.tag` (the collider's own object) |
| 3D / Collision | `Collision` (1st) | `collision.gameObject.tag` (the other **Rigidbody's** object if it has one, else the collider's) |
| 2D / Trigger | `Collider2D` (4th) | `collider2D.gameObject.tag` |
| 2D / Collision | `Collision2D` (2nd) | `collision2D.gameObject.tag` (rigidbody's object if any) |

All other arguments are `null`. Helper to get "the other object" regardless of mode:

```csharp
private static GameObject GetOther(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
{
    if (collision != null) return collision.gameObject;
    if (collision2D != null) return collision2D.gameObject;
    if (collider != null) return collider.gameObject;
    return collider2D != null ? collider2D.gameObject : null;
}
```

### Edge cases
- `contactableTags` empty → `Debug.LogError("Contactable Tags Cannot Be 0!")` on **every** contact; nothing is forwarded.
- Tag not in the list → `Debug.Log("{tag} tag is not in contactableTags")` on every event (Stay = every physics step). Info log only.
- Unity physics rules apply: a trigger event needs at least one collider with `isTrigger`; collision events need
  non-trigger colliders and at least one non-kinematic body. The required `Rigidbody`/`Rigidbody2D` is added to
  the listener's object — make it kinematic for static zones/pickups.
- Colliders on child objects of the listener's `Rigidbody` also report to it (compound collider).
- Unity delivers physics messages to **disabled** MonoBehaviours, so disabling the listener does not stop callbacks.
- Callbacks run inside the physics step; destroying objects there is fine (destruction happens at end of frame).
- Only `string` tag filtering; no layer/component filters (filter inside your callback or with the collision matrix).

## Countdown

`sealed class Countdown` — plain C#, not a component.

| Member | Behaviour / edge cases |
|---|---|
| `Countdown(float countdownInternal, bool pause = false)` | Initial remaining seconds; optionally start paused. |
| `float CountDownInternal { get; }` | Remaining seconds (≥ 0 after the end). Display with `Mathf.CeilToInt`. |
| `bool IsPause { get; }` | Paused **or finished** (finishing pauses it). Finished = `IsPause && CountDownInternal <= 0`. |
| `void SetPause(bool isPause)` | Pause/resume. |
| `void ChangeCountdown(int seconds, bool isSet = false)` | `isSet: true` → set remaining to `seconds`; `false` → add (negative subtracts). **`int` only**. Doesn't unpause. |
| `void ExternalUpdate(Action countDownEnded = null, bool unscaled = false)` | Call once per frame. If paused: no-op. Else subtracts `Time.deltaTime` (or `Time.unscaledDeltaTime`). When the value drops **below 0**: clamps to 0, pauses, invokes `countDownEnded` once. |

Notes:
- The end callback is an argument, not an event. Pass a cached `Action` field to avoid creating a delegate every frame.
- A `Countdown(0f)` ends on the first `ExternalUpdate` with a non-zero delta.
- `ChangeCountdown(x)` on a finished timer changes the value but it stays paused until `SetPause(false)`.
- `Time.deltaTime` inside `FixedUpdate` returns the fixed step, so ticking it from `FixedUpdate` also works.
- Not serializable as a field the Inspector can edit; expose a `[SerializeField] float duration` and build the `Countdown` from it.

## Exploder

`sealed class Exploder : MonoBehaviour` (3D physics only).

### Serialized settings
| Field | Default | Meaning |
|---|---|---|
| `findingType` | `Physic` | `Physic`: on every `Explode`, `Physics.OverlapSphere(position + explosionPosOffset, radius, pieceLayer)`; each distinct `attachedRigidbody` becomes a piece (the list is replaced). `Inspector`: use `pieces` as assigned. |
| `pieceLayer` | Everything | Layers searched in Physic mode. Use a dedicated layer. |
| `pieces` | empty | `List<Rigidbody>`; filled by you (Inspector mode) or by Physic mode. |
| `explosionPosOffset` | `(0,0,0)` | Explosion centre = `transform.position + offset` (used for search and force). |
| `radius` | 1 (0–100) | Search radius and `AddExplosionForce` radius. |
| `force` | 2 (0–100) | Explosion force. |
| `upwardModifier` | 0.1 (0–100) | `AddExplosionForce` upwards modifier. |
| `forceMode` | `Impulse` | `ForceMode` for `AddExplosionForce`. |
| `refreshType` | `NonSmooth` | `NonSmooth`: snap back. `Smooth`: lerp back over `smoothDuration`. |
| `smoothDuration` | 1 (0–10) | Seconds (scaled time). 0 snaps. |
| `useGizmo`, `gizmoColor` | off, red | Editor-only wire sphere when selected. |

### Methods
| Method | Behaviour |
|---|---|
| `void Explode()` | Stops running smooth refreshes; (Physic) finds pieces; saves each piece's **local** position/rotation; sets `isKinematic = false`, `useGravity = true`; `AddExplosionForce(force, centre, radius, upwardModifier, forceMode)` on each. |
| `void Refresh()` | If `Explode` never ran (or the piece count changed): warning `Exploder: Refresh called before Explode, nothing to refresh.` and returns. Else stops running smooth refreshes; sets `isKinematic = true`, `useGravity = false`; restores the saved local poses (instantly or via one coroutine per piece). |

Notes:
- Pieces should start kinematic with gravity off, so the object stays intact until `Explode`.
- Restored values are **local**: keep pieces under the same parent between `Explode` and `Refresh`.
- Smooth refresh coroutines run on the Exploder: they stop if its GameObject is disabled and don't advance at `timeScale` 0.
- No completion callback. If you need one, wait `smoothDuration` seconds yourself.
- Physic mode allocates (one `OverlapSphere`) per `Explode`; fine for occasional explosions.
- 1.0.0 bug: Physic mode never found any pieces (zero-length result buffer). Fixed in 1.1.0.

## Follower

`sealed class Follower : MonoBehaviour`. Runs in `Update` while `canFollow` is true.

### Serialized settings
| Field | Meaning |
|---|---|
| `follower` (`Transform`) | The transform that moves. **Required** (usually the object itself). |
| `followType` (`FollowTypes`) | `Position`, `Rotation`, `Everything` (both). `None` = nothing. |
| `positionSpaceType`, `rotationSpaceType` (`Space`) | Write to the follower's world (`position`/`rotation`) or local (`localPosition`/`localRotation`) values. |
| `positionLerpType`, `rotationLerpType` (`LerpTypes`) | `Lerp`: `Lerp(current, target, Time.deltaTime * speed)` (frame-rate dependent smoothing). `NonLerp`: copy exactly. |
| `canFollow` (`bool`) | Follow on/off. |
| `withSnapBegin` (`bool`) | In `Awake`, snap once to the target. |
| `target` (`Transform`) | **Required.** |
| `targetPositionSpaceType`, `targetRotationSpaceType` (`Space`) | Read the target's world or local values. |
| `positionLerpSpeed`, `rotationLerpSpeed` (0–100, default 0.25) | `speed * deltaTime ≥ 1` means an instant snap. |

### Methods
| Method | Behaviour |
|---|---|
| `void SetCanFollow(bool)` | Turn following on/off at runtime. The only code API. |

Notes:
- No offset and no runtime target change. For an offset, put `Follower` on an empty pivot and make the
  visual/camera a child with a local offset. For a changing target, use a prefab per case or a small project script.
- Unassigned/destroyed `follower` or `target` → exception every frame.
- Spaces copy raw numbers: `Self` → `World` only makes sense when the parents line up. Default to World/World.
- `withSnapBegin` runs in `Awake`; with `AddComponent` the fields are still empty at that time.
- Uses scaled time: slows down with `SlowMotion`, freezes at `timeScale` 0 (`NonLerp` still copies).

## Rotator

`sealed class Rotator : MonoBehaviour`. Every `Update` while `canRotate`:
`transform.Rotate(axis, speed * Time.deltaTime, space)`.

| Field / member | Default | Meaning |
|---|---|---|
| `space` | `World` | Rotation space. |
| `axis` | `Vector3.right` | Rotation axis. Negate to reverse. |
| `canRotate` | **`false`** | Must be enabled in the Inspector or by code. |
| `speed` | 180 (0–360) | Degrees per second. |
| `void SetCanRotate(bool)` | — | Start/stop at runtime. |

Rotates the `Transform` directly: don't use it on non-kinematic rigidbodies.

## SlowMotion

`sealed class SlowMotion` — plain C#, global effect.

| Member | Behaviour |
|---|---|
| `void ChangeFactor(float factor, bool isSet = false)` | `isSet: true` → factor = `factor`; `false` → factor += `factor`. Initial factor 0.25. |
| `void Activate()` | `Time.timeScale = factor`; `Time.fixedDeltaTime = factor * 0.02f`. |
| `void DeActivate()` | `Time.timeScale = 1`; `Time.fixedDeltaTime = 0.02f` (constants, not the previous values). |

Notes:
- No `IsActive`; track it yourself if needed. Calling `Activate` twice is harmless.
- `0.02` is Unity's default fixed timestep. A project with a different *Fixed Timestep* gets 0.02 back after
  `DeActivate` — wrap it and restore the original value (see extensions).
- Factor must be > 0 (a 0 factor would also set `fixedDeltaTime` to 0); values > 1 fast-forward.
- All `SlowMotion` instances write the same global `Time` — use one owner.

## Time scale interactions

| Helper | Time source | At `timeScale` 0.25 | At `timeScale` 0 |
|---|---|---|---|
| `Countdown` (default) | `Time.deltaTime` | 4× slower | stops |
| `Countdown` (`unscaled: true`) | `Time.unscaledDeltaTime` | real time | real time |
| `Follower` Lerp | `Time.deltaTime` | slower | frozen (`NonLerp` still copies) |
| `Rotator` | `Time.deltaTime` | slower | stops |
| `Exploder` smooth refresh | `Time.deltaTime` | slower | stops |
| Contact callbacks | physics step | follow game time | none (physics doesn't step) |

## Extending without editing the package

Write these in the user's project:

```csharp
using Helpers.Runtime;
using UnityEngine;

/// Restores the project's own fixed timestep instead of the hard-coded 0.02.
public sealed class SafeSlowMotion
{
    private readonly SlowMotion _slowMotion = new();
    private float _defaultFixedDeltaTime;
    private float _factor = 0.25f;

    public bool IsActive { get; private set; }

    public void SetFactor(float factor)
    {
        _factor = Mathf.Max(0.01f, factor);
        _slowMotion.ChangeFactor(_factor, true);
    }

    public void Activate()
    {
        if (!IsActive)
            _defaultFixedDeltaTime = Time.fixedDeltaTime;   // captured at runtime, not in a field initializer

        _slowMotion.ChangeFactor(_factor, true);
        _slowMotion.Activate();
        Time.fixedDeltaTime = _defaultFixedDeltaTime * _factor;
        IsActive = true;
    }

    public void DeActivate()
    {
        _slowMotion.DeActivate();
        Time.fixedDeltaTime = _defaultFixedDeltaTime;
        IsActive = false;
    }
}

public static class CountdownExtensions
{
    public static bool IsFinished(this Countdown countdown) =>
        countdown.IsPause && countdown.CountDownInternal <= 0f;

    /// Restart with whole seconds; for a fractional duration create a new Countdown(seconds) instead.
    public static void Restart(this Countdown countdown, int seconds)
    {
        countdown.ChangeCountdown(seconds, true);
        countdown.SetPause(false);
    }
}
```

Other needs (runtime follow target, offset, layer filter for contacts, explosion completion event):
write a small dedicated component instead of reflecting into private fields in game code.

## Testing

Test asmdef `references`: `Helpers.Runtime`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`;
`precompiledReferences`: `nunit.framework.dll`; `defineConstraints`: `UNITY_INCLUDE_TESTS`.

- **EditMode:** `Countdown` construction, `ChangeCountdown`, `SetPause` (no `Time` needed);
  `SlowMotion.ChangeFactor` + `Activate` can be checked against `Time.timeScale` too.
- **PlayMode:** everything using `Time.deltaTime`, physics or `Update`.
- Private serialized fields are set with reflection (as the package's own tests do):

```csharp
private static void SetPrivateField<T>(T target, string name, object value) =>
    typeof(T).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(target, value);
```

`ContactListener` fields live on the base class: use `typeof(ContactListener).GetField(...)`.
- Contact logic can be tested without physics by calling `listener.ContactStatus(ContactStatusTypes.Enter, "Player", contactCollider: someCollider)`.
- Physics tests: yield `new WaitForFixedUpdate()` after creating colliders before querying/colliding.
- Restore `Time.timeScale = 1` and `Time.fixedDeltaTime = 0.02f` in `[TearDown]`; destroy created objects.
