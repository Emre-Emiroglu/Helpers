## [1.1.0] - 2026-12-14

### Added
- **Claude Agent Skill** (`Skills~/unity-helpers`): teaches AI assistants which helper fits a need, how each component is set up (Inspector fields vs. code API), how to write the scripts that use them, and how to troubleshoot common problems
  - `SKILL.md`: rules, helper selection table, quick reference, workflow and common mistakes
  - `references/api.md`: every type, field, method, default value, edge case and time-scale interaction
  - `references/examples.md`: complete, game-oriented examples (pickups, damage, round timer, cooldown, breakable crate, follow camera, hit-stop, tests)
  - `templates/`: starting points for a contact handler, a countdown timer component and a slow motion controller
- README section on using the package with AI assistants (the skill is not part of the `.unitypackage`; copy it from the repository)
- README: install instructions for a specific version tag and for the `.unitypackage`
- `ROADMAP.md` with planned features
- Play Mode tests for `Exploder` (physics piece finding, refresh, refresh before explode)

### Changed
- `Exploder`: physics piece search uses the explosion position (including `explosionPosOffset`), matching the gizmo and the force origin
- `Exploder`: `Explode` and `Refresh` stop smooth refreshes that are still running

### Fixed
- `Exploder`: `Physic` finding type never found any pieces (results were written into a zero-length buffer)
- `Exploder`: colliders without a `Rigidbody` no longer cause a `NullReferenceException`, and a rigidbody with several colliders is only added once
- `Exploder`: `Refresh` before `Explode` logs a warning instead of throwing a `NullReferenceException`
- `Exploder`: `Smooth` refresh with a duration of 0 now snaps the pieces back instead of leaving them in place
- `ContactListener`: the "tag is not in contactableTags" log now shows the other object's tag instead of the listener's own tag; a null tag array no longer throws
- README: Countdown example used `ExternalUpdate +=` (does not compile); it now passes the callback to `ExternalUpdate`
- README: contact callback example dereferenced the wrong argument for collision contacts
- `.unitypackage`: test assembly definitions now reference the Runtime assembly shipped in the package (in 1.0.0 they pointed to a missing GUID, so the tests did not compile)

### Removed
- N/A

## [1.0.0] - 2026-01-29

### Added
- Exploder: Added component for managing explosion effects. Features include applying explosion force to pieces with physics-based and manual piece finding support, and refreshing pieces after explosion.
- Countdown: Added class for handling in-game countdown functionality with pause support and countdown value modification.
- ContactListener: Added base class and extensions (ContactListener2D and ContactListener3D) for handling both 2D and 3D collision and trigger events.
- Follower: Added component for the following target transform position and rotation. Includes support for world and local space following, lerping options, and snap placement.
- Rotator: Added component for rotating objects around a specified axis with support for rotation in the world or local space.
- SlowMotion: Added class for slowing down in-game timescale and returning to normal speed.
- Helper enums: Added PiecesFindingTypes, RefreshTypes, FollowTypes, LerpTypes, ContactTypes, and ContactStatusTypes enums.
- Comprehensive test coverage:
  - EditMode tests for verifying Countdown functionality's pause and time modification features.
  - PlayMode tests for runtime behavior validation of Countdown, Follower, Rotator, and SlowMotion components.
  - Test framework with both PlayMode and EditMode testing assemblies.

### Changed
- N/A

### Fixed
- N/A

### Removed
- N/A