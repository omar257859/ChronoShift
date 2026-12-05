# Level 6 - VIKING ERA

Scene: `Assets/Scenes/Level6.unity` (fragment index 5).

## From the GDD

Enemies: Viking Warrior (axe) and Viking Wolf (bites).

Traps: snowy platforms, wooden spikes, swinging axes, falling rocks.

Boss: the Viking Warlord in his fortress - holds the 6th and final fragment.

After this level: the final cutscene (the boy restores the Chrono Device and wakes up).

## Rules

- Put ALL your new files in this folder (Scripts, Art, Prefabs, Audio). Do not edit other levels' folders.
- Your scene is `Level6`. Only you edit it.
- Reuse the shared scripts in `Assets/Scripts` (PlayerController, EnemyController, EnemyHealth, Hazard, LevelManager, ...).
  If you need to CHANGE a shared script, tell the group first.
- Your boss script must implement `IBoss` (Activate, ResetBoss) and call `FindObjectOfType<LevelManager>().BossDefeated()` when it dies.
  Then drag the boss into LevelManager > Boss. The fragment and portal are already set up.
- Never run `ChronoShift > Level 1 owner > Rebuild ...` (it rebuilds Level 1 and the menus).
