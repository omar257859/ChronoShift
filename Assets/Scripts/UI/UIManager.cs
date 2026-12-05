using UnityEngine;
using UnityEngine.UI;

// HUD (health bar, fragments, boss bar), pop-up messages, hints, story panel,
// Game Over screen and Level Complete screen.
public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("HUD")]
    public PlayerStats player;
    public Image healthFill;
    public Text healthText;
    public Text fragmentText;
    public GameObject bossBarRoot;
    public Image bossFill;
    public Text bossNameText;

    [Header("Pop-up message (GDD 5.3)")]
    public GameObject messagePanel;
    public Text messageText;

    [Header("Hints")]
    public GameObject hintPanel;
    public Text hintText;

    [Header("Story / objective panel")]
    public GameObject storyPanel;
    public Text storyTitle;
    public Text storyBody;
    public Text storyButtonText;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public Text gameOverTitle;
    public Text gameOverBody;

    [Header("Level Complete")]
    public GameObject levelCompletePanel;
    public Text levelCompleteBody;

    private EnemyHealth boss;
    private float messageTimer, hintTimer;
    private int storyClosedFrame = -10;

    void Awake()
    {
        Instance = this;
        if (messagePanel != null) messagePanel.SetActive(false);
        if (hintPanel != null) hintPanel.SetActive(false);
        if (storyPanel != null) storyPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
    }

    void Start()
    {
        if (player == null) player = FindObjectOfType<PlayerStats>();
        RefreshFragments();
    }

    void Update()
    {
        // health bar (green -> yellow -> red)
        if (player != null && healthFill != null)
        {
            float t = (float)player.health / player.maxHealth;
            healthFill.fillAmount = t;
            healthFill.color = t > 0.5f ? Color.Lerp(Color.yellow, new Color(0.3f, 0.85f, 0.2f), (t - 0.5f) * 2f)
                                        : Color.Lerp(new Color(0.9f, 0.15f, 0.1f), Color.yellow, t * 2f);
            if (healthText != null) healthText.text = "HP " + player.health + " / " + player.maxHealth;
        }

        if (boss != null && bossFill != null)
            bossFill.fillAmount = (float)boss.health / boss.maxHealth;

        // messages disappear after their time (real time, so they also work while paused)
        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) messagePanel.SetActive(false);
        }
        if (hintTimer > 0f)
        {
            hintTimer -= Time.unscaledDeltaTime;
            if (hintTimer <= 0f) hintPanel.SetActive(false);
        }

        // Enter / Space closes the story panel
        if (storyPanel != null && storyPanel.activeSelf &&
            (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            CloseStory();
    }

    // true while a full-screen panel is open (the player must not move)
    public bool BlocksGameplayInput()
    {
        return (storyPanel != null && storyPanel.activeSelf)
            || (gameOverPanel != null && gameOverPanel.activeSelf)
            || (levelCompletePanel != null && levelCompletePanel.activeSelf)
            || Time.frameCount - storyClosedFrame < 2
            || DialogueUI.BlocksInput;
    }

    // story panel OR an NPC conversation (pause and inventory stay closed meanwhile)
    public bool IsStoryOpen { get { return (storyPanel != null && storyPanel.activeSelf) || DialogueUI.IsOpen; } }
    public bool IsEndScreenOpen
    {
        get
        {
            return (gameOverPanel != null && gameOverPanel.activeSelf) || (levelCompletePanel != null && levelCompletePanel.activeSelf);
        }
    }

    // ---------------- story ----------------
    public void ShowStory(string title, string body, string button)
    {
        storyTitle.text = title;
        storyBody.text = body;
        storyButtonText.text = button;
        storyPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseStory()
    {
        storyPanel.SetActive(false);
        Time.timeScale = 1f;
        storyClosedFrame = Time.frameCount;
        AudioManager.Play("click");
        ShowHint("Arrows / A D : move     SPACE : jump     X / J : sword     SHIFT : dodge     I : inventory     ESC : pause", 7f);
    }

    // ---------------- messages ----------------
    public void ShowMessage(string text, float seconds)
    {
        messageText.text = text;
        messagePanel.SetActive(true);
        messageTimer = seconds;
    }

    public void ShowHint(string text, float seconds)
    {
        hintText.text = text;
        hintPanel.SetActive(true);
        hintTimer = seconds;
    }

    public bool IsMessageVisible { get { return messagePanel != null && messagePanel.activeSelf; } }
    public string CurrentMessage { get { return messageText != null ? messageText.text : ""; } }

    // ---------------- HUD ----------------
    public void RefreshFragments()
    {
        if (fragmentText != null)
            fragmentText.text = "CHRONO FRAGMENTS  " + GameProgress.FragmentCount() + " / " + GameProgress.TotalFragments;
    }

    public void ShowBossBar(EnemyHealth bossHealth)
    {
        boss = bossHealth;
        if (bossNameText != null) bossNameText.text = bossHealth.displayName.ToUpper();
        bossBarRoot.SetActive(true);
    }

    public void HideBossBar()
    {
        boss = null;
        bossBarRoot.SetActive(false);
    }

    // ---------------- Game Over (GDD 4.1.4: retry with full health or return to the Main Menu) ----------------
    public void ShowGameOver(bool fell, bool hasCheckpoint)
    {
        gameOverTitle.text = fell ? "YOU FELL!" : "YOU WERE DEFEATED";
        gameOverBody.text = hasCheckpoint
            ? "Retry from the BOSS CHECKPOINT with HP 100.\nThe Cursed Pharaoh will be back to HP 200."
            : "Retry Level 1 from the start with HP 100.";
        gameOverPanel.SetActive(true);
    }

    public void HideGameOver()
    {
        gameOverPanel.SetActive(false);
    }

    public bool IsGameOverVisible { get { return gameOverPanel != null && gameOverPanel.activeSelf; } }

    // ---------------- Level Complete ----------------
    public void ShowLevelComplete(int deaths)
    {
        LevelManager lm = FindObjectOfType<LevelManager>();
        string era = lm != null ? lm.EraName : "THIS ERA";
        string next = lm != null ? lm.NextEraName : "THE NEXT ERA";
        string where = lm != null && lm.HasNextLevel
            ? "The portal is taking you to the " + next + "..."
            : (GameProgress.FragmentCount() >= 6 ? "All six fragments! The Chrono Device can take you HOME."
                                                  : "The " + next + " level is not in the game yet.");
        levelCompleteBody.text = era + " is complete!\n\nChrono Device fragments: " + GameProgress.FragmentCount() + " / 6\n" +
                                 "Retries used: " + deaths + "\n\n" + where;
        if (nextLevelButton != null) nextLevelButton.SetActive(lm != null && lm.HasNextLevel);
        levelCompletePanel.SetActive(true);
    }

    [Header("Level Complete buttons")]
    public GameObject nextLevelButton;

    public void OnNextLevelButton()
    {
        AudioManager.Play("click");
        FindObjectOfType<LevelManager>().GoToNextLevel();
    }

    public bool IsLevelCompleteVisible { get { return levelCompletePanel != null && levelCompletePanel.activeSelf; } }

    // ---------------- buttons ----------------
    public void OnRetryButton()
    {
        AudioManager.Play("click");
        FindObjectOfType<LevelManager>().Retry();
    }

    public void OnMainMenuButton()
    {
        AudioManager.Play("click");
        FindObjectOfType<LevelManager>().GoToMainMenu();
    }

    public void OnPlayAgainButton()
    {
        AudioManager.Play("click");
        FindObjectOfType<LevelManager>().RestartLevel();
    }
}
