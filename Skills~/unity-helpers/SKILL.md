---
name: unity-helpers
description: Add and wire up gameplay helpers in a Unity project that uses the Helpers package (com.emreemiroglu.helpers). Use whenever the user wants to react to collisions/triggers filtered by tag in 2D or 3D (pickups, damage zones, hit detection), run a countdown/round timer/cooldown, blow apart a fractured object and reassemble it, make an object follow or copy another transform's position/rotation (simple camera or attachment follow), spin an object continuously (pickups, fans, coins), or add slow motion / bullet time / hit-stop. Also use when debugging "Contactable Tags Cannot Be 0!", callbacks that never fire or throw NullReferenceException, a timer that never ends or ends twice, pieces that don't explode or don't come back, a jittery or frozen follower, or time-scale problems, and when the code references ContactListener, ContactListener2D, ContactListener3D, Countdown, Exploder, Follower, Rotator, SlowMotion, FollowTypes, LerpTypes, ContactTypes or the Helpers.Runtime namespace.
---

# Unity Helpers

Helpers (`com.emreemiroglu.helpers`, Unity 6000.2+) is a small set of ready-made gameplay
utilities in one namespace, `Helpers.Runtime`:

| Type | Kind | What it does |
|---|---|---|
| `ContactListener2D` / `ContactListener3D` | `MonoBehaviour` (base: abstract `ContactListener`) | Forwards trigger **or** collision Enter/Stay/Exit events, filtered by tag, to three `Action` callbacks |
| `Countdown` | plain C# class | Timer you tick yourself; pause/resume, change value, one-shot end callback, scaled or unscaled time |
| `Exploder` | `MonoBehaviour` | Applies explosion force to rigidbody pieces (found by physics overlap or assigned in the Inspector) and restores them (instant or smooth) |
| `Follower` | `MonoBehaviour` | Copies a target's position and/or rotation every frame, instant or lerped, world or local space |
| `Rotator` | `MonoBehaviour` | Rotates its transform around an axis at a constant speed |
| `SlowMotion` | plain C# class | Sets `Time.timeScale` and `Time.fixedDeltaTime` to a factor and back |

Your job with this skill: pick the right helper (or say none fits), set it up **the way the
component actually works** (most are configured in the Inspector, not from code), write the
small project-side script that uses it, and tell the user which editor steps remain.

## Hard rules

1. **Check installation and assembly references first.**
   - Installed? Look for `com.emreemiroglu.helpers` in `Packages/manifest.json`
     (or `Packages/packages-lock.json`), or for `Assets/Helpers/` when imported as a `.unitypackage`.
     If missing, tell the user to add it via *Package Manager → Add package from git URL* →
     `https://github.com/Emre-Emiroglu/Helpers.git`.
   - Assembly `Helpers.Runtime` is auto-referenced, so `Assembly-CSharp` sees it. Code in its
     **own asmdef** must list `"Helpers.Runtime"` in `references`, otherwise
     `CS0246: The type or namespace name 'Helpers' could not be found`.
   - Add `using Helpers.Runtime;`. If the project has its own type named `Helpers` in the global
     namespace, the name can clash with the package namespace; write `global::Helpers.Runtime`
     or move the project's type into a namespace.
2. **Never edit the package.** It is read-only under `Packages/` / `Library/PackageCache/`.
   Missing feature → write a project-side script that uses or wraps the helper, or a separate
   small component (see `references/api.md#extending-without-editing-the-package`).
3. **The MonoBehaviours are configured in the Inspector.** Their settings are private
   `[SerializeField]` fields. The only code setters are `Follower.SetCanFollow(bool)` and
   `Rotator.SetCanRotate(bool)`; there is **no** code API for contact type/tags, follow target,
   explosion settings or rotation axis/speed. So:
   - put the component on a scene object or prefab and tell the user exactly which fields to set;
   - for objects spawned at runtime, set the component up on the **prefab**;
   - don't `AddComponent<ContactListener3D>()` / `<Follower>()` from code and expect it to work —
     it starts with empty settings (no tags, no target). Only tests set the private fields, by reflection.
