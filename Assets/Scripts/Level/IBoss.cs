// Every level's boss implements this, so the same LevelManager runs all 6 levels.
// Level 1: CursedPharaohBoss.  Level 2: the Corrupt Sheriff script your team writes, and so on.
// When the boss dies, call  FindObjectOfType<LevelManager>().BossDefeated();
public interface IBoss
{
    void Activate();      // the fight starts (player walked into the arena)
    void ResetBoss();     // the player died in the fight: put the boss back to full health and its start position
}
