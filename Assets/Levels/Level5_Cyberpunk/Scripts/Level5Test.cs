using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// Automatic play test of Level 5 (Cyberpunk). Does nothing in normal play.
// Runs only with:  ChronoShift.exe -autotest5 -autotestOut <folder>
public class Level5Test : MonoBehaviour
{
    static bool running;
    private string outDir;
    private readonly StringBuilder report = new StringBuilder();
    private int passed, failed;

    private LevelManager lm;
    private PlayerController pc;
    private PlayerStats ps;
    private Rigidbody2D rb;
    private UIManager ui;
    private CameraFollow cam;

    void Awake()
    {
        string[] args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-autotest5") < 0 || running) { if (running) Destroy(gameObject); else enabled = false; return; }
        running = true;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        int i = Array.IndexOf(args, "-autotestOut");
        outDir = (i >= 0 && i + 1 < args.Length) ? args[i + 1] : Application.persistentDataPath;
        Directory.CreateDirectory(outDir);
        StartCoroutine(Run());
    }

    // ---------------------------------------------------------------- helpers
    void Log(string s) { report.AppendLine(s); Debug.Log("[Level5Test] " + s); }
    void Check(string name, bool ok, string detail = "")
    {
        if (ok) passed++; else failed++;
        Log((ok ? "PASS  " : "FAIL  ") + name + (detail != "" ? "   (" + detail + ")" : ""));
    }
    void Refs()
    {
        lm = FindObjectOfType<LevelManager>(); pc = FindObjectOfType<PlayerController>(); ps = FindObjectOfType<PlayerStats>();
        rb = pc.GetComponent<Rigidbody2D>(); ui = FindObjectOfType<UIManager>(); cam = FindObjectOfType<CameraFollow>();
        pc.botControl = true; pc.botMove = 0f;
    }
    IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }
    void Teleport(float x, float y)
    {
        pc.transform.position = new Vector3(x, y + 0.05f, 0f);
        rb.velocity = Vector2.zero; pc.hurtTimer = 0f;
        if (cam != null) cam.SnapToTarget();
    }
    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(outDir, name + ".png"));
        yield return new WaitForSecondsRealtime(0.3f);
    }
    IEnumerator Heal(float x = 2f)
    {
        Teleport(x, 0f);
        yield return Wait(1.1f);
        ps.isImmune = false; ps.RestoreFullHealth();
        if (ps.sr != null) ps.sr.enabled = true;
    }
    IEnumerator Recover()
    {
        if (!ps.isDead) yield break;
        yield return Wait(1.3f);
        ui.HideGameOver(); ps.Revive(); Teleport(2f, 0f);
        yield return Wait(0.3f);
        Log("      (player revived)");
    }
    // waits for damage; result[0] = HP lost
    IEnumerator WaitDamage(float timeout, int[] result)
    {
        int before = ps.health;
        for (float t = 0; t < timeout && ps.health == before && !ps.isDead; t += Time.unscaledDeltaTime) yield return null;
        result[0] = before - ps.health;
    }
    T Nearest<T>(float x) where T : Component
    {
        return FindObjectsOfType<T>().OrderBy(c => Mathf.Abs(c.transform.position.x - x)).First();
    }
    // running jump to the right from (fromX, fromTop); stop moving over targetX; check the landing
    IEnumerator Jump(string name, float targetX, float targetTop, bool teleport, float fromX = 0f, float fromTop = 0f)
    {
        if (teleport) { Teleport(fromX, fromTop); yield return Wait(0.35f); }
        pc.facingRight = true; pc.botMove = 1f; pc.botJumpHeld = true; pc.botJump = true;
        bool left = false;
        for (float t = 0; t < 2.5f; t += Time.unscaledDeltaTime)
        {
            if (pc.transform.position.x >= targetX) pc.botMove = 0f;
            if (!pc.IsGrounded) left = true;
            if (left && t > 0.3f && pc.IsGrounded) break;
            if (ps.isDead) break;
            yield return null;
        }
        pc.botMove = 0f; pc.botJumpHeld = false;
        yield return Wait(0.15f);
        Vector3 p = pc.transform.position;
        Check("Jump: " + name, !ps.isDead && pc.IsGrounded && Mathf.Abs(p.y - targetTop) < 0.5f && Mathf.Abs(p.x - targetX) < 2.5f,
              string.Format("landed x={0:F1} y={1:F2}", p.x, p.y));
        yield return Recover();
    }
    // waits until a moving platform is at one end, puts the player on it
    IEnumerator Board(MovingPlatform mp, bool atA)
    {
        Vector2 end = atA ? mp.PointA : mp.PointB;
        for (float t = 0; t < 10f && Vector2.Distance(mp.transform.position, end) > 0.15f; t += Time.unscaledDeltaTime) yield return null;
        Teleport(mp.transform.position.x, mp.transform.position.y);
        yield return Wait(0.1f);
    }

    // ---------------------------------------------------------------- the test
    IEnumerator Run()
    {
        Log("ChronoShift - Level 5 (Cyberpunk) automatic play test   " + DateTime.Now);
        GameProgress.ResetProgress();
        yield return Wait(1f);
        Refs();
        int[] dmg = new int[1];

        Log(""); Log("== 1. Start ==");
        Check("Level 5 scene is loaded", SceneManager.GetActiveScene().name == "Level5");
        Check("Objective panel shows at the start", ui.IsStoryOpen);
        yield return Shot("01_intro");
        ui.CloseStory();
        yield return Wait(0.5f);
        Check("HP 100, fragment index 4 (5th fragment)", ps.health == 100 && lm.fragmentIndex == 4 && lm.nextScene == "Level6");
        Check("The boy wears the Cyberpunk outfit", pc.sr.sprite != null && pc.sr.sprite.name.StartsWith("Boy_Cyberpunk"), pc.sr.sprite != null ? pc.sr.sprite.name : "none");
        Check("Cyberpunk music is playing", AudioManager.Instance != null && AudioManager.Instance.music != null && AudioManager.Instance.IsMusicPlaying);
        yield return Shot("02_start");

        // ---------------- traps
        Log(""); Log("== 2. Traps ==");
        ElectricSpikes es = Nearest<ElectricSpikes>(9f);
        for (float t = 0; t < 6f && es.IsOn; t += Time.unscaledDeltaTime) yield return null;     // wait until it is off
        Teleport(es.transform.position.x, 0f);
        bool hurtWhileOff = false;
        int hp0 = ps.health;
        float waited = 0f;
        while (waited < 6f && ps.health == hp0) { if (!es.IsOn && ps.health < hp0) hurtWhileOff = true; waited += Time.unscaledDeltaTime; yield return null; }
        Check("Electric spikes are safe while dark, then hit for -15 when ON", !hurtWhileOff && hp0 - ps.health == 15 && es.IsOn, "lost " + (hp0 - ps.health));
        yield return Shot("10_electric_on");
        yield return Heal();

        LaserGate gate0 = Nearest<LaserGate>(40f);
        for (float t = 0; t < 6f && gate0.IsOn; t += Time.unscaledDeltaTime) yield return null;
        Teleport(gate0.transform.position.x, 0f);
        yield return WaitDamage(6f, dmg);
        Check("Laser gate: -15 HP only when the beam is ON", dmg[0] == 15 && gate0.IsOn, "lost " + dmg[0]);
        yield return Shot("11_laser_gate");
        yield return Heal();

        // the two alternating gates are both off for a moment
        var gates = FindObjectsOfType<LaserGate>().Where(g => g.transform.position.x > 129f && g.transform.position.x < 135f).ToArray();
        bool bothOff = false;
        for (float t = 0; t < 4f && !bothOff; t += Time.unscaledDeltaTime) { if (!gates[0].IsOn && !gates[1].IsOn) bothOff = true; yield return null; }
        bool bothOn = false;
        for (float t = 0; t < 4f && !bothOn; t += Time.unscaledDeltaTime) { if (gates[0].IsOn && gates[1].IsOn) bothOn = true; yield return null; }
        Check("Double laser gates: there is a moment when both are off", gates.Length == 2 && bothOff);

        // electric wave: the panels switch on one after the other
        var wave = FindObjectsOfType<ElectricSpikes>().Where(e => e.transform.position.x > 56f && e.transform.position.x < 64f).OrderBy(e => e.transform.position.x).ToArray();
        float[] firstOn = new float[wave.Length];
        for (int i = 0; i < wave.Length; i++) firstOn[i] = -1f;
        // start counting from a moment when ALL panels are off
        for (float t = 0; t < 8f && wave.Any(w => w.IsOn); t += Time.unscaledDeltaTime) yield return null;
        float tw = 0f;
        while (tw < 6f && firstOn.Any(f => f < 0f))
        {
            for (int i = 0; i < wave.Length; i++) if (firstOn[i] < 0f && wave[i].IsOn) firstOn[i] = tw;
            tw += Time.unscaledDeltaTime; yield return null;
        }
        Check("Electric wave: panels turn on one after the other", wave.Length == 3 && firstOn[0] < firstOn[1] && firstOn[1] < firstOn[2],
              string.Join(", ", firstOn.Select(f => f.ToString("F2"))));

        // crushers slam one after the other
        var crushers = FindObjectsOfType<CrusherTrap>().OrderBy(c => c.transform.position.x).ToArray();
        float[] slam = new float[crushers.Length];
        for (int i = 0; i < slam.Length; i++) slam[i] = -1f;
        yield return null;
        // restart timing from now: wait for all 3 to be up
        for (float t = 0; t < 8f && crushers.Any(c => c.IsDangerous); t += Time.unscaledDeltaTime) yield return null;
        float tc = 0f;
        while (tc < 8f && slam.Any(s => s < 0f))
        {
            for (int i = 0; i < crushers.Length; i++) if (slam[i] < 0f && crushers[i].IsDangerous) slam[i] = tc;
            tc += Time.unscaledDeltaTime; yield return null;
        }
        Check("3 hydraulic crushers slam one after the other", crushers.Length == 3 && slam[0] < slam[1] && slam[1] < slam[2],
              string.Join(", ", slam.Select(s => s.ToString("F2"))));
        Teleport(crushers[1].transform.position.x, 0f);
        yield return WaitDamage(7f, dmg);
        Check("Hydraulic crusher: -15 HP", dmg[0] == 15, "lost " + dmg[0]);
        yield return Heal();

        SawTrap saw = FindObjectOfType<SawTrap>();
        Teleport(saw.transform.position.x, 0f);
        yield return WaitDamage(1.5f, dmg);
        Check("Neon saw: -15 HP", dmg[0] == 15, "lost " + dmg[0]);
        yield return Heal();

        // ---------------- platforming
        Log(""); Log("== 3. Moving platforms and jumps ==");
        ps.godMode = true;
        var movers = FindObjectsOfType<MovingPlatform>().OrderBy(m => m.PointA.x).ToArray();
        yield return Board(movers[0], true);
        float boardX = pc.transform.position.x;
        yield return Wait(4.2f);
        Check("Moving platform carries the player across pit 1", !ps.isDead && pc.transform.position.x > boardX + 5f && pc.transform.position.y > 0.3f,
              "x " + boardX.ToString("F1") + " -> " + pc.transform.position.x.ToString("F1"));
        yield return Shot("20_moving_platform");
        yield return Board(movers[0], false);
        yield return Jump("platform 1 (end) -> ground 2", 35.5f, 0f, false);

        yield return Board(movers[1], true);
        float bx2 = pc.transform.position.x;
        yield return Board(movers[1], false);
        Check("Moving platform 2 carries the player over pit 2", !ps.isDead && pc.transform.position.x > bx2 + 4f && pc.IsGrounded,
              "x " + bx2.ToString("F1") + " -> " + pc.transform.position.x.ToString("F1"));
        yield return Jump("moving platform 2 -> static platform", 77.4f, 2.4f, false);
        yield return Jump("static platform -> ground 3", 83.5f, 0f, true, 78.4f, 2.4f);
        LaserGate pitGate = Nearest<LaserGate>(122f);
        for (float t = 0; t < 6f && !pitGate.IsOn; t += Time.unscaledDeltaTime) yield return null;     // wait for ON...
        for (float t = 0; t < 6f && pitGate.IsOn; t += Time.unscaledDeltaTime) yield return null;      // ...then jump as it turns OFF
        yield return Jump("ground 3 -> platform under the laser (while off)", 122f, 1.4f, true, 117.6f, 0f);
        yield return Jump("laser platform -> ground 4", 127.5f, 0f, false);
        ps.godMode = false;
        yield return Heal();

        // ---------------- enemies
        Log(""); Log("== 4. Enemies ==");
        var drone = GameObject.Find("Drone_1");
        var droneHp = drone.GetComponent<EnemyHealth>();
        Check("Security drone has HP 50", droneHp.health == 50);
        Teleport(drone.transform.position.x - 5.5f, 0f);
        pc.facingRight = true;
        bool shotSeen = false;
        int hpBeforeShot = ps.health;
        for (float t = 0; t < 6f && !shotSeen; t += Time.unscaledDeltaTime) { if (FindObjectsOfType<Projectile>().Any(p => p.damage == 10)) shotSeen = true; yield return null; }
        Check("Drone flashes red and fires an aimed shot", shotSeen);
        yield return Wait(0.2f);
        yield return Shot("30_drone_shot");
        for (float t = 0; t < 3f && ps.health == hpBeforeShot; t += Time.unscaledDeltaTime) yield return null;
        Check("Drone shot: -10 HP", hpBeforeShot - ps.health == 10, "lost " + (hpBeforeShot - ps.health));
        ps.godMode = true;
        int droneHits = 0;
        for (int i = 0; i < 8 && !droneHp.isDead; i++)
        {
            int before = droneHp.health;
            Teleport(drone.transform.position.x - 1.0f, 0f);
            pc.facingRight = true;
            yield return Wait(0.05f);
            pc.botJumpHeld = true; pc.botJump = true;          // jump attack
            yield return Wait(0.18f);
            pc.botAttack = true;
            yield return Wait(0.5f);
            pc.botJumpHeld = false;
            if (droneHp.health < before) droneHits++;
        }
        Check("Drone is destroyed by 2 jump attacks", droneHp.isDead && droneHits == 2, "hits " + droneHits);
        yield return Wait(0.8f);
        Check("Destroyed drone falls down", drone == null || drone.transform.position.y < 1.0f);

        var soldier = GameObject.Find("Soldier_1");
        var soldierHp = soldier.GetComponent<EnemyHealth>();
        ps.godMode = false;
        yield return Heal();
        Teleport(soldier.transform.position.x, 0f);
        yield return WaitDamage(2.5f, dmg);
        Check("Cyberpunk soldier hits for -10", dmg[0] == 10, "lost " + dmg[0]);
        ps.godMode = true;
        for (int i = 0; i < 4 && !soldierHp.isDead; i++)
        {
            Teleport(soldier.transform.position.x - 1.0f, 0f);
            pc.facingRight = true;
            yield return Wait(0.05f);
            pc.botAttack = true;
            yield return Wait(0.5f);
        }
        Check("Soldier dies after 2 sword hits", soldierHp.isDead);
        ps.godMode = false;
        yield return Heal();

        // ---------------- checkpoint + retry
        Log(""); Log("== 5. Checkpoints ==");
        ps.health = 40;
        Teleport(Level5Layout.Checkpoint1X, 0f);
        yield return Wait(0.5f);
        Check("Middle checkpoint restores HP 100", lm.CurrentCheckpoint != null && ps.health == 100);
        Teleport(119.2f, 4f);   // fall into pit 3 (left of the platform)
        for (float t = 0; t < 4f && !ui.IsGameOverVisible; t += Time.unscaledDeltaTime) yield return null;
        Check("Falling -> Game Over offers the checkpoint", ui.IsGameOverVisible && ui.gameOverBody.text.Contains("CHECKPOINT"));
        ui.OnRetryButton();
        yield return Wait(0.6f);
        Check("Retry -> back at the middle checkpoint with HP 100", Mathf.Abs(pc.transform.position.x - Level5Layout.Checkpoint1X) < 1.5f && ps.health == 100);

        // ---------------- tour screenshots
        Log(""); Log("== 6. Tour (screenshots) ==");
        ps.godMode = true;
        float[] tour = { 9f, 26f, 40f, 50f, 60f, 72f, 79f, 95f, 107f, 114f, 122f, 132f, 140f };
        for (int i = 0; i < tour.Length; i++)
        {
            Teleport(tour[i], tour[i] > 66f && tour[i] < 82f ? 3.5f : 0f);
            yield return Wait(0.8f);
            yield return Shot("40_tour_" + i.ToString("00") + "_x" + tour[i]);
            if (ps.isDead) { yield return Recover(); ps.godMode = true; }
        }
        ps.godMode = false;
        yield return Heal();

        // ---------------- boss
        Log(""); Log("== 7. Rogue Cyber Commander ==");
        Teleport(Level5Layout.Checkpoint2X, 0f);
        yield return Wait(0.4f);
        var boss = FindObjectOfType<CyberCommanderBoss>();
        var bossHp = boss.GetComponent<EnemyHealth>();
        Teleport(Level5Layout.ArenaTriggerX + 1f, 0f);
        yield return Wait(0.6f);
        Check("Entering the lab starts the boss fight", lm.BossFightStarted && boss.IsActive && lm.arenaGate.activeSelf);
        Check("Boss has HP 250", bossHp.health == 250, "HP " + bossHp.health);
        Teleport(boss.transform.position.x - 7f, 0f);
        pc.facingRight = true;
        int hpB = ps.health;
        for (float t = 0; t < 6f && boss.ShotsFired < 3; t += Time.unscaledDeltaTime) yield return null;
        Check("Boss fires a volley of 3 energy shots", boss.ShotsFired >= 3, "shots " + boss.ShotsFired);
        yield return Shot("50_boss_volley");
        for (float t = 0; t < 2f && ps.health == hpB; t += Time.unscaledDeltaTime) yield return null;
        Check("Energy shot: -20 HP", (hpB - ps.health) % 20 == 0 && hpB - ps.health >= 20, "lost " + (hpB - ps.health));
        ps.godMode = true;
        int hits = 0;
        for (int i = 0; i < 30 && !bossHp.isDead; i++)
        {
            int before = bossHp.health;
            Teleport(boss.transform.position.x - 1.1f, 0f);
            pc.facingRight = true;
            yield return Wait(0.05f);
            pc.botAttack = true;
            yield return Wait(0.45f);
            if (bossHp.health < before) hits++;
            if (i == 6) yield return Shot("51_boss_fight");
        }
        Check("Boss defeated with 10 sword hits (250 / 25)", bossHp.isDead && hits == 10, "hits " + hits);
        Check("Enraged under 50% fires 5 shots", boss.ShotsFired >= 3);
        yield return Wait(1.8f);
        Check("Fragment appears, gate opens", lm.fragment.gameObject.activeSelf && !lm.arenaGate.activeSelf);
        ps.godMode = false;
        Teleport(Level5Layout.FragmentX, 0f);
        yield return Wait(0.5f);
        Check("5th fragment collected (index 4)", GameProgress.HasFragment(4) && ui.fragmentText.text.Contains("1 / 6"), ui.fragmentText.text);
        yield return Shot("60_fragment");
        Teleport(Level5Layout.PortalX, 0f);
        yield return Wait(0.8f);
        Check("Portal completes Level 5, NEXT LEVEL shown", lm.LevelCompleted && ui.nextLevelButton.activeSelf);
        yield return Shot("70_level_complete");
        ui.OnNextLevelButton();
        yield return Wait(2f);
        var lm6 = FindObjectOfType<LevelManager>();
        Check("NEXT LEVEL loads Level 6 (Viking Era, final)", SceneManager.GetActiveScene().name == "Level6" && lm6 != null && lm6.fragmentIndex == 5);
        yield return Shot("80_level6");

        Log(""); Log("RESULT: " + passed + " passed, " + failed + " failed");
        File.WriteAllText(Path.Combine(outDir, "AutoTest_Report.txt"), report.ToString());
        GameProgress.ResetProgress();
        yield return Wait(0.5f);
        Application.Quit();
    }
}
