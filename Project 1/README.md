# Spears — CS 458 Project 1

A three-level obstacle course. Throw spears to smash crates, shatter boulders and trigger
targets that open gates; dodge everything red; reach the golden pad at the end of Level 3.

## Controls

| Input | Action |
| --- | --- |
| WASD / arrows | Move |
| Mouse | Aim |
| Left click / E | Throw spear |
| Space | Jump |
| Left Shift | Dash |
| Esc | Pause |
| Enter | Start / continue / retry |

## How the requirements are met

| Requirement | Where |
| --- | --- |
| Physics-based player | `PlayerController` moves the `Rigidbody` in `FixedUpdate` and jumps with `AddForce` |
| Projectile | `PlayerController.ThrowSpear()` launches a pooled `Spear`; it breaks `Crate`s and `Boulder`s and trips `Target`s |
| Challenges | `Spinner`, `Pendulum`, `SpikeTrap`, crushers, boulders (`SpawnManager`), gaps, moving platforms (`MoveBackAndForth`) |
| Score | Gems +50, crates +25, targets +100, boulders +10, time bonus per level; `GameManager.UpdateScore()`; reset in `MainManager.NewGame()` |
| Health / loss | 5 health; anything tagged `Hazard` or `FallZone` costs one (`GameManager.UpdateHealth()`); 0 = Game Over screen |
| Win | Reach the object tagged `Goal` in Level 3 = Win screen |
| UI | `Canvas` prefab (TextMeshPro): score, gems, health, timer, hints, pause / level complete / game over / win screens |
| Particles | `Prefabs/FX`: spear impact, gem collect, damage, crate/boulder break, heal, win burst |
| Audio | Looping music on the Main Camera + 12 sound effects played with `AudioSource.PlayOneShot` |

## Extra credit

- **Object pooling** — `ObjectPool.GetPooledObject()` recycles spears and boulders.
- **Unique ability** — dash (Left Shift) with a cooldown read-out on the HUD.
- **Power-up** — hearts restore health.
- **Coroutines** — dash, throw cooldown, knockback, invincibility blink, spike trap cycle, level transitions.
- **Original audio** — music and all SFX were synthesized for this project.

## Coding convention

The scripts follow the Unity *Junior Programmer* (Create with Code) style: one small
`MonoBehaviour` per behaviour, public Inspector variables, component references fetched in
`Start()` (`playerRb`, `playerAudio`, `gameManager = GameObject.Find("Game Manager")...`),
`CompareTag` checks in `OnCollisionEnter` / `OnTriggerEnter`, `Input.GetAxisRaw` / `GetKeyDown`,
`Instantiate` for particles, `InvokeRepeating` for spawning, and a `MainManager` singleton
(`DontDestroyOnLoad`) that carries score and health between scenes.

Because the scripts read the classic `Input` class, **Project Settings > Player > Active Input
Handling** is set to **Both**.

## Project layout

- `Assets/Scenes` — `MainMenu`, `Level1`, `Level2`, `Level3` (all in Build Settings)
- `Assets/Prefabs` — every gameplay object; `Prefabs/FX` holds the particle effects
- `Assets/Scripts` — all gameplay scripts in one folder
- `Assets/TextMesh Pro` — TMP Essential Resources (font used by the UI)
- `Assets/Editor/SpearsGameBuilder*.cs` — the menu **Spears > Build Everything** regenerates the
  materials, prefabs and scenes from code. Re-running it overwrites manual edits to those assets.

## Playing in the editor

Pressing Play always starts from `MainMenu`, whichever scene is open. Untick
**Spears > Play From Main Menu** to play the open level directly.

## Building for Windows

Install *Windows Build Support (Mono)* for this Unity version in Unity Hub, then use
**Spears > Build Windows Player** (output: `Builds/Windows/`), or File > Build Profiles.

See `CREDITS.md` for asset attribution.
