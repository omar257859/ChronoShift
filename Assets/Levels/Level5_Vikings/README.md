# Level 5 - VIKING ERA

Scene: `Assets/Scenes/Level5.unity` (fragment index 4).

## From the GDD

Enemies: Viking Warrior (axe) and Viking Wolf (bites).

Traps: snowy platforms, wooden spikes, swinging axes, falling rocks.

Boss: the Viking Warlord in his fortress - holds the 5th fragment.

## Rules

- Put ALL your new files in this folder (Scripts, Art, Prefabs, Audio). Do not edit other levels' folders.
- Your scene is `Level5`. Only you edit it.
- Reuse the shared scripts in `Assets/Scripts` (PlayerController, EnemyController, EnemyHealth, Hazard, LevelManager, ...).
  If you need to CHANGE a shared script, tell the group first.
- Your boss script must implement `IBoss` (Activate, ResetBoss) and call `FindObjectOfType<LevelManager>().BossDefeated()` when it dies.
  Then drag the boss into LevelManager > Boss. The fragment and portal are already set up.
- Never run `ChronoShift > Level 1 owner > Rebuild ...` (it rebuilds Level 1 and the menus).
