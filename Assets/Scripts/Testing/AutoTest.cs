using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// Automatic play test of Level 1.
// It does NOTHING in normal play. It only runs when the game is started with:  ChronoShift.exe -autotest
// It drives the player like a bot (run, jump, attack, dodge), checks every rule of the
// Level 1 flowchart, writes AutoTest_Report.txt and takes screenshots, then quits.
public class AutoTest : MonoBehaviour
{
    static bool running;

    private string outDir;
    private StringBuilder report = new StringBuilder();
    private int passed, failed;

    private LevelManager lm;
    private PlayerController pc;
    private PlayerStats ps;
    private Rigidbody2D rb;
    private UIManager ui;
    private InventoryUI inv;
    private PauseMenu pause;
    private CameraFollow cam;

    void Awake()
    {
        bool requested = Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0;
        if (!requested || running)
        {
            if (running) Destroy(gameObject); else enabled = false;
            return;
        }
        running = true;
        transform.SetParent(null);          // DontDestroyOnLoad needs a root object
        DontDestroyOnLoad(gameObject);

        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-autotestOut");
        outDir = (i >= 0 && i + 1 < args.Length) ? args[i + 1] : Application.persistentDataPath;
        Directory.CreateDirectory(outDir);
        StartCoroutine(Run());
    }

    // ------------------------------------------------------------------ helpers
    void Log(string s)
    {
        report.AppendLine(s);
        Debug.Log("[AutoTest] " + s);
    }

    void Check(string name, bool ok, string detail = "")
    {
        if (ok) passed++; else failed++;
        Log((ok ? "PASS  " : "FAIL  ") + name + (detail != "" ? "   (" + detail + ")" : ""));
    }

    void Refs()
    {
        lm = FindObjectOfType<LevelManager>();
        pc = FindObjectOfType<PlayerController>();
        ps = FindObjectOfType<PlayerStats>();
        rb = pc.GetComponent<Rigidbody2D>();
        ui = FindObjectOfType<UIManager>();
        inv = FindObjectOfType<InventoryUI>();
        pause = FindObjectOfType<PauseMenu>();
        cam = FindObjectOfType<CameraFollow>();
        pc.botControl = true;
        pc.botMove = 0f;
    }

    IEnumerator Wait(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
    }

    void Teleport(float x, float y)
    {
        pc.transform.position = new Vector3(x, y + 0.05f, 0f);
        rb.velocity = Vector2.zero;
        pc.hurtTimer = 0f;
        if (cam != null) cam.SnapToTarget();
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
        yield return new WaitForSecondsRealtime(0.3f);
        Log("      screenshot " + name + ".png");
    }

    IEnumerator Heal()
    {
        if (!lm.BossFightStarted) Teleport(2f, 0f);   // safe spot away from enemies
        yield return Wait(1.1f);            // let the immunity frames end
        ps.isImmune = false;
        ps.RestoreFullHealth();
        if (ps.sr != null) ps.sr.enabled = true;
    }

    // waits until the player's health changes, returns via 'result[0]' the health lost
    IEnumerator WaitForDamage(float timeout, int[] result)
    {
        int before = ps.health;
        float t = 0f;
        while (t < timeout && ps.health == before && !ps.isDead)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        result[0] = before - ps.health;
    }

