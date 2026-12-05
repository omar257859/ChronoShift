using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Based on Lab 5 (Exercise #15), extended to run a whole level of the flow chart.
// The SAME script runs all 6 levels - only the values in the Inspector change:
//  Start level (HP 100) -> explore -> enemies / traps -> (dead or fallen? -> retry level HP 100)
//  -> boss checkpoint (HP 100) -> boss -> (player dead? -> retry checkpoint, boss back to full HP)
//  -> boss removed -> fragment n/6 -> portal to the next level
public class LevelManager : MonoBehaviour
{
    public GameObject CurrentCheckpoint;     //Lab 5: the last checkpoint the player touched

    [Header("This level")]
    public int fragmentIndex = 0;            //0 Egypt, 1 Wild West, 2 Roman Empire, 3 Samurai, 4 Cyberpunk, 5 Vikings (final)
    public string nextScene = "Level2";      //scene the portal leads to ("" = last level)
    public string mainMenuScene = "MainMenu";
    public string levelTitle = "LEVEL 1  -  ANCIENT EGYPT";
    [TextArea(4, 10)] public string levelStory = "";
    [TextArea(2, 4)] public string bossIntroMessage = "THE BOSS AWAKENS!";
    [TextArea(2, 4)] public string fragmentHintMessage = "The boss is defeated! Grab the Chrono Device fragment!";

    [Header("References")]
    public GameObject boss;                  //any object with a script that implements IBoss + an EnemyHealth (can be empty)
    public GameObject arenaGate;             //wall that closes behind the player in the boss fight (optional)
    public ChronoFragment fragment;          //hidden until the boss is defeated (visible from the start if there is no boss)
    public Portal portal;                    //sealed until the fragment is collected
    public CameraFollow cameraFollow;
    public float arenaCameraMinX = 130f, arenaCameraMaxX = 134f;

    public bool BossFightStarted { get; private set; }
    public bool BossDefeatedFlag { get; private set; }
    public bool LevelCompleted { get; private set; }
    public int Deaths { get; private set; }

    private Vector3 startPosition;           //where the player respawns before reaching any checkpoint
    private PlayerController player;
    private PlayerStats playerStats;
    private float normalCamMinX, normalCamMaxX;
    private IBoss bossLogic;

    public string EraName { get { return GameProgress.EraNames[Mathf.Clamp(fragmentIndex, 0, 5)]; } }
    public string NextEraName { get { return fragmentIndex < 5 ? GameProgress.EraNames[fragmentIndex + 1] : "HOME"; } }

    void Start()
    {
        CurrentCheckpoint = null;
        player = FindObjectOfType<PlayerController>();
        playerStats = FindObjectOfType<PlayerStats>();
        startPosition = player.transform.position;
        if (boss != null) bossLogic = boss.GetComponent<IBoss>();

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
        if (fragment != null) fragment.gameObject.SetActive(bossLogic == null);   // no boss yet -> fragment is just lying there
        if (portal != null) portal.SetActive(false);

        if (UIManager.Instance != null && levelStory != "")
            UIManager.Instance.ShowStory(levelTitle, levelStory, "START");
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

        // flowchart: "Retry checkpoint, HP 100; boss: full HP"
        RespawnPlayer();
        playerStats.Revive();
        if (bossLogic != null && !BossDefeatedFlag)
        {
            bossLogic.ResetBoss();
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

    // NEXT LEVEL button on the Level Complete screen
    public void GoToNextLevel()
    {
        Time.timeScale = 1f;
        if (nextScene != "" && Application.CanStreamedLevelBeLoaded(nextScene))
            SceneManager.LoadScene(nextScene);
        else
            SceneManager.LoadScene(mainMenuScene);
    }

    public bool HasNextLevel { get { return nextScene != "" && Application.CanStreamedLevelBeLoaded(nextScene); } }

    // Called by BossArenaTrigger when the player walks into the arena
    public void StartBossFight()
    {
        if (BossFightStarted || BossDefeatedFlag || bossLogic == null) return;
        BossFightStarted = true;
        if (arenaGate != null) arenaGate.SetActive(true);
        if (cameraFollow != null) { cameraFollow.minX = arenaCameraMinX; cameraFollow.maxX = arenaCameraMaxX; }
        bossLogic.Activate();
        AudioManager.Play("boss");
        if (UIManager.Instance != null)
        {
            EnemyHealth hp = boss.GetComponent<EnemyHealth>();
            if (hp != null) UIManager.Instance.ShowBossBar(hp);
            UIManager.Instance.ShowMessage(bossIntroMessage, 4f);
        }
    }

    // Called by the boss script when its HP reaches 0
    public void BossDefeated()
    {
        if (BossDefeatedFlag) return;
        BossDefeatedFlag = true;
        StartCoroutine(BossDefeatedSequence());
    }

    IEnumerator BossDefeatedSequence()
    {
        yield return new WaitForSeconds(1.2f);
        if (boss != null) boss.SetActive(false);                       //"Boss removed"
        if (arenaGate != null) arenaGate.SetActive(false);
        if (cameraFollow != null) { cameraFollow.minX = normalCamMinX; cameraFollow.maxX = normalCamMaxX; }
        if (UIManager.Instance != null) UIManager.Instance.HideBossBar();
        if (fragment != null) fragment.gameObject.SetActive(true);

        // GDD 5.3: a pop-up tells the player where the Chrono Device part is
        if (UIManager.Instance != null)
            UIManager.Instance.ShowMessage(fragmentHintMessage, 5f);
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
            UIManager.Instance.ShowMessage(EraName + " FRAGMENT recovered!  Chrono Device " + GameProgress.FragmentCount() + " / 6\n" +
                                           "The portal is open - step inside!  (Press I to see the inventory)", 5f);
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
