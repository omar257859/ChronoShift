# ChronoShift – Level 6: Vikings, the last level (Omar Nasser)

Unity **2021.3.10f1**. Built and play-tested in Unity: no errors in the Console.

## How to add it to the team project
1. The team project needs these folders under `Assets/` (from the team asset zips, **with their .meta files**):
   - `ChronoShiftCharacters` (only `Player` is used)
   - `ChronoShiftModularBackgrounds` (only `Vikings/PNG` is used)
2. Copy the whole `ChronoShift_Vikings` folder into `Assets/` **together with all of its .meta files**.
3. TextMeshPro is required (Lab 8). If Unity shows "Import TMP Essentials", click it.
4. Open `Assets/ChronoShift_Vikings/Scenes/Vikings.unity` and add it to **File > Build Settings**.
5. Press **Play**. Set the Game view aspect to **16:9**.
6. Vikings is the **last level**: the portal at the end shows the ending message, then goes back to **`MainMenu`** (if it is in Build Settings). The Main Menu buttons load the same scene. If your menu scene has another name, change it on the **LevelManager** object.

Every script is in the `ChronoShift.Vikings` namespace and starts with `Viking...`, so the names won't clash with your teammates' scripts.

## Controls
A / D or arrows: move · Space / W: jump · J: attack · Esc: pause

## Where each lab is used
| Lab | What is used in the level | Where |
|---|---|---|
| 1 | Background built from separate sprites, ordered with Order in Layer | `--- BACKGROUND ---` |
| 2 | Rigidbody2D (Interpolate, Z rotation frozen), BoxCollider2D, Ground layer, `groundCheck` + `OverlapCircle`, `flipX` | `VikingPlayerController` |
| 3 | Animator with parameters **Speed / Height / Grounded**, Idle ↔ Run transitions, **Jumping Motion Blend Tree** (Fall −1, Jump 1), Has Exit Time unchecked | `Animations/Player/VikingPlayer.controller` |
| 4 | Physics Material 2D (no friction), Camera Follow with **Lerp + Clamp** in FixedUpdate, **Particle System** (snow, Box shape) | `VikingCameraFollow`, `Snow (Particle System)` |
| 5 | **Checkpoints + LevelManager + DeadlyDrop**, prefabs, **Hinge Joint 2D** with Limits + Motor (swinging axe) | `VikingCheckpoint`, `VikingLevelManager`, `VikingDeadlyDrop`, `SwingingAxe` |
| 6 | **PlayerStats** (health, immunity, SpriteFlicker, TakeDamage), **EnemyController super class** with inheritance (Warrior / Wolf / Warlord), `Flip()`, walls tagged **"Wall"**, enemies that follow the player, `Instantiate` (rocks, fragment) | `VikingPlayerStats`, `VikingEnemyController` |
| 7 | **Audio Manager** (static instance, 2 AudioSources, PlayMusic / PlaySFX / PlayRandomSFX), item pickup, **static** counter, portal that opens only after the pickup (like hasHeart) | `VikingAudioManager`, `ChronoFragment`, `VikingPortal` |
| 8 | Canvas + **TextMeshPro**, Black/Red/**Green (Filled)** health bar, buttons with **OnClick()** set in the Inspector, scene transitions | `Canvas`, `VikingNavigation` |
| 9 | **Dialogue box** typed letter by letter (Coroutine) with a **Next** button; trigger hitboxes that reduce enemy health (like the bullet) | `VikingDialogueManager`, `SwordHitbox`, `EnemyHitbox` |

Things that come from the design document rather than the labs:
- **Pause with Esc:** uses `Time.timeScale` (a single line of code).
- **Boss gate** that closes behind the player.
- **Falling-rock warning** marker.

## Level design (Vikings flowchart)
| Value | Number |
|---|---|
| Player HP | 100 |
| Player attack | −25 |
| Warrior / Wolf HP | 50 |
| Enemy hit | −10 |
| Trap hit (spikes / axe / rock) | −15 |
| Boss HP | 200 |
| Boss hit | −20 |
| Death | Game Over → Retry at the last checkpoint with HP 100; the boss resets to 200 |
| Falling into a pit | Back to the checkpoint with HP 100 |

**Order of the level:**
1. Village, then the first spikes on their own.
2. Warrior (with a platform above him), then a checkpoint.
3. Wolf, then spikes, then the first axe.
4. Platforms across a pit, then a checkpoint, then two axes.
5. Falling rocks.
6. Spikes + wolf, then a warrior + rock.
7. Boss checkpoint, then the fortress (the gate closes) and the **Viking Warlord**.
8. The last fragment (6/6), then the final portal: the ending.

## About the Viking art
The asset pack has no sprite sheets for the Viking characters. They were cut from the picture in the design document (one pose each).
Their animations (Idle, Walk, Windup, Attack, Hurt, Death) are **Animation clips** that move, tilt and tint the `Visual` child, and they are controlled by Animator parameters exactly like Lab 3.
To use real sprite sheets later, replace the clips in `Animations/Enemies`.

## Sounds
The sound slots are empty. Drag in the Pixabay sounds listed in the design document:
- **Music:** on `AudioManager`.
- **Sword and hurt sounds:** on the `Player`.
- **Attack and hurt sounds:** on the enemy prefabs.
- **Crash sound:** on the `FallingRock` prefab.

## Audio (Lab 7)
`Audio/` holds the background music (Viking_Music, looping on the AudioManager) and the sound effects: sword swing, jump, player hurt, axe swing, wolf bite, enemy hit, enemy death, falling rock, checkpoint, fragment pickup and portal. Every clip is played through `VikingAudioManager.instance.PlaySFX(...)`, as in Lab 7.
The run animation plays at 14 fps, so it reads as running instead of walking.