    // running jump from (fromX, fromTop) towards a landing spot
    IEnumerator JumpTest(string name, float fromX, float fromTop, float targetX, float targetTop, bool teleport = true)
    {
        if (teleport)
        {
            Teleport(fromX, fromTop);
            yield return Wait(0.4f);
        }
        pc.facingRight = true;
        pc.botMove = 1f;
        pc.botJumpHeld = true;
        pc.botJump = true;
        float startY = pc.transform.position.y, apexY = startY, apexX = 0f;
        bool startedGrounded = pc.IsGrounded;
        float t = 0f;
        bool leftGround = false;
        while (t < 2.5f)
        {
            t += Time.unscaledDeltaTime;
            if (pc.transform.position.y > apexY) { apexY = pc.transform.position.y; apexX = pc.transform.position.x; }
            if (pc.transform.position.x >= targetX) pc.botMove = 0f;
            if (!pc.IsGrounded) leftGround = true;
            if (leftGround && t > 0.3f && pc.IsGrounded) break;
            if (ps.isDead) break;
            yield return null;
        }
        pc.botMove = 0f;
        pc.botJumpHeld = false;
        yield return Wait(0.15f);
        float x = pc.transform.position.x, y = pc.transform.position.y;
        bool ok = !ps.isDead && pc.IsGrounded && Mathf.Abs(y - targetTop) < 0.4f && Mathf.Abs(x - targetX) < 2.2f;
        Check("Jump: " + name, ok, string.Format("landed at x={0:F2} y={1:F2}, wanted x~{2} top={3}, grounded at start={4}, apex y={5:F2} at x={6:F2}", x, y, targetX, targetTop, startedGrounded, apexY, apexX));
        if (ps.isDead) yield return RecoverFromDeath();
    }

    void SetStalkerActive(bool on)
    {
        foreach (StalkerEnemy s in Resources.FindObjectsOfTypeAll<StalkerEnemy>())
            if (s.gameObject.scene.IsValid()) s.gameObject.SetActive(on);
    }

    // the bot died during a test: bring it back without reloading the level
    IEnumerator RecoverFromDeath()
    {
        yield return Wait(1.3f);
        ui.HideGameOver();
        ps.Revive();
        Teleport(2f, 0f);
        yield return Wait(0.3f);
        Log("      (player revived after falling, tests continue)");
    }

    void LogPlatforms()
    {
        foreach (PlatformEffector2D e in FindObjectsOfType<PlatformEffector2D>())
        {
            Bounds b = e.GetComponent<Collider2D>().bounds;
            Log(string.Format("      {0}: x {1:F2} .. {2:F2}, top y {3:F2}", e.name, b.min.x, b.max.x, b.max.y));
        }
        Log(string.Format("      player collider width {0:F2}", pc.GetComponent<Collider2D>().bounds.size.x));
    }