4. **Countdown and SlowMotion are plain classes you drive.** `new Countdown(seconds)` does
   nothing until you call `ExternalUpdate(...)` every frame. `ExternalUpdate` is a **method**,
   not an event: the end callback is passed as an argument on each call
   (`timer.ExternalUpdate(OnTimerEnded)`), never `timer.ExternalUpdate += ...` (does not compile).
5. **Contact callbacks: subscribe with `+=`, unsubscribe with `-=`.** `EnterCallBack`,
   `StayCallBack`, `ExitCallBack` are public `Action` fields: `=` would silently drop other
   subscribers. Subscribe in `OnEnable`, unsubscribe in `OnDisable`. Exactly **one** of the four
   callback arguments is non-null (see the table below), so never dereference them blindly.
6. **Time scale is global.** `SlowMotion` changes `Time.timeScale` for the whole game; scaled-time
   helpers (`Countdown` by default, `Follower`, `Rotator`, `Exploder` smooth refresh) slow down or
   stop with it. Use `Countdown.ExternalUpdate(callback, unscaled: true)` for UI/real-time timers.
   Always restore time (`DeActivate()`) when the effect owner is disabled or the scene changes.
7. **Follow the package's code style** in code you write next to it — `sealed` classes,
   `_camelCase` private fields, `#region` blocks (`Fields`, `Core`, `Executes`, `Update`),
   XML `<summary>` docs — unless the project clearly uses another style; then match the project.

## Which helper?

| The user wants… | Use | Not this when… |
|---|---|---|
| "When the player touches a coin / enters a zone / gets hit by an enemy, do X", filtered by tag | `ContactListener3D` / `ContactListener2D` | Filtering by layer or component, or needing contact points from triggers → write a plain `OnTriggerEnter` script |
| Round timer, bomb fuse, respawn delay, cooldown, "every N seconds" | `Countdown` | Long-lived scheduling with many timers → a timer manager; simple delays → coroutine `WaitForSeconds` is fine |
| Crate/wall/vase breaks into pieces, then reassembles (replay, retry, pooling) | `Exploder` | Destruction must be procedural (no pre-fractured pieces) or 2D (`Rigidbody2D`) — not supported |
| Object should stick to / chase another object (health bar over enemy, simple follow camera, held item) | `Follower` | Needs an offset, look-ahead or collision-aware camera → Cinemachine, or `Follower` on a pivot parent (see examples) |
| Coin/fan/turret base/planet spinning forever | `Rotator` | The object has a non-kinematic `Rigidbody` → rotate with `Rigidbody.MoveRotation` / angular velocity instead |
| Bullet time, kill-cam, hit-stop, fast-forward | `SlowMotion` | Pausing the game (`timeScale = 0`) → set `Time.timeScale` yourself; slowing only some objects → per-object speed multiplier |

## Quick reference

### ContactListener (2D / 3D)

Setup (Inspector): add `ContactListener3D` (adds a `Rigidbody`) or `ContactListener2D` (adds a
`Rigidbody2D`) to the object that owns the collider(s); set **Contact Type** (`Trigger` or
`Collision`) and **Contactable Tags** (at least one existing tag).

```csharp
using Helpers.Runtime;
using UnityEngine;

public sealed class CoinCollector : MonoBehaviour
{
    [SerializeField] private ContactListener3D contactListener;

    private void OnEnable() => contactListener.EnterCallBack += OnContactEnter;
    private void OnDisable() => contactListener.EnterCallBack -= OnContactEnter;

    // Trigger 3D → only `collider` is set. See the argument table.
    private void OnContactEnter(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
    {
        Destroy(collider.gameObject);
    }
}
```

| Listener | Contact Type | Non-null argument | Tag compared |
|---|---|---|---|
| 3D | Trigger | `Collider` (3rd) | `collider.gameObject.tag` |
| 3D | Collision | `Collision` (1st) | `collision.gameObject.tag` |
| 2D | Trigger | `Collider2D` (4th) | `collider2D.gameObject.tag` |
| 2D | Collision | `Collision2D` (2nd) | `collision2D.gameObject.tag` |

