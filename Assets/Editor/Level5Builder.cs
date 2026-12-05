using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// ChronoShift > Level 5 owner > Rebuild Level 5 - Cyberpunk
// Builds Assets/Scenes/Level5 from the Cyberpunk art in Assets/Levels/Level5_Cyberpunk.
// It does NOT touch Intro, MainMenu, Level1 or the other levels.
// All positions come from Level5Layout.cs.
public static partial class ChronoShiftBuilder
{
    const string L5 = "Assets/Levels/Level5_Cyberpunk/";
    const string L5Art = L5 + "Art/";
    const string L5Env = L5Art + "Environment/Cyberpunk_Environment.png";
    const string L5Chars = L5Art + "Characters/";
    const string L5Prefabs = L5 + "Prefabs/";

    static GameObject soldier5, drone5, commander5, bolt5, droneShot5, eSpikes5;

    [MenuItem("ChronoShift/Level 5 owner/Rebuild Level 5 - Cyberpunk (overwrites!)", false, 5)]
    public static void BuildLevel5Menu()
    {
        if (File.Exists(SceneDir + "Level5.unity") &&
            !EditorUtility.DisplayDialog("ChronoShift", "This rebuilds Assets/Scenes/Level5 from scratch.\nManual changes in Level5 will be lost. Other scenes are not touched. Continue?", "Rebuild", "Cancel"))
            return;
        BuildLevel5All();
        EditorSceneManager.OpenScene(SceneDir + "Level5.unity");
    }