    // ------------------------------------------------------------------ the test
    IEnumerator Run()
    {
        Log("ChronoShift - Level 1 automatic play test   " + DateTime.Now);
        Log("Screen " + Screen.width + "x" + Screen.height);
        GameProgress.ResetProgress();
        yield return Wait(1.0f);
        Refs();
        SetStalkerActive(false);      // the hunter gets its own test (section 6b), it would disturb the others

        // ---------- 1. start of the level ----------
        Log("");
        Log("== 1. Start level ==");
        Check("Objective/story panel is shown at the start", ui.IsStoryOpen);
        Check("Game is paused while the story is open", Time.timeScale == 0f);
        yield return Shot("01_level_intro");
        ui.CloseStory();
        yield return Wait(0.5f);
        Check("Game resumes after START", Time.timeScale == 1f);
        Check("Player starts with HP 100", ps.health == 100, "HP=" + ps.health);
        Check("HUD shows fragments 0 / 6", ui.fragmentText.text.Contains("0 / 6"), ui.fragmentText.text);
        yield return Shot("02_start");

        // sound check: is the music playing and does the game really output sound?
        yield return Wait(1.0f);
        float[] samples = new float[2048];
        float sum = 0f, rms = 0f;
        for (int i = 0; i < 10; i++)          // loudest of 10 readings over one second
        {
            yield return Wait(0.1f);
            AudioListener.GetOutputData(samples, 0);
            sum = 0f;
            foreach (float s in samples) sum += s * s;
            rms = Mathf.Max(rms, Mathf.Sqrt(sum / samples.Length));
        }
        Check("Egyptian music clip is loaded and playing", AudioManager.Instance != null && AudioManager.Instance.IsMusicPlaying,
              AudioManager.Instance != null && AudioManager.Instance.music != null ? AudioManager.Instance.music.name : "no clip");
        Check("Game is really outputting sound", rms > 0.001f, "output level " + rms.ToString("F4") + ", master volume " + AudioListener.volume);
        AudioConfiguration cfg = AudioSettings.GetConfiguration();
        AudioSource[] sources = FindObjectsOfType<AudioSource>();
        Log("      audio: rate " + AudioSettings.outputSampleRate + ", speakers " + cfg.speakerMode + ", buffer " + cfg.dspBufferSize +
            ", listeners " + FindObjectsOfType<AudioListener>().Length + ", paused " + AudioListener.pause + ", sources " + sources.Length);
        foreach (AudioSource a in sources)
            Log("      source on " + a.name + ": clip " + (a.clip != null ? a.clip.name + " (" + a.clip.loadState + ", " + a.clip.length.ToString("F1") + "s)" : "none") +
                ", playing " + a.isPlaying + ", time " + a.time.ToString("F2") + ", vol " + a.volume + ", mute " + a.mute + ", enabled " + a.enabled);
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-audioonly") >= 0)
        {
            AudioManager.Play("sword");
            yield return Wait(0.1f);
            AudioListener.GetOutputData(samples, 0);
            sum = 0f; foreach (float s in samples) sum += s * s;
            Log("      after sword sound: output level " + Mathf.Sqrt(sum / samples.Length).ToString("F4"));
            for (int i = 0; i < 20; i++)
            {
                yield return Wait(0.5f);
                AudioListener.GetOutputData(samples, 0);
                sum = 0f; foreach (float s in samples) sum += s * s;
                Log("      music only, t=" + sources[0].time.ToString("F1") + "s: level " + Mathf.Sqrt(sum / samples.Length).ToString("F4"));
            }
            File.WriteAllText(Path.Combine(outDir, "AutoTest_Report.txt"), report.ToString());
            Application.Quit();
            yield break;
        }

        // ---------- 1b. the Time Keeper NPC ----------
        Log("");
        Log("== 1b. Time Keeper NPC ==");
        NPCDialogue npc = FindObjectOfType<NPCDialogue>();
        Check("Time Keeper NPC is in the level", npc != null);
        Teleport(LevelLayout.NpcX - 1.5f, 0f);
        for (float t = 0; t < 2f && !DialogueUI.IsOpen; t += Time.unscaledDeltaTime) yield return null;
        Check("Conversation starts when the player walks up to the NPC", DialogueUI.IsOpen);
        Check("Game is paused during the conversation", Time.timeScale == 0f);
        yield return Wait(1.2f);
        yield return Shot("05_npc_dialogue");
        string firstLine = DialogueUI.Instance.bodyText.text;
        bool mentionsSix = false;
        for (int i = 0; i < 30 && DialogueUI.IsOpen; i++)
        {
            DialogueUI.Instance.Advance();      // finish the line (or go to the next one)
            if (DialogueUI.IsOpen && DialogueUI.Instance.bodyText.text.Contains("SIX")) mentionsSix = true;
            if (DialogueUI.IsOpen) DialogueUI.Instance.Advance();
            if (DialogueUI.IsOpen && DialogueUI.Instance.bodyText.text.Contains("SIX")) mentionsSix = true;
            yield return Wait(0.05f);
        }
        Check("NPC explains the 6 levels / 6 fragments", mentionsSix);
        Check("Conversation closes and the game continues", !DialogueUI.IsOpen && Time.timeScale == 1f && npc.HasTalked);
        yield return Wait(0.3f);
        Teleport(0f, 0f);
        yield return Wait(0.4f);

        // ---------- 2. movement ----------
        Log("");
        Log("== 2. Movement ==");
        float x0 = pc.transform.position.x;
        pc.botMove = 1f;
        yield return Wait(1.0f);
        pc.botMove = 0f;
        Check("Run right (6 units/s)", pc.transform.position.x > x0 + 4f, "moved " + (pc.transform.position.x - x0).ToString("F2"));
        x0 = pc.transform.position.x;
        pc.botMove = -1f;
        yield return Wait(0.5f);
        pc.botMove = 0f;
        Check("Run left", pc.transform.position.x < x0 - 2f && !pc.facingRight);
        yield return Wait(0.3f);
        float y0 = pc.transform.position.y, maxY = y0;
        pc.botJumpHeld = true; pc.botJump = true;
        for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) { maxY = Mathf.Max(maxY, pc.transform.position.y); yield return null; }
        pc.botJumpHeld = false;
        Check("Jump is about 3 units high", maxY - y0 > 2.5f, "height " + (maxY - y0).ToString("F2"));
        yield return Wait(0.6f);