Only the events of the selected Contact Type are forwarded; the other kind is ignored.

### Countdown

```csharp
private Countdown _timer;
private Action _onTimerEnded;                    // cache the delegate: no per-frame allocation

private void Awake()
{
    _timer = new Countdown(60f);                 // (seconds, pause = false)
    _onTimerEnded = OnTimerEnded;
}

private void Update() => _timer.ExternalUpdate(_onTimerEnded);   // unscaled: true for real time

private void OnTimerEnded() { /* runs once; the timer is now 0 and paused */ }

public void Restart() { _timer.ChangeCountdown(60, true); _timer.SetPause(false); }
```

### Exploder

Setup: pieces = child objects with a collider + **kinematic** `Rigidbody` (gravity off), on a
dedicated layer. On the `Exploder`: **Finding Type** `Physic` (+ **Piece Layer**, **Radius**) or
`Inspector` (+ fill **Pieces**); force settings; **Refresh Type** `NonSmooth`/`Smooth`.
Call `exploder.Explode()` to blow pieces apart and `exploder.Refresh()` to put them back.

### Follower

Setup (Inspector): **Follower** = the transform to move (usually the object itself — it must be
assigned), **Target**, **Follow Type** (`Position`, `Rotation`, `Everything`), spaces (World for both
unless both transforms share a parent), **Lerp Types**, speeds (Lerp speed ≈ 5–15; the default 0.25
is very slow), **Can Follow** on, optional **With Snap Begin**. At runtime: `follower.SetCanFollow(false/true)`.
There is no offset: put the follower on a pivot and offset a child.

### Rotator

Setup: **Axis**, **Speed** (degrees/second, 0–360), **Space**, and tick **Can Rotate** (it is
**off** by default) — or call `rotator.SetCanRotate(true)`. Reverse direction by negating the axis.

### SlowMotion

```csharp
private readonly SlowMotion _slowMotion = new();

_slowMotion.ChangeFactor(0.2f, true);   // isSet: true = set; false (default) = ADD to the current factor
_slowMotion.Activate();                 // timeScale = 0.2, fixedDeltaTime = 0.2 * 0.02
_slowMotion.DeActivate();               // timeScale = 1, fixedDeltaTime = 0.02 (always these values)
```

Full member tables and edge cases: `references/api.md`. Complete, game-ready examples
(pickups, damage, round timer, cooldown, breakable crate, follow camera, hit-stop, tests):
`references/examples.md`. Starting points for the scripts users write: `templates/`.

## Workflow

1. **Understand the need** and pick the helper from the table above. If none fits, say so and
   write plain Unity code instead of bending a helper.
2. **Check installation / asmdef** (rule 1) and the exact semantics in `references/api.md`.
3. **Write the project-side script** (from `templates/` or `references/examples.md`): a
   `MonoBehaviour` that references the helper component via `[SerializeField]`, subscribes in
   `OnEnable`/unsubscribes in `OnDisable`, owns `Countdown`/`SlowMotion` instances and ticks them.
   Put it in the user's folder structure and namespace.
4. **List the editor steps** the user must do — they cannot be done from code: which component
   to add to which object, every Inspector field to set (tags, contact type, target, layer,
   Can Follow / Can Rotate), tags/layers to create, and kinematic pieces for the `Exploder`.
5. **Test** if asked: `Countdown.ChangeCountdown`/`SetPause` in EditMode; anything using `Time`,
   physics or MonoBehaviours in PlayMode (see `references/api.md#testing`).

## Common mistakes