    // command line: Unity.exe -executeMethod ChronoShiftBuilder.BatchBuildLevel5
    public static void BatchBuildLevel5()
    {
        try
        {
            BuildLevel5All();
            bool ok = BuildPlayer();
            EditorApplication.Exit(ok ? 0 : 2);
        }
        catch (Exception e)
        {
            Debug.LogError("BUILD FAILED: " + e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildLevel5All()
    {
        Setup();
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "Player.prefab");
        if (playerPrefab == null) throw new Exception("Assets/Prefabs/Player.prefab is missing");
        Directory.CreateDirectory(L5Prefabs);
        AddSubSprite(L5Env, "LaserEmitter", "LaserEmitter_Head", 0f, 0.36f);
        WriteLevel5Readme();

        // switch the shared builder parts to the Cyberpunk art, then back to Egypt
        string env = EnvAtlas, bg = BgPng, sheet = OutfitSheet, prefix = OutfitPrefix, label = OutfitLabel;
        Color earth = EarthColor;
        try
        {
            EnvAtlas = L5Env;
            BgPng = L5Art + "Modular/Cyberpunk_";
            OutfitSheet = L5Art + "Outfit/Cyberpunk_Outfit.png";
            OutfitPrefix = "Boy_Cyberpunk";
            OutfitLabel = "CYBERPUNK";
            EarthColor = new Color(0.1f, 0.07f, 0.16f);
            BuildLevel5Prefabs();
            BuildLevel5Scene();
        }
        finally
        {
            EnvAtlas = env; BgPng = bg; OutfitSheet = sheet; OutfitPrefix = prefix; OutfitLabel = label; EarthColor = earth;
        }

        CreateMissingLevelScenes();      // Level6 (Vikings) template if it does not exist
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoShift: Level 5 built.");
    }

    // adds a sprite cut out of an existing one (e.g. only the head of the laser emitter, without its baked beam)
    static void AddSubSprite(string path, string baseName, string newName, float x0, float x1)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();
        var rects = dp.GetSpriteRects().ToList();
        if (rects.Any(r => r.name == newName)) return;
        var b = rects.First(r => r.name == baseName);
        var head = new SpriteRect
        {
            name = newName,
            spriteID = GUID.Generate(),
            rect = new Rect(b.rect.x + b.rect.width * x0, b.rect.y, b.rect.width * (x1 - x0), b.rect.height),
            alignment = SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f)
        };
        rects.Add(head);
        dp.SetSpriteRects(rects.ToArray());
        // keep the name <-> id table in step (needed for new sprites)
        var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null)
        {
            var pairs = names.GetNameFileIdPairs().ToList();
            pairs.Add(new SpriteNameFileIdPair(newName, head.spriteID));
            names.SetNameFileIdPairs(pairs);
        }
        dp.Apply();
        importer.SaveAndReimport();
    }

    static void WriteLevel5Readme()
    {
        Directory.CreateDirectory(L5);
        File.WriteAllText(L5 + "README.md",
            "# Level 5 - CYBERPUNK FUTURE\n\n" +
            "Scene: `Assets/Scenes/Level5.unity` (fragment #5, index 4). Next: `Level6` (Viking Era, final).\n\n" +
            "Built by **ChronoShift > Level 5 owner > Rebuild Level 5** from `Scripts/Level5Layout.cs` (all positions).\n\n" +
            "## Enemies\n\n- Cyberpunk Soldier (EnemyController): chases, electric baton, HP 50.\n" +
            "- Security Drone (`SecurityDrone.cs`): flies, keeps 5 units away, red wind-up then an AIMED shot (-10), HP 50.\n" +
            "- Boss: Rogue Cyber Commander (`CyberCommanderBoss.cs`, implements IBoss): HP 250, volleys of 3 aimed shots (-20),\n" +
            "  shock punch up close (-20), cooldown after each attack = attack window. Under 50%: 5-shot fan, faster.\n\n" +
            "## Traps (trickier than Egypt)\n\n" +
            "- Electric spikes (`ElectricSpikes.cs`): off / flicker / on. Panels with growing start delays = a running WAVE.\n" +
            "- Laser gates (`LaserGate.cs`): a beam from the ceiling. Two gates alternate: both are off only ~0.8 s. One shoots onto a platform over a pit.\n" +
            "- Moving platforms (`MovingPlatform.cs`): carry the player; two in a row over pit 2 (then a lift).\n" +
            "- 3 hydraulic crushers that slam one after the other (CrusherTrap.startDelay), a neon saw.\n" +
            "- Two checkpoints: middle (x 85.5) and boss (x 149).\n\n" +
            "Test it: `ChronoShift.exe -autotest5` runs `Level5Test.cs` (traps, enemies, boss, fragment, portal).\n");
    }

    // ------------------------------------------------------------------ prefabs
    static void BuildLevel5Prefabs()
    {
        // energy shots
        var bolt = Obj("EnergyBolt", null, Vector3.zero);
        AddProjectile(bolt, Gs("GoldLaser.png"), 1.3f, new Vector2(1.1f, 0.3f), 8.5f, 20, 3f);
        bolt.GetComponentInChildren<SpriteRenderer>().color = new Color(1f, 0.35f, 0.9f);
        var bg = MakeSprite("Glow", bolt.transform, Gs("Glow.png"), Vector3.zero, 1.5f, OrderProjectile - 1);
        bg.color = new Color(1f, 0.3f, 0.85f, 0.55f);
        bolt5 = SavePrefabTo(bolt, L5Prefabs + "EnergyBolt.prefab");

        var ds = Obj("DroneShot", null, Vector3.zero);
        AddProjectile(ds, Gs("GoldLaser.png"), 0.9f, new Vector2(0.8f, 0.22f), 9f, 10, 3f);
        ds.GetComponentInChildren<SpriteRenderer>().color = new Color(1f, 0.25f, 0.25f);
        var dg = MakeSprite("Glow", ds.transform, Gs("Glow.png"), Vector3.zero, 1.1f, OrderProjectile - 1);
        dg.color = new Color(1f, 0.2f, 0.2f, 0.5f);
        droneShot5 = SavePrefabTo(ds, L5Prefabs + "DroneShot.prefab");

        // Cyberpunk Soldier: a normal EnemyController (chase + baton)
        soldier5 = BuildEnemy<EnemyController>("CyberpunkSoldier", "Cyberpunk Soldier", 2.2f, 0.42f, 50, e =>
        {
            e.maxSpeed = 1.8f; e.chaseSpeed = 3.8f; e.detectRange = 7f; e.attackRange = 1.45f;
            e.attackWindup = 0.35f; e.attackRecovery = 0.6f; e.attackCooldown = 0.9f; e.damage = 10;
        }, null, L5Chars, L5Prefabs);

        // Security Drone: flies
        var dIdle = SpriteNamed(L5Chars + "SecurityDrone/SecurityDrone.png", "SecurityDrone_Right_00");
        var dCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(L5Chars + "SecurityDrone/SecurityDrone.controller");
        var drone = BuildCharacter("SecurityDrone", dIdle, dCtrl, 1.05f, 0.8f, enemyLayer, "Enemy", OrderEnemy, 0f);
        drone.transform.Find("Visual").localPosition = new Vector3(drone.transform.Find("Visual").localPosition.x, 0f, 0f);
        var dhp = drone.AddComponent<EnemyHealth>();
        dhp.displayName = "Security Drone"; dhp.maxHealth = 50; dhp.health = 50; dhp.knockbackForce = 2f;
        AddContactHitbox(drone, 1.05f, 0.8f);
        AddEnemyHealthBar(drone, dhp, 1.4f);
        var dai = drone.AddComponent<SecurityDrone>();
        dai.anim = drone.GetComponentInChildren<Animator>();
        dai.sr = drone.GetComponentInChildren<SpriteRenderer>();
        dai.shotPrefab = droneShot5;
        var sensor = MakeSprite("Sensor Glow", drone.transform, Gs("Glow.png"), new Vector3(0f, 0.55f, 0f), 0.7f, OrderEnemy + 1);
        sensor.color = new Color(1f, 0.15f, 0.15f, 0.6f);
        drone.AddComponent<SpriteJuice>().visual = drone.transform.Find("Visual");
        drone5 = SavePrefabTo(drone, L5Prefabs + "SecurityDrone.prefab");

        // boss: Rogue Cyber Commander
        var cIdle = SpriteNamed(L5Chars + "RogueCyberCommander/RogueCyberCommander.png", "RogueCyberCommander_Right_00");
        var cCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(L5Chars + "RogueCyberCommander/RogueCyberCommander.controller");
        var boss = BuildCharacter("RogueCyberCommander", cIdle, cCtrl, 2.9f, 0.4f, enemyLayer, "Boss", OrderEnemy, 3f);
        var bhp = boss.AddComponent<EnemyHealth>();
        bhp.displayName = "Rogue Cyber Commander"; bhp.maxHealth = 250; bhp.health = 250; bhp.destroyOnDeath = false; bhp.knockbackForce = 0f;
        AddContactHitbox(boss, 2.9f, 0.4f);
        boss.GetComponent<Rigidbody2D>().mass = 20f;
        boss.AddComponent<SpriteJuice>().visual = boss.transform.Find("Visual");
        var cai = boss.AddComponent<CyberCommanderBoss>();
        cai.shotPrefab = bolt5;
        cai.anim = boss.GetComponentInChildren<Animator>();
        cai.sr = boss.GetComponentInChildren<SpriteRenderer>();
        cai.muzzle = Obj("Muzzle", boss.transform, new Vector3(1.0f, 1.55f, 0f)).transform;
        cai.arenaLeftX = Level5Layout.ArenaLeft + 1f;
        cai.arenaRightX = Level5Layout.ArenaRight - 1f;
        commander5 = SavePrefabTo(boss, L5Prefabs + "RogueCyberCommander.prefab");

        // electric spikes (timed hazard)
        var es = Obj("ElectricSpikes", null, Vector3.zero);
        es.tag = "Hazard";
        var esr = SpriteOnGround("Sprite", es.transform, SpriteNamed(L5Env, "ElectricSpikes"), 0.7f, OrderTraps);
        Rect eb = OpaqueBounds(esr.sprite);
        var eglow = MakeSprite("Glow", es.transform, Gs("Glow.png"), new Vector3(0f, 0.45f, 0f), 1f, OrderTraps - 1);
        eglow.transform.localScale = new Vector3(eb.width * 0.7f * 1.3f, 1.3f, 1f);
        var ebox = es.AddComponent<BoxCollider2D>();
        ebox.isTrigger = true;
        ebox.size = new Vector2(eb.width * 0.7f * 0.85f, eb.height * 0.7f * 0.6f);
        ebox.offset = new Vector2(0f, ebox.size.y * 0.5f);
        var ehz = es.AddComponent<Hazard>();
        ehz.damage = 15; ehz.isActive = false;
        var ec = es.AddComponent<ElectricSpikes>();
        ec.hazard = ehz; ec.sr = esr; ec.glow = eglow;
        eSpikes5 = SavePrefabTo(es, L5Prefabs + "ElectricSpikes.prefab");
    }

    static void AddEnemyHealthBar(GameObject go, EnemyHealth health, float y)
    {
        var bar = Obj("HealthBar", go.transform, new Vector3(0f, y, 0f));
        var bg = MakeSprite("Background", bar.transform, Gs("Pixel.png"), Vector3.zero, 1f, 60);
        bg.transform.localScale = new Vector3(1.0f, 0.14f, 1f);
        bg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        var fill = MakeSprite("Fill", bar.transform, Gs("Pixel.png"), Vector3.zero, 1f, 61);
        fill.transform.localScale = new Vector3(0.96f, 0.09f, 1f);
        fill.color = new Color(0.85f, 0.15f, 0.1f);
        health.healthBarRoot = bar;
        health.healthBarFill = fill.transform;
    }

    // ------------------------------------------------------------------ scene
    static void BuildLevel5Scene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        float right = Level5Layout.LevelRight;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.05f, 0.45f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(3f, 3.4f, -10f);
        var follow = camGo.AddComponent<CameraFollow>();
        follow.minX = -6f + 8.9f; follow.maxX = right - 8.9f;
        follow.minY = 3.4f; follow.maxY = 5.5f;
        follow.offset = new Vector2(2f, 1.5f);
        var sky = MakeSprite("Sky", camGo.transform, FirstSprite(BgPng + "Sky.png"), new Vector3(0f, 0f, 20f), 1f, OrderSky);
        sky.transform.localScale = new Vector3(4.4f, 2.5f, 1f);

        // background
        var bgRoot = new GameObject("Background (parallax)").transform;
        var worldSky = MakeSprite("Sky (whole level)", bgRoot, FirstSprite(BgPng + "Sky.png"), new Vector3(85f, 6f, 0f), 1f, OrderSky - 1);
        worldSky.transform.localScale = new Vector3(48f, 6.4f, 1f);
        var moon = Obj("Moon", bgRoot, Vector3.zero);
        moon.AddComponent<ParallaxLayer>().parallax = 0.95f;
        MakeSprite("Moon", moon.transform, FirstSprite(BgPng + "Sun_or_Moon.png"), new Vector3(-1f, 7f, 0f), 0.6f, -95);
        var clouds = Obj("Clouds", bgRoot, Vector3.zero);
        clouds.AddComponent<ParallaxLayer>().parallax = 0.85f;
        string[] cn = { "Cloud_Large", "Cloud_Small", "Cloud_Wide" };
        for (int i = 0; i < 9; i++)
            MakeSprite("Cloud " + i, clouds.transform, FirstSprite(BgPng + cn[i % 3] + ".png"), new Vector3(-8f + i * 11f, 6.6f + (i % 3) * 0.6f, 0f), 1.3f, -90);
        BuildRepeatingLayer(bgRoot, "Mountains", 0.75f, new[] { "Mountain_A", "Mountain_B" }, 3.2f, 0.3f, -60, -30f, 200f);
        BuildRepeatingLayer(bgRoot, "Hills", 0.55f, new[] { "Hill_A", "Hill_B" }, 2.6f, -0.3f, -50, -30f, 220f);
        var towers = Obj("Neon Towers", bgRoot, Vector3.zero);
        towers.AddComponent<ParallaxLayer>().parallax = 0.4f;
        float[] tx = { 6f, 30f, 55f, 80f, 102f };
        for (int i = 0; i < tx.Length; i++)
            SpriteOnGround("Tower " + i, Obj("Tower " + i, towers.transform, new Vector3(tx[i], -0.4f, 0f)).transform,
                           FirstSprite(BgPng + (i % 2 == 0 ? "Neon_Tower_A" : "Neon_Tower_B") + ".png"), 2.4f, -45);

        var level = new GameObject("Level 5 - Cyberpunk Future").transform;

        // ground + pits
        var groundRoot = Obj("Ground", level, Vector3.zero).transform;
        int gi = 0;
        foreach (var seg in Level5Layout.Ground) BuildGroundSegment(groundRoot, seg, gi++);
        for (int k = 0; k + 1 < Level5Layout.Ground.Length; k++)
        {
            float l = Level5Layout.Ground[k].right, r = Level5Layout.Ground[k + 1].left;
            var pit = MakeSprite("Pit " + k, groundRoot, Gs("Pixel.png"), new Vector3((l + r) * 0.5f, -5.3f, 0f), 1f, 29);
            pit.transform.localScale = new Vector3(r - l + 0.2f, 10f, 1f);
            pit.color = new Color(0.04f, 0.02f, 0.08f);
            var glowPit = MakeSprite("Pit Glow " + k, groundRoot, Gs("Glow.png"), new Vector3((l + r) * 0.5f, -1.2f, 0f), 1f, 29);
            glowPit.transform.localScale = new Vector3((r - l) * 1.1f, 1.6f, 1f);
            glowPit.color = new Color(0.9f, 0.1f, 0.8f, 0.35f);   // neon light from the abyss
        }
        AddWall(level, "Left Boundary", -6f, true);
        AddWall(level, "Right Boundary", right, true);
        var drop = Obj("DeadlyDrop", level, new Vector3(85f, -4f, 0f));
        var dbox = drop.AddComponent<BoxCollider2D>();
        dbox.isTrigger = true; dbox.size = new Vector2(260f, 1f);
        drop.AddComponent<DeadlyDrop>();

        // platforms (static + moving)
        var platRoot = Obj("Platforms", level, Vector3.zero).transform;
        int pi = 0;
        foreach (var p in Level5Layout.Platforms) BuildPlatform(platRoot, p, pi++);
        int mi = 0;
        foreach (var m in Level5Layout.Movers)
        {
            var go = BuildPlatform(platRoot, new LevelLayout.PlatformInfo(m.start.x, m.start.y, m.type, false), pi++);
            go.name = "Moving Platform " + mi++;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var mp = go.AddComponent<MovingPlatform>();
            mp.offset = m.offset; mp.speed = m.speed;
            var under = MakeSprite("Thruster Glow", go.transform, Gs("Glow.png"), new Vector3(0f, -0.7f, 0f), 1f, 29);
            under.transform.localScale = new Vector3(2.2f, 0.9f, 1f);
            under.color = new Color(0.3f, 0.9f, 1f, 0.5f);
        }

        // traps
        var traps = Obj("Traps", level, Vector3.zero).transform;
        int ei = 0;
        foreach (Vector2 e in Level5Layout.ElectricSpikes)
        {
            var s = (GameObject)PrefabUtility.InstantiatePrefab(eSpikes5, traps);
            s.name = "ElectricSpikes_" + ei++;
            s.transform.position = new Vector3(e.x, 0f, 0f);
            s.GetComponent<ElectricSpikes>().startDelay = e.y;
        }
        int li = 0;
        foreach (Vector3 g in Level5Layout.LaserGates) BuildLaserGate(traps, li++, g.x, g.y, g.z);
        for (int c = 0; c < Level5Layout.Crushers.Length; c++) BuildCrusher5(traps, c, Level5Layout.Crushers[c], c * 0.5f);
        BuildSaw5(traps);

        // enemies
        var enemies = Obj("Enemies", level, Vector3.zero).transform;
        PlaceEnemy5(soldier5, enemies, "Soldier_1", Level5Layout.Soldier1);
        PlaceEnemy5(soldier5, enemies, "Soldier_2", Level5Layout.Soldier2);
        PlaceDrone(enemies, "Drone_1", Level5Layout.Drone1);
        PlaceDrone(enemies, "Drone_2", Level5Layout.Drone2);
        PlaceDrone(enemies, "Drone_3", Level5Layout.Drone3);

        // checkpoints + boss area
        var area = Obj("Boss Area", level, Vector3.zero).transform;
        var cp1 = BuildCheckpoint(area);
        cp1.name = "Checkpoint (middle)";
        cp1.transform.position = new Vector3(Level5Layout.Checkpoint1X, 0f, 0f);
        cp1.GetComponent<Checkpoint>().message = "CHECKPOINT activated - health restored (HP 100)";
        var cp2 = BuildCheckpoint(area);
        cp2.transform.position = new Vector3(Level5Layout.Checkpoint2X, 0f, 0f);
        foreach (var cpg in new[] { cp1, cp2 }) cpg.transform.Find("Glow").GetComponent<SpriteRenderer>().color = new Color(0.3f, 0.9f, 1f, 0.7f);
        var gate = AddWall(area, "Arena Gate", Level5Layout.ArenaGateX, false);
        float aw = Level5Layout.ArenaRight - Level5Layout.ArenaTriggerX;
        var trig = Obj("BossArenaTrigger", area, new Vector3(Level5Layout.ArenaTriggerX + aw * 0.5f, 3f, 0f));
        var tbox = trig.AddComponent<BoxCollider2D>();
        tbox.isTrigger = true; tbox.size = new Vector2(aw, 8f);
        trig.AddComponent<BossArenaTrigger>();
        // the laboratory: two neon towers behind the arena
        SpriteOnGround("Lab Tower A", Obj("Lab Tower A", area, new Vector3(Level5Layout.LabX - 4f, -0.1f, 0f)).transform, FirstSprite(BgPng + "Neon_Tower_A.png"), 2.6f, -12);
        SpriteOnGround("Lab Tower B", Obj("Lab Tower B", area, new Vector3(Level5Layout.LabX + 5f, -0.1f, 0f)).transform, FirstSprite(BgPng + "Neon_Tower_B.png"), 2.4f, -12);
        var boss = (GameObject)PrefabUtility.InstantiatePrefab(commander5, area);
        boss.name = "Rogue Cyber Commander (Boss)";
        boss.transform.position = new Vector3(Level5Layout.BossX, 0.05f, 0f);
        var fragment = BuildFragment(area);
        fragment.fragmentIndex = 4;
        fragment.transform.position = new Vector3(Level5Layout.FragmentX, 0f, 0f);
        var portal = BuildPortal(area);
        portal.name = "Portal to the Viking Era";
        portal.transform.position = new Vector3(Level5Layout.PortalX, 0f, 0f);

        // decorations: antennas, holo screens, purple smoke
        var deco = Obj("Decorations", level, Vector3.zero).transform;
        float[] ant = { -2f, 28f, 47f, 88f, 110f, 128f };
        for (int i = 0; i < ant.Length; i++)
            SpriteOnGround("Deco " + i, Obj("Deco " + i, deco, new Vector3(ant[i], -0.05f, 0f)).transform,
                           SpriteNamed(L5Env, i % 2 == 0 ? "Decoration_A" : "Decoration_B"), 0.75f, 9);
        for (int i = 0; i < 7; i++)
        {
            var s = MakeSprite("Smoke " + i, deco, SpriteNamed(L5Env, i % 2 == 0 ? "Cloud_A" : "Cloud_B"), new Vector3(12f + i * 24f, 5.4f + (i % 2) * 0.9f, 0f), 0.7f, -70);
            s.color = new Color(1f, 1f, 1f, 0.6f);
        }

        // hints
        var hints = Obj("Tutorial Hints", level, Vector3.zero).transform;
        AddHint(hints, 5f, "ELECTRIC SPIKES: dark = safe, flickering = about to turn on, bright = -15 HP. Cross while they are dark.");
        AddHint(hints, 12f, "CYBERPUNK SOLDIER: fast, with an electric baton. Hit it right after its swing.");
        AddHint(hints, 21f, "MOVING PLATFORM: jump on and ride it across the abyss.");
        AddHint(hints, 36.5f, "LASER GATE: the beam flickers before it fires. Run through while it is OFF - you cannot jump over it.");
        AddHint(hints, 45f, "SECURITY DRONE: it flashes red, then fires at you. Dodge (SHIFT) or jump, then jump and strike it.");
        AddHint(hints, 55f, "Electric WAVE: the panels turn on one after the other. Follow the dark gap!");
        AddHint(hints, 65f, "Two moving platforms and a lift. Time each jump.");
        AddHint(hints, 89f, "HYDRAULIC CRUSHERS slam one after the other. Watch the rhythm.");
        AddHint(hints, 117f, "A laser fires onto the platform over the pit. Land while it is OFF.");
        AddHint(hints, 128f, "TWO laser gates take turns. Both are off for a moment only - go!");

        // player in the Cyberpunk outfit
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.transform.position = Level5Layout.PlayerStart;
        follow.Target = player.transform;
        SetOutfit(player, L5Art + "Outfit/Cyberpunk_Outfit.png", "Boy_Cyberpunk", L5Art + "Outfit/Boy_Cyberpunk.controller");

        // managers
        var managers = new GameObject("Managers").transform;
        var lm = Obj("LevelManager", managers, Vector3.zero).AddComponent<LevelManager>();
        lm.fragmentIndex = 4;
        lm.nextScene = "Level6";
        lm.levelTitle = "LEVEL 5  -  CYBERPUNK FUTURE";
        lm.levelStory = "The boy arrives near a neon laboratory, wearing a jacket with glowing details. Four fragments are already in the Chrono Device.\n\n" +
                        "OBJECTIVE: enter the laboratory, defeat the Rogue Cyber Commander and recover the 5th fragment.\n\n" +
                        "Watch the warning signals: electric spikes, laser gates, crushers, drones and soldiers.";
        lm.bossIntroMessage = "THE ROGUE CYBER COMMANDER IS ONLINE!\nDodge his energy volleys - attack while he cools down.";
        lm.fragmentHintMessage = "The Rogue Cyber Commander is down!\nThe 5th fragment is floating in front of the laboratory - grab it!";
        lm.boss = boss;
        lm.arenaGate = gate;
        lm.fragment = fragment;
        lm.portal = portal;
        lm.cameraFollow = follow;
        lm.arenaCameraMinX = Level5Layout.ArenaGateX - 1f + 8.9f;
        lm.arenaCameraMaxX = right - 8.9f;
        var am = Obj("AudioManager", managers, Vector3.zero).AddComponent<AudioManager>();
        am.music = AssetDatabase.LoadAssetAtPath<AudioClip>(L5 + "Audio/Cyberpunk_Music.mp3");
        am.swordSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sword_Slice.mp3");
        am.musicVolume = 0.5f;
        var fx = Obj("Effects", managers, Vector3.zero).AddComponent<Effects>();
        fx.puffSprite = Gs("Glow.png");
        fx.slashSprite = Gs("SwordSlash.png");
        Obj("Level5Test (only runs with -autotest5)", managers, Vector3.zero).AddComponent<Level5Test>();

        BuildLevelUI(player.GetComponent<PlayerStats>(), 5);
        EditorSceneManager.SaveScene(scene, SceneDir + "Level5.unity");
    }

    // the Player prefab wears the Egypt outfit; in this level its picture + animations are swapped
    static void SetOutfit(GameObject player, string sheet, string prefix, string controllerPath)
    {
        var visual = player.transform.Find("Visual");
        var idle = SpriteNamed(sheet, prefix + "_Right_00");
        Rect b = OpaqueBounds(idle);
        float scale = 1.9f / b.height;
        visual.localScale = new Vector3(scale, scale, 1f);
        visual.localPosition = new Vector3(-b.center.x * scale, -0.1f, 0f);
        visual.GetComponent<SpriteRenderer>().sprite = idle;
        visual.GetComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
    }

    static void PlaceEnemy5(GameObject prefab, Transform parent, string name, Vector3 info)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = new Vector3(info.x, 0.05f, 0f);
        var ai = go.GetComponent<EnemyController>();
        ai.patrolLeftX = info.y;
        ai.patrolRightX = info.z;
    }

    static void PlaceDrone(Transform parent, string name, Vector3 info)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(drone5, parent);
        go.name = name;
        go.transform.position = new Vector3(info.x, 1.4f, 0f);
        var d = go.GetComponent<SecurityDrone>();
        d.patrolLeftX = info.y;
        d.patrolRightX = info.z;
        d.hoverY = 1.4f;
    }

    static void BuildLaserGate(Transform parent, int index, float x, float delay, float bottomY)
    {
        float top = Level5Layout.LaserTopY;
        float len = top - 0.45f - bottomY;
        var root = Obj("LaserGate_" + index, parent, new Vector3(x, top, 0f));
        root.tag = "Hazard";
        // emitter head pointing down (the head part of the LaserEmitter sprite, turned 90 degrees)
        var head = MakeSprite("Emitter", root.transform, SpriteNamed(L5Env, "LaserEmitter_Head"), Vector3.zero, 0.55f, OrderTraps + 1);
        head.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
        var light = MakeSprite("Emitter Light", root.transform, Gs("Glow.png"), new Vector3(0f, -0.35f, 0f), 0.6f, OrderTraps + 2);
        var mount = MakeSprite("Ceiling Mount", root.transform, Gs("Pixel.png"), new Vector3(0f, 1.6f, 0f), 1f, OrderTraps);
        mount.transform.localScale = new Vector3(0.22f, 2.6f, 1f);
        mount.color = new Color(0.18f, 0.18f, 0.25f);
        var beam = MakeSprite("Beam", root.transform, Gs("Pixel.png"), new Vector3(0f, -0.45f - len * 0.5f, 0f), 1f, OrderTraps + 1);
        beam.transform.localScale = new Vector3(0.3f, len, 1f);
        beam.color = new Color(1f, 0.25f, 0.3f);
        var bglow = MakeSprite("Beam Glow", root.transform, Gs("Glow.png"), new Vector3(0f, -0.45f - len * 0.5f, 0f), 1f, OrderTraps);
        bglow.color = new Color(1f, 0.2f, 0.25f, 0.45f);
        var hz = Obj("Beam Hit Box", root.transform, new Vector3(0f, -0.45f - len * 0.5f, 0f));
        var box = hz.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.4f, len);
        var hazard = hz.AddComponent<Hazard>();
        hazard.damage = 15; hazard.isActive = false;
        var lg = root.AddComponent<LaserGate>();
        lg.hazard = hazard; lg.beam = beam; lg.beamGlow = bglow; lg.emitterLight = light;
        lg.beamLength = len; lg.startDelay = delay;
        lg.offTime = 1.4f; lg.warningTime = 0.6f; lg.onTime = 1.0f;
        if (index == 0) { lg.offTime = 1.8f; lg.warningTime = 0.7f; lg.onTime = 1.2f; }   // intro gate: easier
    }

    static void BuildCrusher5(Transform parent, int index, float x, float delay)
    {
        const float scale = 0.75f;
        var sprite = SpriteNamed(L5Env, "HydraulicCrusher");
        Rect b = OpaqueBounds(sprite);
        float downY = -b.yMin * scale;
        var go = Obj("HydraulicCrusher_" + index, parent, new Vector3(x, downY + 3.3f, 0f));
        var visual = Obj("Visual", go.transform, Vector3.zero);
        MakeSprite("Sprite", visual.transform, sprite, new Vector3(-b.center.x * scale, 0f, 0f), scale, OrderTraps);
        var piston = MakeSprite("Piston", visual.transform, Gs("Pixel.png"), new Vector3(0f, b.yMax * scale + 3f, 0f), 1f, OrderTraps - 1);
        piston.transform.localScale = new Vector3(0.5f, 6f, 1f);
        piston.color = new Color(0.25f, 0.27f, 0.33f);
        var hz = Obj("CrushZone", go.transform, Vector3.zero);
        hz.tag = "Hazard";
        var box = hz.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        float h = b.height * scale * 0.5f;
        box.size = new Vector2(b.width * scale * 0.85f, h);
        box.offset = new Vector2(0f, b.yMin * scale + h * 0.5f);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var hazard = hz.AddComponent<Hazard>();
        hazard.damage = 15;
        var crusher = go.AddComponent<CrusherTrap>();
        crusher.downY = downY;
        crusher.upY = downY + 3.3f;
        crusher.hazard = hazard;
        crusher.visual = visual.transform;
        crusher.safeTime = 1.4f;
        crusher.warningTime = 0.8f;
        crusher.startDelay = delay;
    }

    static void BuildSaw5(Transform parent)
    {
        const float scale = 0.55f;
        var sprite = SpriteNamed(L5Env, "NeonSaw");
        Rect b = OpaqueBounds(sprite);
        float radius = Mathf.Max(b.width, b.height) * scale * 0.5f;
        var go = Obj("NeonSaw", parent, new Vector3(Level5Layout.SawLeftX, radius * 0.7f, 0f));
        go.tag = "Hazard";
        var spin = Obj("Spin", go.transform, Vector3.zero);
        MakeSprite("Sprite", spin.transform, sprite, new Vector3(-b.center.x * scale, -b.center.y * scale, 0f), scale, 28);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius * 0.75f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<Hazard>().damage = 15;
        var saw = go.AddComponent<SawTrap>();
        saw.leftX = Level5Layout.SawLeftX; saw.rightX = Level5Layout.SawRightX; saw.speed = 3.2f; saw.visual = spin.transform;
    }
}
