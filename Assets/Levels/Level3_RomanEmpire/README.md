# Level 3 - ROMAN EMPIRE

Scene: `Assets/Scenes/Level3.unity` (fragment index 2).

## From the GDD

Enemies: Roman Legionary (sword) and Roman Spearman (longer reach).

Traps: stone platforms, arena spikes, iron saw, crusher, spear launcher.

Boss: the Arena Champion in the Colosseum - holds the 3rd fragment.

## Rules

- Put ALL your new files in this folder (Scripts, Art, Prefabs, Audio). Do not edit other levels' folders.
- Your scene is `Level3`. Only you edit it.
- Reuse the shared scripts in `Assets/Scripts` (PlayerController, EnemyController, EnemyHealth, Hazard, LevelManager, ...).
  If you need to CHANGE a shared script, tell the group first.
- Your boss script must implement `IBoss` (Activate, ResetBoss) and call `FindObjectOfType<LevelManager>().BossDefeated()` when it dies.
  Then drag the boss into LevelManager > Boss. The fragment and portal are already set up.
- Never run `ChronoShift > Level 1 owner > Rebuild ...` (it rebuilds Level 1 and the menus).