| Symptom | Cause → fix |
|---|---|
| `CS0246 … 'Helpers' could not be found` | Package not installed, or the user's asmdef lacks a `Helpers.Runtime` reference. |
| `Operator '+=' cannot be applied … method group` on `ExternalUpdate` | `ExternalUpdate` is a method; call it every frame and pass the callback: `timer.ExternalUpdate(OnEnded)`. |
| Countdown never goes down | `ExternalUpdate` not called each frame, timer created with `pause: true`, or `Time.timeScale` is 0 (use `unscaled: true`). |
| Countdown doesn't restart / end callback fires only once | After ending, the timer is clamped to 0 and **paused**. Restart with `ChangeCountdown(seconds, true)` **and** `SetPause(false)`. |
| Need a fractional restart value | `ChangeCountdown` takes `int` seconds; create a new `Countdown(2.5f)` instead. |
| `Contactable Tags Cannot Be 0!` (error on every contact) | Contactable Tags is empty — set it in the Inspector (or the listener was added by `AddComponent`; use a prefab). |
| Log spam `X tag is not in contactableTags` | Contacts with other tags are logged (every frame for Stay). Harmless; narrow it with layers / the physics collision matrix. |
| Contact callbacks never fire | Wrong Contact Type (trigger vs collision); no collider; for Trigger none of the colliders is `isTrigger`, for Collision one is; in Collision mode both bodies kinematic (they generate no collision events); tag mismatch (case-sensitive) or the tag is on a child while the `Rigidbody` is on the parent (collisions use the rigidbody's object). |
| `NullReferenceException` in a contact callback | Dereferencing the wrong argument (only one is non-null). Use the table above or a helper that returns the other `GameObject`. |
| Callbacks still fire after disabling the listener | Unity sends physics messages to disabled components. Unsubscribe (`-=`) or disable the collider instead. |
| Callbacks fire on a destroyed object / twice | Missing `-=` in `OnDisable`, or subscribed twice. |
| `Explode()` does nothing in Physic mode | Pieces not on **Piece Layer**, outside **Radius** (measured from position + offset), or have no `Rigidbody`. Before 1.1.0 Physic mode never found pieces — update the package. |
| Pieces fall apart on scene start | Pieces must start kinematic with gravity off; `Explode` turns physics on, `Refresh` turns it off. |
| Exploder throws the player / itself | Physic mode affects every rigidbody on Piece Layer in range — use a dedicated layer. |
| `Refresh called before Explode` warning | `Refresh` restores the poses saved by the last `Explode`; call `Explode` first. |
| Smooth refresh never finishes | It runs on scaled time (frozen at `timeScale` 0) as a coroutine on the Exploder (stops if it is disabled). |
| Follower `NullReferenceException` every frame | **Follower** or **Target** field not assigned, or the target was destroyed (`MissingReferenceException`) — `SetCanFollow(false)` first. |
| Follower barely moves / lags a lot | Lerp speed is multiplied by `Time.deltaTime`; 0.25 (default) is very slow — use ~5–15, or `NonLerp`. |
| Follower jumps to a weird place | Mixed spaces (`Self` copies local values between different parents). Use World/World unless both share a parent. |
| Follower jitters (camera) | Runs in `Update`; target moved by physics/`FixedUpdate`. Enable `Rigidbody` interpolation or use Cinemachine. |
| With Snap Begin has no effect | Snap happens in `Awake`, so it only works with Inspector-configured fields (not after `AddComponent`). |
| Rotator doesn't spin | **Can Rotate** is off by default, speed 0, or `timeScale` is 0. |
| Physics is choppy / different after slow motion | `SlowMotion` assumes the default 0.02 fixed timestep and `DeActivate` always restores 0.02; projects with another fixed timestep must restore it themselves. |
| Slow motion gets stronger every time | `ChangeFactor(x)` without `isSet: true` **adds** to the factor. |
| Game stays slow after a scene change / death | Nobody called `DeActivate()`; call it in `OnDisable`/`OnDestroy` of the owner. |
| Factor 0 for pausing | Don't: it also sets `fixedDeltaTime` to 0. Pause with `Time.timeScale = 0` directly. |

## Tests

The package ships EditMode tests for `Countdown` and PlayMode tests for `Countdown`, `Follower`,
`Rotator`, `SlowMotion` and `Exploder`. Test asmdefs must reference `Helpers.Runtime`
(plus `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll`). Because the
components' settings are private serialized fields, tests set them through reflection
(`FieldInfo.SetValue`) exactly like the package's own tests — never add public setters to the package.
Always restore `Time.timeScale` / `Time.fixedDeltaTime` in `[TearDown]`.