        // ---------- 3. every jump of the level is possible ----------
        Log("");
        Log("== 3. Platforming (all gaps can be crossed) ==");
        LogPlatforms();
        yield return JumpTest("pit 1 (19 -> 22)", 18.6f, 0f, 23.5f, 0f);
        yield return JumpTest("ground -> platform 1", 40.6f, 0f, 44.3f, 1.4f);
        yield return JumpTest("platform 1 -> platform 2", 44.9f, 1.4f, 47.9f, 2.6f);
        yield return JumpTest("platform 2 -> platform 3", 49.0f, 2.6f, 51.4f, 1.4f);
        yield return JumpTest("platform 3 -> ground", 52.0f, 1.4f, 54.5f, 0f);
        yield return JumpTest("pit 3 (88 -> 91)", 87.6f, 0f, 92.5f, 0f);
        yield return JumpTest("ground -> cracked platform 1", 109.6f, 0f, 112.3f, 1.0f);
        yield return JumpTest("cracked 1 -> cracked 2", 0f, 0f, 115.1f, 1.4f, false);
        yield return JumpTest("cracked 2 -> boss area ground", 0f, 0f, 118.5f, 0f, false);

        // ---------- 4. tour screenshots ----------
        Log("");
        Log("== 4. Level tour (screenshots) ==");
        ps.godMode = true;
        float[] tour = { 6f, 26f, 36f, 47f, 62f, 70f, 80f, 95f, 103f, 109.5f, 121f };
        for (int i = 0; i < tour.Length; i++)
        {
            Teleport(tour[i], 4f);
            yield return Wait(0.9f);
            yield return Shot("10_tour_" + i.ToString("00") + "_x" + tour[i]);
        }
        ps.godMode = false;
        // the tour touched the checkpoint at x=120, forget it for the next tests
        lm.CurrentCheckpoint = null;
        yield return Heal();

        // ---------- 5. traps (flowchart: trap hit -15 HP) ----------
        Log("");
        Log("== 5. Traps ==");
        int[] dmg = new int[1];
        Teleport(LevelLayout.Spikes[0], 1.2f);
        yield return WaitForDamage(1.5f, dmg);
        Check("Bronze spikes: -15 HP", dmg[0] == 15, "lost " + dmg[0]);
        yield return Heal();

        Teleport(LevelLayout.DartLauncherX - 3f, 0f);
        pc.facingRight = false;
        yield return WaitForDamage(5f, dmg);
        Check("Dart launcher: dart hits for -15 HP", dmg[0] == 15, "lost " + dmg[0]);
        yield return Heal();

        // dodge through a dart
        ps.godMode = true;   // the scorpion nearby must not disturb this test
        Teleport(LevelLayout.DartLauncherX - 4.5f, 0f);
        pc.facingRight = true;
        int hpBefore = ps.health, dodgedBefore = ps.dodgedHits;
        bool dodged = false;
        for (float t = 0; t < 6f && !dodged; t += Time.unscaledDeltaTime)
        {
            foreach (Projectile p in FindObjectsOfType<Projectile>())
            {
                float d = p.transform.position.x - pc.transform.position.x;
                if (d > 0f && d < 1.6f) { pc.botDodge = true; dodged = true; break; }
            }
            yield return null;
        }
        yield return Wait(0.6f);
        ps.godMode = false;
        Check("Dodge (SHIFT) through a dart: 0 damage", dodged && ps.dodgedHits > dodgedBefore,
              "HP " + ps.health + ", dodged hits " + ps.dodgedHits);
        yield return Heal();

