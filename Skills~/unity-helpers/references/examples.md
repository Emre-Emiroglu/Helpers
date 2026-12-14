# Helpers examples

Complete, copy-ready examples (package 1.1.0+). Each one lists the **editor steps** that cannot
be done from code — always pass these on to the user.

## Contents
- [1. Coin pickup (3D trigger)](#1-coin-pickup-3d-trigger)
- [2. Damage on hit (2D collision, several tags)](#2-damage-on-hit-2d-collision-several-tags)
- [3. Damage zone while standing in it (Stay + Countdown)](#3-damage-zone-while-standing-in-it-stay--countdown)
- [4. Round timer with UI and restart](#4-round-timer-with-ui-and-restart)
- [5. Ability cooldown](#5-ability-cooldown)
- [6. Breakable crate that reassembles](#6-breakable-crate-that-reassembles)
- [7. Follow camera with offset](#7-follow-camera-with-offset)
- [8. Spinning pickup that stops when collected](#8-spinning-pickup-that-stops-when-collected)
- [9. Hit-stop and bullet time](#9-hit-stop-and-bullet-time)
- [10. Tests](#10-tests)

## 1. Coin pickup (3D trigger)

Editor steps:
1. Coin: `SphereCollider` with **Is Trigger** on, tag `Coin`.
2. Player (has the `Rigidbody`/`CharacterController` root): add `ContactListener3D`
   (adds a `Rigidbody` if missing — tick **Is Kinematic** if the player is moved by a `CharacterController`),
   **Contact Type** = `Trigger`, **Contactable Tags** = `Coin`. Add `CoinCollector` and drag the listener in.

```csharp
using Helpers.Runtime;
using UnityEngine;

public sealed class CoinCollector : MonoBehaviour
{
    #region Fields
    [SerializeField] private ContactListener3D contactListener;
    [SerializeField] private int coinValue = 1;
    private int _coins;
    #endregion

    #region Core
    private void OnEnable() => contactListener.EnterCallBack += OnContactEnter;
    private void OnDisable() => contactListener.EnterCallBack -= OnContactEnter;
    #endregion

    #region Executes
    // 3D + Trigger → only `collider` is non-null.
    private void OnContactEnter(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
    {
        _coins += coinValue;
        collider.gameObject.SetActive(false);   // or return it to a pool
    }
    #endregion
}
```

## 2. Damage on hit (2D collision, several tags)

Editor steps: enemy with `Collider2D` (not trigger) + `ContactListener2D` (**Contact Type** `Collision`,
**Contactable Tags** `Player`, `PlayerBullet`) + `EnemyHealth`.

```csharp
using Helpers.Runtime;
using UnityEngine;

public sealed class EnemyHealth : MonoBehaviour
{
    #region Fields
    [SerializeField] private ContactListener2D contactListener;
    [SerializeField] private int health = 3;
    [SerializeField] private int contactDamage = 1;
    #endregion

    #region Core
    private void OnEnable() => contactListener.EnterCallBack += OnContactEnter;
    private void OnDisable() => contactListener.EnterCallBack -= OnContactEnter;
    #endregion

    #region Executes
    // 2D + Collision → only `collision2D` is non-null.
    private void OnContactEnter(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
    {
        GameObject other = collision2D.gameObject;

        if (other.CompareTag("PlayerBullet"))
        {
            Destroy(other);
            TakeDamage(1);
        }
        else if (other.TryGetComponent(out PlayerHealth player))   // the project's own component
        {
            player.TakeDamage(contactDamage);
        }
    }

    private void TakeDamage(int amount)
    {
        health -= amount;
        if (health <= 0)
            Destroy(gameObject);
    }
    #endregion
}
```

## 3. Damage zone while standing in it (Stay + Countdown)

`StayCallBack` fires every physics step, so throttle it with a `Countdown`.
Editor steps: zone with a trigger collider + `ContactListener3D` (**Is Kinematic** on the added
`Rigidbody`, **Contact Type** `Trigger`, **Contactable Tags** `Player`) + `DamageZone`.

```csharp
using System;
using Helpers.Runtime;
using UnityEngine;

public sealed class DamageZone : MonoBehaviour
{
    #region Fields
    [SerializeField] private ContactListener3D contactListener;
    [SerializeField] private int damagePerTick = 5;
    [SerializeField] private int tickInterval = 1;          // whole seconds (ChangeCountdown takes int)
    private Countdown _tick;
    private Action _onTick;
    private PlayerHealth _victim;                           // the project's own component
    #endregion

    #region Core
    private void Awake()
    {
        _tick = new Countdown(0f, pause: true);
        _onTick = OnTick;
    }

    private void OnEnable()
    {
        contactListener.EnterCallBack += OnEnter;
        contactListener.ExitCallBack += OnExit;
    }

    private void OnDisable()
    {
        contactListener.EnterCallBack -= OnEnter;
        contactListener.ExitCallBack -= OnExit;
        _victim = null;
        _tick.SetPause(true);
    }
    #endregion

    #region Executes
    private void OnEnter(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
    {
        if (!collider.TryGetComponent(out _victim))
            return;

        _tick.ChangeCountdown(0, true);   // first hit on the next frame
        _tick.SetPause(false);
    }

    private void OnExit(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
    {
        _victim = null;
        _tick.SetPause(true);
    }

    private void OnTick()
    {
        if (_victim == null)
            return;

        _victim.TakeDamage(damagePerTick);
        _tick.ChangeCountdown(tickInterval, true);
        _tick.SetPause(false);            // ending paused the timer → resume for the next tick
    }
    #endregion

    #region Update
    private void Update() => _tick.ExternalUpdate(_onTick);
    #endregion
}
```

## 4. Round timer with UI and restart

Runs in **unscaled** time so slow motion doesn't stretch the round.

```csharp
using System;
using Helpers.Runtime;
using TMPro;
using UnityEngine;

public sealed class RoundTimer : MonoBehaviour
{
    #region Fields
    [SerializeField] private TMP_Text label;
    [SerializeField] private int roundSeconds = 90;
    private Countdown _countdown;
    private Action _onEnded;
    #endregion

    #region Properties
    public event Action RoundEnded;
    public bool IsRunning => !_countdown.IsPause;
    #endregion

    #region Core
    private void Awake()
    {
        _countdown = new Countdown(roundSeconds, pause: true);
        _onEnded = () => RoundEnded?.Invoke();
    }
    #endregion

    #region Executes
    public void StartRound()
    {
        _countdown.ChangeCountdown(roundSeconds, true);
        _countdown.SetPause(false);
    }

    public void Pause(bool pause) => _countdown.SetPause(pause);

    public void AddTime(int seconds) => _countdown.ChangeCountdown(seconds);   // negative = penalty
    #endregion

    #region Update
    private void Update()
    {
        _countdown.ExternalUpdate(_onEnded, unscaled: true);

        int seconds = Mathf.CeilToInt(_countdown.CountDownInternal);
        label.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }
    #endregion
}
```

## 5. Ability cooldown

```csharp
using Helpers.Runtime;
using UnityEngine;

public sealed class DashAbility : MonoBehaviour
{
    #region Fields
    [SerializeField] private float cooldownSeconds = 1.5f;
    private Countdown _cooldown;
    #endregion

    #region Properties
    public bool IsReady => _cooldown.IsPause && _cooldown.CountDownInternal <= 0f;
    public float CooldownProgress => 1f - _cooldown.CountDownInternal / cooldownSeconds;   // for a UI fill
    #endregion

    #region Core
    private void Awake() => _cooldown = new Countdown(0f, pause: true);   // ready at start
    #endregion

    #region Executes
    public bool TryDash()
    {
        if (!IsReady)
            return false;

        // ... dash ...
        _cooldown = new Countdown(cooldownSeconds);   // fractional duration → new instance
        return true;
    }
    #endregion

    #region Update
    private void Update() => _cooldown.ExternalUpdate();   // no callback needed; IsReady polls the state
    #endregion
}
```

## 6. Breakable crate that reassembles

Editor steps:
1. Crate root (no `Rigidbody`) with child pieces. Each piece: `MeshCollider` (**Convex**) or a box
   collider, `Rigidbody` with **Is Kinematic** on and **Use Gravity** off, layer `Pieces`.
2. On the root: `Exploder` — **Finding Type** `Physic`, **Piece Layer** `Pieces`, **Radius** ≈ crate size,
   **Force** 5–20, **Refresh Type** `Smooth`, **Smooth Duration** 1. Optionally **Use Gizmo** to see the radius.
   (Or Finding Type `Inspector` and drag the piece rigidbodies into **Pieces**.)
3. Add `ContactListener3D` on the root (kinematic `Rigidbody`), **Contact Type** `Trigger`, a trigger
   collider around the crate, **Contactable Tags** `PlayerAttack`; add `BreakableCrate`.

```csharp
using System.Collections;
using Helpers.Runtime;
using UnityEngine;

public sealed class BreakableCrate : MonoBehaviour
{
    #region Fields
    [SerializeField] private Exploder exploder;
    [SerializeField] private ContactListener3D contactListener;
    [SerializeField] private float reassembleAfter = 3f;
    private bool _broken;
    #endregion

    #region Core
    private void OnEnable() => contactListener.EnterCallBack += OnHit;
    private void OnDisable() => contactListener.EnterCallBack -= OnHit;
    #endregion

    #region Executes
    private void OnHit(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
    {
        if (_broken)
            return;

        _broken = true;
        exploder.Explode();
        StartCoroutine(ReassembleLater());
    }

    private IEnumerator ReassembleLater()
    {
        yield return new WaitForSeconds(reassembleAfter);
        exploder.Refresh();     // smooth: pieces glide back over Smooth Duration
        _broken = false;
    }
    #endregion
}
```

## 7. Follow camera with offset

`Follower` copies the target exactly, so the offset lives in the hierarchy:

```
CameraRig            ← Follower: Follower = CameraRig, Target = Player, Follow Type = Position,
│                      spaces World/World, Position Lerp = Lerp, Position Lerp Speed = 8,
│                      Can Follow on, With Snap Begin on
└─ Main Camera       ← local position (0, 8, -10), local rotation looking down at the rig
```

```csharp
using Helpers.Runtime;
using UnityEngine;

public sealed class CameraRigController : MonoBehaviour
{
    [SerializeField] private Follower follower;

    public void OnPlayerDied() => follower.SetCanFollow(false);      // before the player is destroyed
    public void OnPlayerRespawned() => follower.SetCanFollow(true);  // same Player object reused
}
```

If the target object itself changes at runtime (new player instance each life), `Follower` has no
`SetTarget`; either reuse/pool the same player object or write a small project-side follower.
For damping, dead zones or collision, use Cinemachine instead.

## 8. Spinning pickup that stops when collected

Editor steps: pickup with `Rotator` (**Axis** `(0,1,0)`, **Speed** 90, **Space** `World`,
**Can Rotate** on), trigger collider, tag `Pickup`.

```csharp
using Helpers.Runtime;
using UnityEngine;

public sealed class Pickup : MonoBehaviour
{
    [SerializeField] private Rotator rotator;
    [SerializeField] private Animator animator;

    public void Collect()
    {
        rotator.SetCanRotate(false);
        animator.SetTrigger("Collected");   // play a pop animation, then disable
    }

    public void ResetPickup() => rotator.SetCanRotate(true);   // when re-used from a pool
}
```

## 9. Hit-stop and bullet time

One owner for the global time scale; durations in **real** time; always restored.

```csharp
using System.Collections;
using Helpers.Runtime;
using UnityEngine;

public sealed class TimeEffects : MonoBehaviour
{
    #region Fields
    private readonly SlowMotion _slowMotion = new();
    private Coroutine _routine;
    #endregion

    #region Executes
    /// Very short freeze-like slowdown on a heavy hit.
    public void HitStop(float realSeconds = 0.08f) => Play(0.05f, realSeconds);

    /// Kill-cam / dodge bullet time.
    public void BulletTime(float realSeconds = 2f) => Play(0.3f, realSeconds);

    private void Play(float factor, float realSeconds)
    {
        if (_routine != null)
            StopCoroutine(_routine);

        _routine = StartCoroutine(PlayRoutine(factor, realSeconds));
    }

    private IEnumerator PlayRoutine(float factor, float realSeconds)
    {
        _slowMotion.ChangeFactor(factor, true);   // isSet: true — otherwise it ADDS to the factor
        _slowMotion.Activate();

        yield return new WaitForSecondsRealtime(realSeconds);   // scaled waits would last 1/factor longer

        _slowMotion.DeActivate();
        _routine = null;
    }
    #endregion

    #region Core
    private void OnDisable()   // scene change, object destroyed, …
    {
        if (_routine == null)
            return;

        StopCoroutine(_routine);
        _routine = null;
        _slowMotion.DeActivate();
    }
    #endregion
}
```

If the project's *Fixed Timestep* isn't 0.02, use the `SafeSlowMotion` wrapper from
`api.md#extending-without-editing-the-package`.

## 10. Tests

EditMode (`Countdown` without `Time`):

```csharp
using Helpers.Runtime;
using NUnit.Framework;

public sealed class CountdownTests
{
    [Test]
    public void ChangeCountdown_AddsSeconds_WhenNotSet()
    {
        Countdown countdown = new Countdown(10f);
        countdown.ChangeCountdown(-3);
        Assert.AreEqual(7f, countdown.CountDownInternal);
    }
}
```

PlayMode (contact logic without physics, by calling `ContactStatus` directly):

```csharp
using System.Collections;
using System.Reflection;
using Helpers.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class CoinCollectorTests
{
    private GameObject _player;
    private GameObject _coin;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(_player);
        Object.Destroy(_coin);
    }

    [UnityTest]
    public IEnumerator EnterCallBack_FiresOnlyForContactableTags()
    {
        _player = new GameObject("Player");
        ContactListener3D listener = _player.AddComponent<ContactListener3D>();
        typeof(ContactListener).GetField("contactableTags", BindingFlags.NonPublic | BindingFlags.Instance)!
            .SetValue(listener, new[] { "Player" });   // "Player" is a built-in tag

        _coin = new GameObject("Coin");
        Collider coinCollider = _coin.AddComponent<SphereCollider>();

        int calls = 0;
        listener.EnterCallBack += (_, _, c, _) => { if (c == coinCollider) calls++; };

        listener.ContactStatus(ContactStatusTypes.Enter, "Player", contactCollider: coinCollider);
        LogAssert.Expect(LogType.Log, "Untagged tag is not in contactableTags");
        listener.ContactStatus(ContactStatusTypes.Enter, "Untagged", contactCollider: coinCollider);

        yield return null;
        Assert.AreEqual(1, calls);
    }
}
```

Restore `Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f;` in `[TearDown]` for any test touching `SlowMotion`.
