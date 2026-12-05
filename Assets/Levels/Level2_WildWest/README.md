# Level 2 - WILD WEST

Scene: `Assets/Scenes/Level2.unity` (fragment index 1).

## From the GDD

Enemies: Outlaw Cowboy (pistol from range) and Desert Snake (bites on contact).

Traps: wooden platforms, bear traps, dynamite, spiked log.

Boss: the Corrupt Sheriff on his horse - holds the 2nd fragment.

## Rules

- Put ALL your new files in this folder (Scripts, Art, Prefabs, Audio). Do not edit other levels' folders.
- Your scene is `Level2`. Only you edit it.
- Reuse the shared scripts in `Assets/Scripts` (PlayerController, EnemyController, EnemyHealth, Hazard, LevelManager, ...).
  If you need to CHANGE a shared script, tell the group first.
- Your boss script must implement `IBoss` (Activate, ResetBoss) and call `FindObjectOfType<LevelManager>().BossDefeated()` when it dies.
  Then drag the boss into LevelManager > Boss. The fragment and portal are already set up.
- Never run `ChronoShift > Level 1 owner > Rebuild ...` (it rebuilds Level 1 and the menus).