        SawTrap saw = FindObjectOfType<SawTrap>();
        Teleport(saw.transform.position.x, 0f);
        yield return WaitForDamage(1.5f, dmg);
        Check("Sun-disc saw: -15 HP", dmg[0] == 15, "lost " + dmg[0]);
        yield return Heal();

        CrusherTrap crusher = FindObjectOfType<CrusherTrap>();
        // wait for the safe state first, then stand under it
        for (float t = 0; t < 8f && crusher.IsDangerous; t += Time.unscaledDeltaTime) yield return null;
        Teleport(LevelLayout.CrusherX, 0f);
        bool wasSafeWhenArrived = !crusher.IsDangerous;
        yield return WaitForDamage(7f, dmg);
        Check("Crusher is safe when up, then slams for -15 HP", wasSafeWhenArrived && dmg[0] == 15, "lost " + dmg[0]);
        yield return Heal();

        // ---------- 6. enemies (flowchart: enemy HP 50, attack -25, enemy hit -10) ----------
        Log("");
        Log("== 6. Enemies ==");
        GameObject mummyGo = GameObject.Find("Mummy_1");
        Teleport(mummyGo.transform.position.x, 0f);
        yield return WaitForDamage(2f, dmg);
        Check("Mummy hits the player: -10 HP", dmg[0] == 10, "lost " + dmg[0]);
        yield return Heal();

        GameObject scorpGo = GameObject.Find("Scorpion_1");
        EnemyHealth scorp = scorpGo.GetComponent<EnemyHealth>();
        Check("Desert scorpion has HP 50", scorp.health == 50, "HP " + scorp.health);
        ps.godMode = true;
        List<int> hpSteps = new List<int>();
        for (int i = 0; i < 4 && !scorp.isDead; i++)
        {
            Teleport(scorpGo.transform.position.x - 1.0f, 0f);
            pc.facingRight = true;
            yield return Wait(0.1f);
            pc.botAttack = true;
            yield return Wait(0.5f);
            hpSteps.Add(scorp.health);
        }
        Check("Sword hit: scorpion -25 HP per hit (50 -> 25 -> 0)", hpSteps.Count >= 2 && hpSteps[0] == 25 && hpSteps[1] == 0,
              "HP after hits: " + string.Join(", ", hpSteps));
        Check("Scorpion dies after 2 hits", scorp.isDead);
        yield return Shot("20_scorpion_defeated");
        yield return Wait(1.5f);
        Check("Dead enemy is removed", scorpGo == null);

        GameObject mummy2Go = GameObject.Find("Mummy_2");
        EnemyHealth mummy2 = mummy2Go.GetComponent<EnemyHealth>();
        for (int i = 0; i < 4 && !mummy2.isDead; i++)
        {
            Teleport(mummy2Go.transform.position.x - 1.0f, 0f);
            pc.facingRight = true;
            yield return Wait(0.1f);
            pc.botAttack = true;
            yield return Wait(0.5f);
        }
        Check("Mummy dies after 2 sword hits", mummy2.isDead);
        ps.godMode = false;
        yield return Heal();

