using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Based on Lab 5 (Exercise #15), extended to run the whole Level 1 flow chart:
//  Start level (HP 100) -> explore -> enemies / traps -> (dead or fallen? -> retry level HP 100)
//  -> boss checkpoint (HP 100) -> Cursed Pharaoh (HP 200) -> (player dead? -> retry checkpoint, boss 200)
//  -> boss removed -> fragment 0/6 -> 1/6 -> portal to the Wild West
public class LevelManager : MonoBehaviour
{
    public GameObject CurrentCheckpoint;     //Lab 5: the last checkpoint the player touched

    [Header("Level 1 references")]
    public int fragmentIndex = 0;            //Egypt = fragment #1 (index 0)
    public CursedPharaohBoss boss;
    public GameObject arenaGate;             //stone wall that closes behind the player in the boss fight
    public ChronoFragment fragment;          //hidden until the boss is defeated
    public Portal portal;                    //sealed until the fragment is collected
    public CameraFollow cameraFollow;
    public float arenaCameraMinX = 130f, arenaCameraMaxX = 134f;
    public string mainMenuScene = "MainMenu";

    public bool BossFightStarted { get; private set; }
    public bool BossDefeatedFlag { get; private set; }
    public bool LevelCompleted { get; private set; }
    public int Deaths { get; private set; }

    private Vector3 startPosition;           //where the player respawns before reaching any checkpoint
    private PlayerController player;
    private PlayerStats playerStats;
    private float normalCamMinX, normalCamMaxX;

    void Start()
    {
        CurrentCheckpoint = null;
        player = FindObjectOfType<PlayerController>();
        playerStats = FindObjectOfType<PlayerStats>();
        startPosition = player.transform.position;

        // enemies walk through the player (damage comes from their trigger colliders instead)
        int playerLayer = LayerMask.NameToLayer("Player");
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        if (playerLayer >= 0 && enemyLayer >= 0)
        {
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
            Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);
        }

        if (cameraFollow != null) { normalCamMinX = cameraFollow.minX; normalCamMaxX = cameraFollow.maxX; }
        if (arenaGate != null) arenaGate.SetActive(false);
        if (fragment != null) fragment.gameObject.SetActive(false);
        if (portal != null) portal.SetActive(false);

        // Opening of Level 1 (GDD 5.1.1 story)
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowStory("LEVEL 1  -  ANCIENT EGYPT",
                "The boy wakes up near the pyramids, wearing Egyptian clothes. The damaged Chrono Device beside him has six empty sockets.\n\n" +
                "OBJECTIVE: follow the Chrono Device signal to the temple, defeat the Cursed Pharaoh and recover the first fragment.\n\n" +
                "Watch out for desert scorpions, mummies, bronze spikes, dart launchers, the sun-disc saw and the crusher.",
                "START");
        }
    }

    // Lab 5: move the player to the last checkpoint (or to the level start)
    public void RespawnPlayer()
    {
        if (player == null) return;

        if (CurrentCheckpoint != null)
            player.transform.position = CurrentCheckpoint.transform.position;
        else
            player.transform.position = startPosition;

        player.GetComponent<Rigidbody2D>().velocity = Vector2.zero; //don't keep the falling speed after respawning
    }

    // Called by Checkpoint.cs
    public void ActivateCheckpoint(Checkpoint checkpoint)
    {
        CurrentCheckpoint = checkpoint.gameObject;
        playerStats.RestoreFullHealth();     //"checkpoint activation restores health"
    }

    // Called by PlayerStats when health reaches 0 or the player falls
    public void PlayerDied(bool fell)
    {
        Deaths++;
        StartCoroutine(ShowGameOverAfterDelay(fell));
    }

    IEnumerator ShowGameOverAfterDelay(bool fell)
    {
        yield return new WaitForSeconds(1.0f);
        if (UIManager.Instance != null)
            UIManager.Instance.ShowGameOver(fell, CurrentCheckpoint != null);
    }

    // RETRY button on the Game Over screen
    public void Retry()
    {
        if (UIManager.Instance != null) UIManager.Instance.HideGameOver();

        if (CurrentCheckpoint == null)
        {
            // flowchart: "Retry level, HP 100" -> reload the whole level (enemies come back too)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        // flowchart: "Retry checkpoint, HP 100; boss: 200"
        RespawnPlayer();
        playerStats.Revive();
        if (boss != null && !BossDefeatedFlag)
        {
            boss.ResetBoss();
            BossFightStarted = false;
            if (arenaGate != null) arenaGate.SetActive(false);
            if (UIManager.Instance != null) UIManager.Instance.HideBossBar();
            if (cameraFollow != null) { cameraFollow.minX = normalCamMinX; cameraFollow.maxX = normalCamMaxX; }
        }
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Called by BossArenaTrigger when the player walks into the arena
    public void StartBossFight()
    {
        if (BossFightStarted || BossDefeatedFlag || boss == null) return;
        BossFightStarted = true;
        if (arenaGate != null) arenaGate.SetActive(true);
        if (cameraFollow != null) { cameraFollow.minX = arenaCameraMinX; cameraFollow.maxX = arenaCameraMaxX; }
        boss.Activate();
        AudioManager.Play("boss");
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowBossBar(boss.GetComponent<EnemyHealth>());
            UIManager.Instance.ShowMessage("THE CURSED PHARAOH AWAKENS!\nStay out of his staff range and strike after each attack.", 4f);
        }
    }

    // Called by CursedPharaohBoss when its HP reaches 0
    public void BossDefeated(CursedPharaohBoss defeatedBoss)
    {
        if (BossDefeatedFlag) return;
        BossDefeatedFlag = true;
        StartCoroutine(BossDefeatedSequence());
    }

    IEnumerator BossDefeatedSequence()
    {
        yield return new WaitForSeconds(1.2f);
        if (boss != null) boss.gameObject.SetActive(false);          //"Boss removed"
        if (arenaGate != null) arenaGate.SetActive(false);
        if (cameraFollow != null) { cameraFollow.minX = normalCamMinX; cameraFollow.maxX = normalCamMaxX; }
        if (UIManager.Instance != null) UIManager.Instance.HideBossBar();
        if (fragment != null) fragment.gameObject.SetActive(true);

        // GDD 5.3: a pop-up tells the player where the Chrono Device part is
        if (UIManager.Instance != null)
            UIManager.Instance.ShowMessage("The Cursed Pharaoh is defeated!\nThe Chrono Device fragment fell in front of the temple steps - grab it!", 5f);
    }

    // Called by ChronoFragment when the player picks it up
    public void FragmentCollected()
    {
        GameProgress.CollectFragment(fragmentIndex);
        AudioManager.Play("pickup");
        if (portal != null) portal.SetActive(true);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.RefreshFragments();
            UIManager.Instance.ShowMessage("EGYPT FRAGMENT recovered!  Chrono Device " + GameProgress.FragmentCount() + " / 6\n" +
                                           "The portal to the Wild West is open - step inside!  (Press I to see the inventory)", 5f);
        }
    }

    // Called by Portal when the player enters the active portal
    public void LevelComplete()
    {
        if (LevelCompleted) return;
        LevelCompleted = true;
        player.inputLocked = true;
        AudioManager.Play("portal");
        if (UIManager.Instance != null) UIManager.Instance.ShowLevelComplete(Deaths);
    }
}
