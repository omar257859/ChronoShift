# Level 4 - SAMURAI ERA

Scene: `Assets/Scenes/Level4.unity` (fragment index 3).

## From the GDD

Enemies: Rogue Samurai (katana) and Ninja Scout (throws shurikens).

Traps: narrow wooden blocks, bamboo spikes, shuriken saw, crusher, arrow launcher.

Boss: the Shadow Samurai in the castle courtyard - holds the 4th fragment.

## Rules

- Put ALL your new files in this folder (Scripts, Art, Prefabs, Audio). Do not edit other levels' folders.
- Your scene is `Level4`. Only you edit it.
- Reuse the shared scripts in `Assets/Scripts` (PlayerController, EnemyController, EnemyHealth, Hazard, LevelManager, ...).
  If you need to CHANGE a shared script, tell the group first.
- Your boss script must implement `IBoss` (Activate, ResetBoss) and call `FindObjectOfType<LevelManager>().BossDefeated()` when it dies.
  Then drag the boss into LevelManager > Boss. The fragment and portal are already set up.
- Never run `ChronoShift > Level 1 owner > Rebuild ...` (it rebuilds Level 1 and the menus).