        // ---------- 6b. the Cursed Mummy hunts the player until it is killed ----------
        Log("");
        Log("== 6b. Cursed Mummy (hunter) ==");
        SetStalkerActive(true);
        StalkerEnemy hunter = FindObjectOfType<StalkerEnemy>();
        ps.godMode = true;
        Teleport(LevelLayout.StalkerActivateX + 1f, 0f);
        for (float t = 0; t < 3f && !hunter.IsHunting; t += Time.unscaledDeltaTime) yield return null;
        Check("Cursed Mummy rises from the sand when the player passes x=22", hunter.IsHunting);
        yield return Shot("25_cursed_mummy");
        float distBefore = Mathf.Abs(hunter.transform.position.x - pc.transform.position.x);
        Teleport(LevelLayout.StalkerX + 4f, 0f);                  // walk past it: it must turn and come after us
        yield return Wait(1.2f);
        float after = Mathf.Abs(hunter.transform.position.x - pc.transform.position.x);
        Check("It walks after the player", after < distBefore + 0.5f, "distance " + distBefore.ToString("F1") + " -> " + after.ToString("F1"));
        Teleport(60f, 0f);                                        // run far away, across a pit
        bool reappeared = false;
        for (float t = 0; t < 6f && !reappeared; t += Time.unscaledDeltaTime)
        {
            if (hunter.IsHunting && Mathf.Abs(hunter.transform.position.x - pc.transform.position.x) < 9f) reappeared = true;
            yield return null;
        }
        Check("Far away / across a pit: it sinks and rises again behind the player", reappeared,
              "mummy x " + hunter.transform.position.x.ToString("F1") + ", player x " + pc.transform.position.x.ToString("F1"));
        EnemyHealth hunterHp = hunter.GetComponent<EnemyHealth>();
        Check("Cursed Mummy has HP 75 (3 hits)", hunterHp.health == 75, "HP " + hunterHp.health);
        int hunterHits = 0;
        for (int i = 0; i < 8 && !hunterHp.isDead; i++)
        {
            int hpBefore2 = hunterHp.health;
            Teleport(hunter.transform.position.x - 1.0f, hunter.transform.position.y);
            pc.facingRight = true;
            yield return Wait(0.05f);
            pc.botAttack = true;
            yield return Wait(0.5f);
            if (hunterHp.health < hpBefore2) hunterHits++;
        }
        Check("Only killing it stops the hunt (dies after 3 sword hits)", hunterHp.isDead && hunterHits == 3, "landed hits " + hunterHits);
        ps.godMode = false;
        yield return Heal();

        // ---------- 7. falling = retry level with HP 100 ----------
        Log("");
        Log("== 7. Falling into a pit -> Retry level ==");
        Teleport(20.5f, 2f);
        for (float t = 0; t < 4f && !ui.IsGameOverVisible; t += Time.unscaledDeltaTime) yield return null;
        Check("Falling into a pit kills the player", ps.isDead);
        Check("Game Over screen appears (Retry / Main Menu)", ui.IsGameOverVisible, ui.gameOverTitle.text);
        Check("No checkpoint yet -> retry from the start", ui.gameOverBody.text.Contains("start"));
        yield return Shot("30_game_over_fall");
        ui.OnRetryButton();
        yield return Wait(1.5f);
        Refs();
        if (ui.IsStoryOpen) ui.CloseStory();
        yield return Wait(0.5f);
        Check("Retry: level restarted, HP 100", ps.health == 100 && !ps.isDead, "HP " + ps.health);
        Check("Retry: player back at the start", Mathf.Abs(pc.transform.position.x - LevelLayout.PlayerStart.x) < 1f);
        Check("Retry: enemies are back", GameObject.Find("Scorpion_1") != null);
        SetStalkerActive(false);      // keep the (new) hunter out of the checkpoint / boss tests

        // ---------- 8. checkpoint ----------
        Log("");
        Log("== 8. Boss checkpoint ==");
        ps.health = 40;
        Teleport(LevelLayout.CheckpointX, 0f);
        yield return Wait(0.5f);
        Check("Checkpoint is activated", lm.CurrentCheckpoint != null);
        Check("Checkpoint restores HP to 100", ps.health == 100, "HP " + ps.health);
        yield return Shot("40_checkpoint");

