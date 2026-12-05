# ChronoShift

2D action-adventure platformer (university project). **Unity 2021.3.10f1** — use exactly this version.

Six levels, one Chrono Device fragment in each. Open `Assets/Scenes/Intro` and press Play.
Full explanation: `ChronoShift_Level1_Guide.docx` and `ChronoShift_Build_From_Zero_Guide.docx`.

## Who builds what

Every level is its **own scene** and its **own folder**, so nobody edits the same files.

| Level | Era | Scene | Your folder | Fragment | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Ancient Egypt | `Scenes/Level1` | (Level 1 owner) | #1 | Done |
| 2 | Wild West | `Scenes/Level2` | `Assets/Levels/Level2_WildWest` | #2 | Template |
| 3 | Roman Empire | `Scenes/Level3` | `Assets/Levels/Level3_RomanEmpire` | #3 | Template |
| 4 | Samurai Era | `Scenes/Level4` | `Assets/Levels/Level4_Samurai` | #4 | Template |
| 5 | Cyberpunk Future | `Scenes/Level5` | `Assets/Levels/Level5_Cyberpunk` | #5 | Done |
| 6 | Viking Era | `Scenes/Level6` | `Assets/Levels/Level6_Vikings` | #6 (final + ending) | Template |

Levels 2–6 already work as small **templates**: the player, camera, HUD, inventory, pause menu, a fragment and a portal
are set up, and the portal leads to the next level. Replace the placeholder ground with your level.
Read the `README.md` inside your level folder (it lists your era's enemies, traps and boss from the GDD).

### What you reuse (do not copy, just use)
- `Prefabs/Player` — the boy (drag it into your scene; keep one per scene)
- `Scripts/Enemies/EnemyController` — make your enemies inherit from it (like `MummyEnemy : EnemyController`)
- `Scripts/Enemies/EnemyHealth`, `Projectile`, `Scripts/Traps/Hazard` (damage 15), `CrusherTrap`, `SawTrap`, `DartLauncher`
- `Scripts/Level/LevelManager` — already in your scene: set **Boss**, **Arena Gate**, the messages
- `Scripts/Level/NPCDialogue` + `UI/DialogueUI` — if your level needs an NPC that talks
- Your boss: a script that implements **`IBoss`** (`Activate()`, `ResetBoss()`) and calls
  `FindObjectOfType<LevelManager>().BossDefeated()` when its HP reaches 0. Look at `CursedPharaohBoss.cs`.

## First time on a new PC

1. Install **Unity Hub** + editor **2021.3.10f1**, and **GitHub Desktop** (or Git for Windows).
2. Accept the GitHub invite, then **GitHub Desktop → File → Clone repository → ChronoShift**,
   to a short path such as `D:\Projects` (not Desktop, not a deep folder).
3. Unity Hub → **Add** → the `ChronoShift` folder. The first open takes 5–10 minutes (Unity rebuilds `Library`).

## Every day

| When | GitHub Desktop | Command line |
| --- | --- | --- |
| Before you start | **Fetch origin → Pull origin** | `git pull` |
| Work in Unity, save (Ctrl+S) | | |
| When you finish a part | write a summary → **Commit to main** | `git add -A` then `git commit -m "Level2: saloon platforms"` |
| Send it | **Push origin** (Pull first if it asks) | `git pull` then `git push` |

Push often (every hour or after each finished part), not once a week.

## Team rules (no conflicts)

- **Only edit your own scene and your own folder.** Shared scripts in `Assets/Scripts`: tell the group before changing one.
- Do **not** change `Intro`, `MainMenu`, `Level1` or `ProjectSettings` unless you agreed with the group.
- Never run **ChronoShift → Level 1 owner → Rebuild ...** (it rebuilds Level1 and the menus from scratch).
- Safe tools for everyone: **ChronoShift → Team → Create Missing Level Scenes** and **Update Build Settings**.
- Always commit the `.meta` file with its asset (GitHub Desktop / `git add -A` do it automatically).
- Never commit `Library/`, `Builds/`, `Temp/` (already in `.gitignore`).
- Test your level from the Main Menu: the **LEVELS 1–6** buttons open any level directly.
- Share the playable game (zip of `Builds/Windows`) in **GitHub → Releases**, not in a commit.

## If GitHub Desktop says "conflict"

- On **your** scene: choose **Use my version**.
- On a scene that is not yours: choose **Use the version from main**, then tell the owner.
- On a script: open it, keep the right lines, delete the `<<<<<<<`, `=======`, `>>>>>>>` lines, then commit.

## Folders

| Folder | What |
| --- | --- |
| `Assets/Scripts` | Shared game code (Player, Enemies, Traps, Level, UI, Core, Testing) |
| `Assets/Levels/LevelN_*` | Each teammate's own level files (Scripts, Art, Prefabs, Audio) |
| `Assets/Scenes` | Intro, MainMenu, Level1 … Level6 |
| `Assets/Prefabs` | Shared prefabs (Player, enemies, traps) |
| `Assets/ChronoShiftArt` | Team art packs (characters, Egypt environment, backgrounds) |
| `Assets/Editor` | `ChronoShiftBuilder.cs` — the ChronoShift menu |
| `Assets/Audio`, `Assets/Video` | Music / sound effects, intro video (`Intro.mp4`) |
