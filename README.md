# Helpers
Helpers is a helper package designed to streamline common tasks in Unity projects. It offers various helper functions for tasks like handling contact events, managing countdowns, applying explosion effects, following objects, rotating objects, and implementing slow motion. This package aims to make Unity development faster and easier by providing essential tools right out of the box.

## Features
Helpers offers the following capabilities:
* Contact Handling: Abstract base class and concrete implementations for managing 2D and 3D collision and trigger events with tag filtering and callbacks.
* Countdown Timer: A flexible countdown timer class with pause, resume, and value manipulation functionalities, including optional unscaled time updates and end callbacks.
* Explosion Effects: A component to apply explosion forces to nearby rigidbodies and optionally refresh them to their original positions with smooth or instant transitions.
* Object Following: A component to make a GameObject smoothly or instantly follow the position and/or rotation of a target Transform in the world or local space.
* Object Rotation: A component to rotate a GameObject around a specified axis with a defined speed in the world or local space.
* Slow Motion: A class to easily activate and deactivate slow-motion effects by adjusting the timescale.
* AI Agent Skill: A Claude skill (`Skills~/unity-helpers`) that teaches AI coding assistants how to use every helper correctly (see [Using with AI assistants](#using-with-ai-assistants-claude-skill)).

## Getting Started
Install via UPM with git URL

`https://github.com/Emre-Emiroglu/Helpers.git`

To install a specific version, append its tag, e.g. `https://github.com/Emre-Emiroglu/Helpers.git#Helpers-1.1.0`.

Or download the `.unitypackage` from the [Releases](https://github.com/Emre-Emiroglu/Helpers/releases) page and import it via *Assets → Import Package → Custom Package*. It is installed under `Assets/Helpers/`.

Clone the repository
```bash
git clone https://github.com/Emre-Emiroglu/Helpers.git
```
This project is developed using Unity version 6000.2.6f2.

## Usage
* Contact Handling:
    * Add either the `ContactListener2D` or `ContactListener3D` script to a GameObject with a corresponding `Rigidbody2D` or `Rigidbody` component.
    * In the Inspector, configure the Contact Listener Settings:
      * Set the Contact Type to either `Collision` or `Trigger`.
      * Add the tags of the GameObjects you want to interact with to the Contactable Tags array.
    * Access the `EnterCallBack`, `StayCallBack`, and `ExitCallBack` actions from your other scripts to subscribe your custom methods that will be executed upon contact events. Subscribe with `+=` (in `OnEnable`) and unsubscribe with `-=` (in `OnDisable`).
    * The callbacks provide `Collision`, `Collision2D`, `Collider`, and `Collider2D` arguments, but only **one** of them is set, depending on the listener and the Contact Type:

      | Listener | Contact Type | Set argument |
      |---|---|---|
      | `ContactListener3D` | `Collision` | `Collision` |
      | `ContactListener2D` | `Collision` | `Collision2D` |
      | `ContactListener3D` | `Trigger` | `Collider` |
      | `ContactListener2D` | `Trigger` | `Collider2D` |

        ```csharp
        void OnEnable()
        {
           contactListener.EnterCallBack += OnContactEnter;
           contactListener.ExitCallBack += OnContactExit;
        }

        void OnDisable()
        {
           contactListener.EnterCallBack -= OnContactEnter;
           contactListener.ExitCallBack -= OnContactExit;
        }

        void OnContactEnter(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
        {
           Debug.Log("Contact Enter with: " + GetOther(collision, collision2D, collider, collider2D).name);
           // Your custom enter logic here
        }

        void OnContactExit(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
        {
           Debug.Log("Contact Exit with: " + GetOther(collision, collision2D, collider, collider2D).name);
           // Your custom exit logic here
        }

        static GameObject GetOther(Collision collision, Collision2D collision2D, Collider collider, Collider2D collider2D)
        {
           if (collision != null) return collision.gameObject;
           if (collision2D != null) return collision2D.gameObject;
           if (collider != null) return collider.gameObject;
           return collider2D.gameObject;
        }
        ```

* Countdown Timer:
    * Create an instance of the `Countdown` class in your script, providing the initial duration.
    * Call the `ExternalUpdate()` method in your `Update()` loop to decrement the timer. You can optionally pass an `Action` to be executed when the countdown finishes, and `unscaled: true` to ignore `Time.timeScale`.
    * When the countdown finishes it is clamped to 0 and paused. To start it again, call `ChangeCountdown(seconds, true)` and `SetPause(false)`.
        ```csharp
        private Countdown timer;
        public float initialTime = 5f;
        
        void Start()
        {
           timer = new Countdown(initialTime);
        }
      
        void Update()
        {
           timer.ExternalUpdate(OnTimerEnd);
           Debug.Log("Timer: " + timer.CountDownInternal);
        }

        void OnTimerEnd()
        {
           Debug.Log("Timer finished!");
           // Your timer end logic here
        }
        ```

* Explosion Effects:
    * Add the `Exploder` script to a GameObject that will initiate the explosion.
    * Configure the explosion parameters (radius, force, etc.) and refresh settings in the Inspector.
    * Pieces need a collider and a `Rigidbody` that starts kinematic with gravity off. With the `Physic` finding type, every rigidbody on the Piece Layer within the radius is used, so put the pieces on a dedicated layer; with `Inspector`, assign them to the Pieces list.
    * Call the `Explode()` method to trigger the explosion and `Refresh()` to reset the affected pieces.
        ```csharp
        public Exploder exploder;
        
        void Update()
        {
           if (Input.GetKeyDown(KeyCode.Space))
           {
              exploder.Explode();
           }
           if (Input.GetKeyDown(KeyCode.R))
           {
              exploder.Refresh();
           }
        }
        ```

* Object Following:
    * Add the `Follower` script to the GameObject you want to follow another.
    * In the Inspector, assign the Follower Transform and the Target Transform.
    * Configure the following type (position, rotation, or both), space types (world or local), and lerp settings (smooth or instant, and speed).
    * Enable the Can Follow checkbox to start the following behavior.

* Object Rotation:
    * Add the `Rotator` script to the GameObject you want to rotate.
    * In the Inspector, set the Space (world or local), Axis of rotation, and Speed.
    * Enable the Can Rotate checkbox to start the rotation.

* Slow Motion:
    * Create an instance of the SlowMotion class.
    * Use the `Activate()` method to enable slow motion and `DeActivate()` to return to normal time. You can adjust the slow-motion factor using `ChangeFactor()`.
        ```csharp
        private SlowMotion slowMotion = new SlowMotion();
        public float slowMotionFactor = 0.25f;
        
        void Update()
        {
           if (Input.GetKeyDown(KeyCode.S))
           {
              slowMotion.ChangeFactor(slowMotionFactor, true);
              slowMotion.Activate();
           }
           if (Input.GetKeyUp(KeyCode.S))
           {
              slowMotion.DeActivate();
           }
        }
        ```

## Using with AI assistants (Claude Skill)
The package ships an [Agent Skill](https://docs.claude.com/en/docs/agents-and-tools/agent-skills/overview) in
`Skills~/unity-helpers/` that teaches AI coding assistants (Claude Code, Claude.ai, etc.) which helper fits a need,
how each component is set up (Inspector fields vs. code API), how to write the scripts that use them, and how to
troubleshoot common problems.
(The `~` suffix makes Unity ignore the folder, so it adds nothing to your project build.)

The skill contains:
- `SKILL.md` – rules, helper selection table, quick reference, workflow and common mistakes
- `references/api.md` – every type, field, method, default value and edge case
- `references/examples.md` – complete, game-oriented examples (pickups, damage zones, round timer, cooldown, breakable crate, follow camera, hit-stop, tests)
- `templates/` – starting points for a contact handler, a countdown timer component and a slow motion controller

**Claude Code** – copy the folder into your Unity project's skills directory:

```bash
mkdir -p .claude/skills && cp -r Packages/com.emreemiroglu.helpers/Skills~/unity-helpers .claude/skills/
```

If the package was installed via git URL, it lives in `Library/PackageCache/com.emreemiroglu.helpers@<hash>/` instead;
or clone this repository and copy the folder from there. Use `~/.claude/skills/` to make it available in all projects.

> **Installed from a `.unitypackage`?** The skill is not included there: Unity does not import or export folders ending
> with `~`. Copy `Skills~/unity-helpers` from this repository instead.

**Claude.ai / Claude Desktop** – zip the `unity-helpers` folder and upload it under *Settings → Capabilities → Skills*.

Then just ask, e.g. *"Collect coins when the player touches them"*, *"Add a 90-second round timer that ignores slow motion"*,
*"Make this crate break apart and reassemble"* or *"Add a short hit-stop when the boss is hit"*.

## Roadmap
Planned features for upcoming versions are listed in [ROADMAP.md](ROADMAP.md).

## Acknowledgments
Special thanks to the Unity community for their invaluable resources and tools.

For more information, visit the GitHub repository.