        // ---------- 9. boss ----------
        Log("");
        Log("== 9. Cursed Pharaoh ==");
        CursedPharaohBoss boss = FindObjectOfType<CursedPharaohBoss>();
        EnemyHealth bossHp = boss.GetComponent<EnemyHealth>();
        Portal portal = FindObjectOfType<Portal>();
        Teleport(LevelLayout.ArenaTriggerX + 1f, 0f);
        yield return Wait(0.6f);
        Check("Entering the arena starts the boss fight", lm.BossFightStarted && boss.isActive);
        Check("Arena gate closes behind the player", lm.arenaGate.activeSelf);
        Check("Boss health bar is shown", ui.bossBarRoot.activeSelf);
        Check("Boss has HP 200", bossHp.health == 200, "HP " + bossHp.health);

        Teleport(boss.transform.position.x - 7f, 0f);
        pc.facingRight = true;
        bool laserSeen = false;
        int hpBeforeLaser = ps.health;
        for (float t = 0; t < 5f && !laserSeen; t += Time.unscaledDeltaTime)
        {
            foreach (Projectile p in FindObjectsOfType<Projectile>())
                if (p.damage == 20) laserSeen = true;
            yield return null;
        }
        Check("Pharaoh fires the gold laser from range", laserSeen);
        yield return Wait(0.15f);
        yield return Shot("50_boss_laser");
        for (float t = 0; t < 3f && ps.health == hpBeforeLaser; t += Time.unscaledDeltaTime) yield return null;
        Check("Gold laser hits the player: -20 HP", hpBeforeLaser - ps.health == 20, "lost " + (hpBeforeLaser - ps.health));
        yield return Heal();

        Teleport(boss.transform.position.x - 1.3f, 0f);
        pc.facingRight = true;
        yield return WaitForDamage(5f, dmg);
        Check("Boss hit (staff/contact) hurts the player", dmg[0] == 20 || dmg[0] == 10, "lost " + dmg[0]);

        // die in the boss fight -> retry from the checkpoint, boss back to 200
        ps.godMode = true;
        Teleport(boss.transform.position.x - 1.1f, 0f);
        pc.facingRight = true;
        yield return Wait(0.05f);
        pc.botAttack = true;
        yield return Wait(0.5f);
        ps.godMode = false;
        Check("Sword hit on the boss: 200 -> 175", bossHp.health == 175, "HP " + bossHp.health);
        ps.isImmune = false;
        ps.health = 10;
        Teleport(boss.transform.position.x - 1.3f, 0f);
        for (float t = 0; t < 8f && !ui.IsGameOverVisible; t += Time.unscaledDeltaTime) yield return null;
        Check("Player can be defeated by the boss", ps.isDead && ui.IsGameOverVisible);
        Check("Game Over offers the boss checkpoint", ui.gameOverBody.text.Contains("CHECKPOINT"));
        yield return Shot("51_game_over_boss");
        ui.OnRetryButton();
        yield return Wait(0.6f);
        Check("Retry checkpoint: player at checkpoint with HP 100",
              Mathf.Abs(pc.transform.position.x - LevelLayout.CheckpointX) < 1.5f && ps.health == 100 && !ps.isDead);
        Check("Retry checkpoint: boss back to HP 200 and waiting", bossHp.health == 200 && !boss.isActive && !lm.BossFightStarted);

        // fight again and win
        Teleport(LevelLayout.ArenaTriggerX + 1f, 0f);
        yield return Wait(0.5f);
        Check("Boss fight starts again", lm.BossFightStarted);
        ps.godMode = true;
        int hits = 0;
        for (int i = 0; i < 20 && !bossHp.isDead; i++)
        {
            int before = bossHp.health;
            Teleport(boss.transform.position.x - 1.1f, 0f);
            pc.facingRight = true;
            yield return Wait(0.05f);
            pc.botAttack = true;
            yield return Wait(0.45f);
            if (bossHp.health < before) hits++;
            if (i == 4) yield return Shot("52_boss_fight");
        }
        Check("Cursed Pharaoh is defeated with 8 sword hits (200 / 25)", bossHp.isDead && hits == 8, "landed hits " + hits);
        yield return Wait(0.3f);
        yield return Shot("53_boss_defeated");
        yield return Wait(1.5f);
        Check("Boss is removed", !boss.gameObject.activeSelf);
        Check("Pop-up says where the fragment is (GDD 5.3)", ui.IsMessageVisible && ui.CurrentMessage.Contains("fragment"), ui.CurrentMessage.Replace("\n", " "));
        Check("Fragment appears", lm.fragment.gameObject.activeSelf);
        Check("Arena gate opens again", !lm.arenaGate.activeSelf);
        ps.godMode = false;
        yield return Shot("54_fragment_revealed");

