# Helpers Roadmap

Planned work after **1.1.0**. Items are grouped by target version; minor versions (1.x) stay
backward compatible, breaking changes wait for 2.0. Order inside a group is the suggested priority.

## 1.2.0 — Code API for the components

Today most settings can only be changed in the Inspector, so components added at runtime can't be configured.
- `Follower`: `SetTarget(Transform)`, `SetFollower(Transform)`, position/rotation offset, `LateUpdate` option (camera use).
- `ContactListener`: `SetContactType(ContactTypes)`, `SetContactableTags(params string[])`, optional `LayerMask` filter.
- `Rotator`: `SetAxis(Vector3)`, `SetSpeed(float)`, `SetSpace(Space)`, unscaled-time option.
- `Exploder`: `SetPieces(IEnumerable<Rigidbody>)`, `Explode(Vector3 position)` overload, `Refreshed` event when a (smooth) refresh ends.

## 1.3.0 — Safer timers and time scale

- `Countdown`: `ChangeCountdown(float, bool)` overload (today `int` only), `Restart(float)`, `IsFinished`, an `Ended` event in addition to the callback argument.
- `SlowMotion`: restore the project's own *Fixed Timestep* instead of the hard-coded 0.02, `IsActive`, guard against factors ≤ 0.
- Optional unscaled-time setting for `Follower`, `Rotator` and `Exploder` smooth refresh.

## 1.4.0 — Quality of life

- `ContactListener`: option to disable the "tag is not in contactableTags" log; typed callbacks per mode (e.g. `TriggerEntered(Collider)`), keeping the current ones.
- `Exploder`: non-allocating piece search, 2D variant (`Rigidbody2D`).
- Custom inspectors that hide fields not used by the selected mode (e.g. Pieces list in `Physic` mode).

## 2.0.0 — Breaking changes (only when needed)

- Replace public `Action` fields of `ContactListener` with events.
- Rename `CountDownInternal` / `IsPause` / `DeActivate` to clearer names.

## Ongoing

- Keep the AI agent skill (`Skills~/unity-helpers`) in sync with every API change.
- Add evaluation prompts for the skill (pickup with tags, round timer, breakable crate, bullet time) and check them on each release.
- Continuous integration running Edit/Play Mode tests (e.g. GameCI).