        // ---------- 10. portal + fragment ----------
        Log("");
        Log("== 10. Fragment and portal ==");
        Teleport(LevelLayout.PortalX, 0f);
        yield return Wait(0.5f);
        Check("Portal is sealed before collecting the fragment", !lm.LevelCompleted && !portal.isActive);
        Teleport(LevelLayout.FragmentX, 0f);
        yield return Wait(0.5f);
        Check("Fragment collected: Chrono Device 0/6 -> 1/6", GameProgress.FragmentCount() == 1 && GameProgress.HasFragment(0));
        Check("HUD shows 1 / 6", ui.fragmentText.text.Contains("1 / 6"), ui.fragmentText.text);
        Check("Portal is activated", portal.isActive);
        yield return Shot("60_fragment_collected");

        // ---------- 11. inventory + pause ----------
        Log("");
        Log("== 11. Inventory and pause ==");
        inv.Open();
        yield return Wait(0.3f);
        Check("Inventory opens (I) and pauses the game", inv.IsOpen && Time.timeScale == 0f);
        Check("Inventory shows FRAGMENTS: 1 / 6", inv.fragmentsText.text == "FRAGMENTS: 1 / 6", inv.fragmentsText.text);
        Check("Slot 1 is filled, slot 2 is empty", inv.slotIcons[0].color == Color.white && inv.slotIcons[1].color != Color.white);
        Check("Selected item = EGYPT FRAGMENT", inv.selectedName.text == "EGYPT FRAGMENT", inv.selectedName.text);
        yield return Shot("70_inventory");
        inv.Close();
        Check("Inventory closes", !inv.IsOpen && Time.timeScale == 1f);
        pause.Pause();
        yield return Wait(0.3f);
        Check("ESC pause menu stops the game", pause.IsPaused && Time.timeScale == 0f);
        yield return Shot("71_pause_menu");
        pause.Resume();
        Check("Resume", !pause.IsPaused && Time.timeScale == 1f);

        // ---------- 12. finish ----------
        Log("");
        Log("== 12. Portal to the Wild West ==");
        Teleport(LevelLayout.PortalX, 0f);
        yield return Wait(0.8f);
        Check("Entering the active portal completes the level", lm.LevelCompleted && ui.IsLevelCompleteVisible);
        Check("NEXT LEVEL button is shown (Level2 is in the build)", ui.nextLevelButton != null && ui.nextLevelButton.activeSelf);
        yield return Shot("80_level_complete");

        // ---------- 13. Level 2 template (ready for the team) ----------
        Log("");
        Log("== 13. Next level ==");
        ui.OnNextLevelButton();
        yield return Wait(2f);
        LevelManager lm2 = FindObjectOfType<LevelManager>();
        Check("NEXT LEVEL loads Level2", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Level2");
        Check("Level2 is set up for fragment #2 (Wild West)", lm2 != null && lm2.fragmentIndex == 1 && lm2.nextScene == "Level3");
        Check("Fragments carried over: HUD shows 1 / 6", FindObjectOfType<UIManager>().fragmentText.text.Contains("1 / 6"));
        yield return Shot("90_level2_template");

        Log("");
        Log("RESULT: " + passed + " passed, " + failed + " failed");
        File.WriteAllText(Path.Combine(outDir, "AutoTest_Report.txt"), report.ToString());
        GameProgress.ResetProgress();
        yield return Wait(0.5f);
        Application.Quit();
    }
}
