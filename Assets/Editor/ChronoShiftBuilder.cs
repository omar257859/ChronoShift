using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ChronoShift > Build Level 1 + Main Menu
// Creates the prefabs, the MainMenu scene and the Level1 scene from the team's art packs
// (ChronoShiftCharacters, Timeline Expansion - Pharaohs, Modular Backgrounds - Pharaohs).
// All positions come from LevelLayout.cs. Run it once; afterwards the scenes are normal
// Unity scenes that can be edited by hand (running the tool again rebuilds them from scratch).
public static partial class ChronoShiftBuilder
{
    const string Art = "Assets/ChronoShiftArt/";
    const string BoyPath = Art + "Timeline/Pharaohs/Outfit/";
    // the current level's art (Egypt by default; Level 5 switches them to Cyberpunk while it builds)
    static string EnvAtlas = Art + "Timeline/Pharaohs/Environment/Pharaohs_Environment.png";
    static string BgPng = Art + "Backgrounds/Pharaohs/PNG/Pharaohs_";
    static string OutfitSheet = Art + "Timeline/Pharaohs/Outfit/Pharaohs_Outfit.png";
    static string OutfitPrefix = "Boy_Pharaohs";
    static string OutfitLabel = "EGYPT";
    static Color EarthColor = new Color(0.42f, 0.25f, 0.13f);   // colour under the ground tiles
    const string Chars = Art + "Characters/";
    const string Gen = Art + "Generated/";
    const string PrefabDir = "Assets/Prefabs/";
    const string SceneDir = "Assets/Scenes/";

    // sorting orders
    const int OrderSky = -100, OrderPortal = 20, OrderTraps = 40, OrderEnemy = 45, OrderPickup = 48, OrderPlayer = 50, OrderProjectile = 55;

    static Font font;
    static PhysicsMaterial2D noFriction;
    static int groundLayer, playerLayer, enemyLayer;

    // ====================================================================== menu items
    [MenuItem("ChronoShift/Level 1 owner/Rebuild Level 1 + Menus (overwrites!)", false, 1)]
    public static void BuildAllMenu()
    {
        if (!Application.isBatchMode && File.Exists(SceneDir + "Level1.unity"))
        {
            if (!EditorUtility.DisplayDialog("ChronoShift", "This rebuilds Level1, MainMenu and Intro from scratch (Level 1 owner only).\nManual changes in those three scenes will be lost.\nLevel2..Level6 are NOT touched. Continue?", "Rebuild", "Cancel"))
                return;
        }
        BuildAll();
        EditorSceneManager.OpenScene(SceneDir + "Level1.unity");
    }

    [MenuItem("ChronoShift/Build Windows Game (.exe)", false, 2)]
    public static void BuildPlayerMenu()
    {
        UpdateBuildSettings();
        BuildPlayer();
        EditorUtility.RevealInFinder("Builds/Windows/ChronoShift.exe");
    }

    // ---- team tools: safe for everyone, they never overwrite an existing scene ----
    [MenuItem("ChronoShift/Team/Create Missing Level Scenes (2-6)", false, 20)]
    public static void CreateMissingLevelsMenu()
    {
        Setup();
        int made = CreateMissingLevelScenes();
        UpdateBuildSettings();
        EditorUtility.DisplayDialog("ChronoShift", made == 0 ? "All level scenes already exist. Nothing was changed." : made + " template scene(s) created in Assets/Scenes.", "OK");
    }

    [MenuItem("ChronoShift/Team/Update Build Settings (scene order)", false, 21)]
    public static void UpdateBuildSettingsMenu()
    {
        UpdateBuildSettings();
        EditorUtility.DisplayDialog("ChronoShift", "Build Settings: Intro, MainMenu, Level1 ... Level6 (the ones that exist).", "OK");
    }

    // Intro -> MainMenu -> Level1..Level6 (only the scenes that exist)
    public static void UpdateBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>();
        string[] names = { "Intro", "MainMenu", "Level1", "Level2", "Level3", "Level4", "Level5", "Level6" };
        foreach (string n in names)
            if (File.Exists(SceneDir + n + ".unity")) list.Add(new EditorBuildSettingsScene(SceneDir + n + ".unity", true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // command line: Unity.exe -batchmode -executeMethod ChronoShiftBuilder.BatchBuild
    public static void BatchBuild()
    {
        try
        {
            BuildAll();
            bool ok = BuildPlayer();
            EditorApplication.Exit(ok ? 0 : 2);
        }
        catch (Exception e)
        {
            Debug.LogError("BUILD FAILED: " + e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildAll()
    {
        Setup();
        BuildPrefabs();
        BuildIntro();
        BuildMainMenu();
        BuildLevel1();
        CreateMissingLevelScenes();     // Level2..Level6 templates, only if they do not exist yet
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoShift: Level 1 built.");
    }

    public static bool BuildPlayer()
    {
        PlayerSettings.productName = "ChronoShift";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        var options = new BuildPlayerOptions
        {
            scenes = Array.ConvertAll(EditorBuildSettings.scenes, s => s.path),
            locationPathName = "Builds/Windows/ChronoShift.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("ChronoShift build result: " + report.summary.result + "  errors: " + report.summary.totalErrors);
        return report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
    }

    // ====================================================================== setup
    static void Setup()
    {
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(SceneDir);
        Directory.CreateDirectory("Assets/Materials");

        // layers 6 Ground, 7 Player, 8 Enemy
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(6).stringValue = "Ground";
        layers.GetArrayElementAtIndex(7).stringValue = "Player";
        layers.GetArrayElementAtIndex(8).stringValue = "Enemy";
        var tags = tagManager.FindProperty("tags");
        foreach (string t in new[] { "Wall", "Enemy", "Boss", "Hazard", "Fragment", "Portal" })
        {
            bool found = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == t) found = true;
            if (!found) { tags.InsertArrayElementAtIndex(tags.arraySize); tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = t; }
        }
        tagManager.ApplyModifiedProperties();
        groundLayer = 6; playerLayer = 7; enemyLayer = 8;

        // generated sprites (fragment, portal, laser, dart, glow, pixel)
        ImportSprite(Gen + "Pixel.png", 4, FilterMode.Point);
        ImportSprite(Gen + "ChronoFragment.png", 32, FilterMode.Point);
        ImportSprite(Gen + "Dart.png", 48, FilterMode.Point);
        ImportSprite(Gen + "Portal.png", 100, FilterMode.Bilinear);
        ImportSprite(Gen + "GoldLaser.png", 100, FilterMode.Bilinear);
        ImportSprite(Gen + "Glow.png", 64, FilterMode.Bilinear);
        ImportSprite(Gen + "SwordSlash.png", 100, FilterMode.Bilinear);

        // cut stray pieces of neighbour frames out of the character sheets (keeps names, IDs and pivots)
        SpriteSheetCleaner.CleanAll();
        // 4-step run cycle with alternating legs (the sheets have the same leg forward in both run poses)
        RunCycleFixer.FixAll();

        noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Materials/NoFriction.physicsMaterial2D");
        if (noFriction == null)
        {
            noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(noFriction, "Assets/Materials/NoFriction.physicsMaterial2D");
        }
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        texCache.Clear();
    }

    static void ImportSprite(string path, float ppu, FilterMode filter)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        if (ti == null) throw new Exception("Missing texture " + path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = filter;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
    }

    // ====================================================================== asset helpers
    static Sprite SpriteNamed(string path, string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var s = o as Sprite;
            if (s != null && s.name == name) return s;
        }
        throw new Exception("Sprite '" + name + "' not found in " + path);
    }

    static Sprite FirstSprite(string path)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            var s = o as Sprite;
            if (s != null) return s;
        }
        throw new Exception("No sprite in " + path);
    }

    static Sprite Gs(string file) { return FirstSprite(Gen + file); }

    static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();

    // Bounds of the visible (non transparent) pixels of a sprite, in sprite units around its pivot.
    // AI generated sheets have a few stray pixels, so a row/column needs at least 3 solid pixels.
    static Rect OpaqueBounds(Sprite s)
    {
        string path = AssetDatabase.GetAssetPath(s.texture);
        Texture2D tex;
        if (!texCache.TryGetValue(path, out tex) || tex == null)
        {
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;   // survives opening new scenes
            ImageConversion.LoadImage(tex, File.ReadAllBytes(path));
            texCache[path] = tex;
        }
        Rect r = s.rect;
        float sx = (float)tex.width / s.texture.width, sy = (float)tex.height / s.texture.height;
        int x0 = Mathf.RoundToInt(r.x * sx), y0 = Mathf.RoundToInt(r.y * sy);
        int w = Mathf.RoundToInt(r.width * sx), h = Mathf.RoundToInt(r.height * sy);
        Color32[] px = tex.GetPixels32();
        int[] cols = new int[w], rows = new int[h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (px[(y0 + y) * tex.width + (x0 + x)].a > 128) { cols[x]++; rows[y]++; }
        int minX = 0, maxX = w - 1, minY = 0, maxY = h - 1;
        while (minX < w - 1 && cols[minX] < 3) minX++;
        while (maxX > 0 && cols[maxX] < 3) maxX--;
        while (minY < h - 1 && rows[minY] < 3) minY++;
        while (maxY > 0 && rows[maxY] < 3) maxY--;
        float ppu = s.pixelsPerUnit * sx;
        Vector2 pivot = s.pivot * sx;
        return Rect.MinMaxRect((minX - pivot.x) / ppu, (minY - pivot.y) / ppu, (maxX + 1 - pivot.x) / ppu, (maxY + 1 - pivot.y) / ppu);
    }

    static GameObject Obj(string name, Transform parent, Vector3 localPos)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go;
    }

    static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Vector3 localPos, float scale, int order)
    {
        var go = Obj(name, parent, localPos);
        go.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    // places a sprite so that the BOTTOM of its visible pixels is at the parent's origin (x centred)
    static SpriteRenderer SpriteOnGround(string name, Transform parent, Sprite sprite, float scale, int order, float extraY = 0f)
    {
        Rect b = OpaqueBounds(sprite);
        return MakeSprite(name, parent, sprite, new Vector3(-b.center.x * scale, -b.yMin * scale + extraY, 0f), scale, order);
    }

    // ====================================================================== prefabs
    static GameObject stalkerPrefab;
    static GameObject playerPrefab, mummyPrefab, scorpionPrefab, bossPrefab, dartPrefab, laserPrefab, dartLauncherPrefab, spikesPrefab;

    static void BuildPrefabs()
    {
        // --- projectiles ---
        var dart = Obj("Dart", null, Vector3.zero);
        AddProjectile(dart, Gs("Dart.png"), 1f, new Vector2(0.9f, 0.18f), 8f, 15, 3f);
        dartPrefab = SavePrefab(dart, "Dart");

        var laser = Obj("GoldLaser", null, Vector3.zero);
        AddProjectile(laser, Gs("GoldLaser.png"), 1.4f, new Vector2(1.2f, 0.28f), 9f, 20, 3f);
        var lglow = MakeSprite("Glow", laser.transform, Gs("Glow.png"), Vector3.zero, 1.6f, OrderProjectile - 1);
        lglow.color = new Color(1f, 0.8f, 0.2f, 0.5f);
        laserPrefab = SavePrefab(laser, "GoldLaser");

        // --- player: the boy in his Egyptian outfit (Timeline Expansion - Pharaohs outfit) ---
        var boyIdle = SpriteNamed(BoyPath + "Pharaohs_Outfit.png", "Boy_Pharaohs_Right_00");
        var boyCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BoyPath + "Boy_Pharaohs.controller");
        var player = BuildCharacter("Player", boyIdle, boyCtrl, 1.9f, 0.42f, playerLayer, "Player", OrderPlayer, 2.5f);
        var pc = player.AddComponent<PlayerController>();
        var stats = player.AddComponent<PlayerStats>();
        var gc = Obj("groundCheck", player.transform, Vector3.zero);
        pc.groundCheck = gc.transform;
        pc.groundCheckRadius = 0.18f;
        pc.whatIsGround = 1 << groundLayer;
        pc.anim = player.GetComponentInChildren<Animator>();
        pc.sr = player.GetComponentInChildren<SpriteRenderer>();
        stats.sr = pc.sr;
        playerPrefab = SavePrefab(player, "Player");

        // --- enemies (ChronoShiftCharacters pack) ---
        mummyPrefab = BuildEnemy<MummyEnemy>("Mummy", "Mummy", 2.15f, 0.45f, 50, e =>
        {
            e.maxSpeed = 1.2f; e.chaseSpeed = 3.2f; e.detectRange = 6f; e.attackRange = 1.3f;
            e.attackWindup = 0.45f; e.attackRecovery = 0.7f; e.attackCooldown = 1.1f; e.damage = 10;
        });
        scorpionPrefab = BuildEnemy<ScorpionEnemy>("DesertScorpion", "Desert Scorpion", 1.05f, 0.75f, 50, e =>
        {
            e.maxSpeed = 1.6f; e.chaseSpeed = 2.4f; e.detectRange = 4f; e.attackRange = 1.4f;
            e.attackWindup = 0.5f; e.attackRecovery = 0.8f; e.attackCooldown = 1.2f; e.damage = 10;
        });

        // --- the Cursed Mummy: hunts the player through the whole level until it is killed ---
        stalkerPrefab = BuildEnemy<StalkerEnemy>("Mummy", "Cursed Mummy", 2.45f, 0.45f, 75, e =>
        {
            e.maxSpeed = 3.4f; e.chaseSpeed = 3.4f; e.attackRange = 1.3f; e.detectRange = 999f;
            e.attackWindup = 0.4f; e.attackRecovery = 0.6f; e.attackCooldown = 1.0f; e.damage = 10;
            e.groundMask = 1 << groundLayer;
            e.activateX = LevelLayout.StalkerActivateX;
            // dark purple aura + red eyes so it looks different from the normal mummies
            var aura = MakeSprite("Cursed Aura", e.transform, Gs("Glow.png"), new Vector3(0f, 1.2f, 0f), 1f, OrderEnemy - 1);
            aura.transform.localScale = new Vector3(2.4f, 3.2f, 1f);
            aura.color = new Color(0.45f, 0.1f, 0.6f, 0.55f);
            var eyes = MakeSprite("Red Eyes", e.transform, Gs("Glow.png"), new Vector3(0.05f, 2.05f, 0f), 1f, OrderEnemy + 1);
            eyes.transform.localScale = new Vector3(0.6f, 0.3f, 1f);
            eyes.color = new Color(1f, 0.15f, 0.1f, 0.9f);
        }, "CursedMummy");

        // --- boss ---
        var bossIdle = SpriteNamed(Chars + "CursedPharaoh/CursedPharaoh.png", "CursedPharaoh_Right_00");
        var bossCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Chars + "CursedPharaoh/CursedPharaoh.controller");
        var boss = BuildCharacter("CursedPharaoh", bossIdle, bossCtrl, 2.8f, 0.4f, enemyLayer, "Boss", OrderEnemy, 3f);
        var bhp = boss.AddComponent<EnemyHealth>();
        bhp.displayName = "Cursed Pharaoh"; bhp.maxHealth = 200; bhp.health = 200; bhp.destroyOnDeath = false; bhp.knockbackForce = 0f;
        AddContactHitbox(boss, 2.8f, 0.4f);
        boss.AddComponent<SpriteJuice>().visual = boss.transform.Find("Visual");
        var bossAi = boss.AddComponent<CursedPharaohBoss>();
        bossAi.laserPrefab = laserPrefab;
        bossAi.contactDamage = 10;
        bossAi.anim = boss.GetComponentInChildren<Animator>();
        bossAi.sr = boss.GetComponentInChildren<SpriteRenderer>();
        bossAi.laserSpawnPoint = Obj("LaserSpawn", boss.transform, new Vector3(1.1f, 1.0f, 0f)).transform;
        bossAi.arenaLeftX = LevelLayout.ArenaLeft + 1f;
        bossAi.arenaRightX = LevelLayout.ArenaRight - 1f;
        boss.GetComponent<Rigidbody2D>().mass = 20f;
        bossPrefab = SavePrefab(boss, "CursedPharaoh");

        // --- traps ---
        var spikes = Obj("BronzeSpikes", null, Vector3.zero);
        var ssr = SpriteOnGround("Sprite", spikes.transform, SpriteNamed(EnvAtlas, "BronzeSpikes"), 0.55f, OrderTraps);
        Rect sb = OpaqueBounds(ssr.sprite);
        var sbox = spikes.AddComponent<BoxCollider2D>();
        sbox.isTrigger = true;
        sbox.size = new Vector2(sb.width * 0.55f * 0.85f, sb.height * 0.55f * 0.7f);
        sbox.offset = new Vector2(0f, sbox.size.y * 0.5f);
        spikes.AddComponent<Hazard>().damage = 15;
        spikes.tag = "Hazard";
        spikesPrefab = SavePrefab(spikes, "BronzeSpikes");

        var launcher = Obj("DartLauncher", null, Vector3.zero);
        var lsr = SpriteOnGround("Sprite", launcher.transform, SpriteNamed(EnvAtlas, "DartLauncher"), 0.8f, OrderTraps);
        Rect lb = OpaqueBounds(lsr.sprite);
        float lw = lb.width * 0.8f, lh = lb.height * 0.8f;
        // solid stone block = the right 35% of the picture (the left part is the nozzle)
        var lbox = launcher.AddComponent<BoxCollider2D>();
        lbox.size = new Vector2(lw * 0.35f, lh);
        lbox.offset = new Vector2(lw * 0.5f - lw * 0.175f, lh * 0.5f);
        launcher.layer = groundLayer;
        var dl = launcher.AddComponent<DartLauncher>();
        dl.dartPrefab = dartPrefab;
        dl.sr = lsr;
        dl.muzzle = Obj("Muzzle", launcher.transform, new Vector3(-lw * 0.5f + 0.2f, lh * 0.55f, 0f)).transform;
        dartLauncherPrefab = SavePrefab(launcher, "DartLauncher");
    }

    static void AddProjectile(GameObject go, Sprite sprite, float scale, Vector2 colliderSize, float speed, int damage, float life)
    {
        MakeSprite("Sprite", go.transform, sprite, Vector3.zero, scale, OrderProjectile);
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = colliderSize;
        var p = go.AddComponent<Projectile>();
        p.speed = speed; p.damage = damage; p.lifeTime = life;
    }

    static GameObject SavePrefabTo(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject SavePrefab(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    // character = root (Rigidbody2D + BoxCollider2D, origin at the feet) + "Visual" child (SpriteRenderer + Animator)
    static GameObject BuildCharacter(string name, Sprite idle, RuntimeAnimatorController ctrl, float targetHeight, float widthFactor,
                                     int layer, string tag, int order, float gravity)
    {
        if (ctrl == null) throw new Exception("Animator controller missing for " + name);
        Rect b = OpaqueBounds(idle);
        float scale = targetHeight / b.height;
        var root = new GameObject(name);
        root.layer = layer;
        root.tag = tag;
        // every frame's pivot is on the feet (SpriteSheetCleaner), so y = -0.1 puts the feet
        // 0.1 into the sand in ALL frames: the character stands ON the ground, never floats
        var visual = Obj("Visual", root.transform, new Vector3(-b.center.x * scale, -0.1f, 0f));
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = idle;
        sr.sortingOrder = order;
        var anim = visual.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var rb = root.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = gravity;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var box = root.AddComponent<BoxCollider2D>();
        float w = Mathf.Max(0.5f, b.width * scale * widthFactor);
        float h = targetHeight * 0.92f;
        box.size = new Vector2(w, h);
        box.offset = new Vector2(0f, h * 0.5f);
        box.sharedMaterial = noFriction;
        return root;
    }

    // trigger used for contact damage (on the Default layer so it still touches the Player layer)
    static void AddContactHitbox(GameObject enemy, float height, float widthFactor)
    {
        var body = enemy.GetComponent<BoxCollider2D>();
        var hit = Obj("ContactHitbox", enemy.transform, Vector3.zero);
        var box = hit.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(body.size.x * 0.8f, body.size.y * 0.8f);
        box.offset = body.offset;
    }

    static GameObject BuildEnemy<T>(string sheet, string displayName, float height, float widthFactor, int hp, Action<T> setup, string prefabName = null, string charsDir = null, string prefabDir = null) where T : EnemyController
    {
        string cd = charsDir ?? Chars;
        var idle = SpriteNamed(cd + sheet + "/" + sheet + ".png", sheet + "_Right_00");
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(cd + sheet + "/" + sheet + ".controller");
        var go = BuildCharacter(sheet, idle, ctrl, height, widthFactor, enemyLayer, "Enemy", OrderEnemy, 3f);
        var health = go.AddComponent<EnemyHealth>();
        health.displayName = displayName; health.maxHealth = hp; health.health = hp;
        AddContactHitbox(go, height, widthFactor);

        // small health bar above the head (like the prototype sketch)
        var bar = Obj("HealthBar", go.transform, new Vector3(0f, height + 0.35f, 0f));
        var bg = MakeSprite("Background", bar.transform, Gs("Pixel.png"), Vector3.zero, 1f, 60);
        bg.transform.localScale = new Vector3(1.0f, 0.14f, 1f);
        bg.color = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        var fill = MakeSprite("Fill", bar.transform, Gs("Pixel.png"), Vector3.zero, 1f, 61);
        fill.transform.localScale = new Vector3(0.96f, 0.09f, 1f);
        fill.color = new Color(0.85f, 0.15f, 0.1f);
        health.healthBarRoot = bar;
        health.healthBarFill = fill.transform;

        var ai = go.AddComponent<T>();
        ai.anim = go.GetComponentInChildren<Animator>();
        ai.sr = go.GetComponentInChildren<SpriteRenderer>();
        setup(ai);
        go.AddComponent<SpriteJuice>().visual = go.transform.Find("Visual");   // breathing, walk bounce, hit squash, death fade
        if (prefabDir != null) return SavePrefabTo(go, prefabDir + (prefabName ?? sheet) + ".prefab");
        return SavePrefab(go, prefabName ?? sheet);
    }

    // ====================================================================== LEVEL 1
    static void BuildLevel1()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- camera ----------
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.36f, 0.78f, 0.86f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(3f, 3.4f, -10f);
        var follow = camGo.AddComponent<CameraFollow>();
        follow.minX = -6f + 8.9f; follow.maxX = LevelLayout.LevelRight - 8.9f;
        follow.minY = 3.4f; follow.maxY = 5.5f;
        follow.offset = new Vector2(2f, 1.5f);

        // sky glued to the camera
        var sky = MakeSprite("Sky", camGo.transform, FirstSprite(BgPng + "Sky.png"), new Vector3(0f, 0f, 20f), 1f, OrderSky);
        sky.transform.localScale = new Vector3(4.4f, 2.5f, 1f);

        BuildBackground();

        // ---------- level root ----------
        var level = new GameObject("Level 1 - Ancient Egypt").transform;
        var groundRoot = Obj("Ground", level, Vector3.zero).transform;
        int gi = 0;
        foreach (var seg in LevelLayout.Ground) BuildGroundSegment(groundRoot, seg, gi++);
        // dark pits between the ground pieces, so the player can SEE where the holes are
        for (int k = 0; k + 1 < LevelLayout.Ground.Length; k++)
        {
            float l = LevelLayout.Ground[k].right, r = LevelLayout.Ground[k + 1].left;
            var pit = MakeSprite("Pit " + k, groundRoot, Gs("Pixel.png"), new Vector3((l + r) * 0.5f, -5.3f, 0f), 1f, 29);
            pit.transform.localScale = new Vector3(r - l + 0.2f, 10f, 1f);
            pit.color = new Color(0.16f, 0.08f, 0.04f);
            var rim = MakeSprite("Pit Shadow " + k, groundRoot, Gs("Glow.png"), new Vector3((l + r) * 0.5f, -0.3f, 0f), 1f, 29);
            rim.transform.localScale = new Vector3((r - l) * 1.2f, 1.2f, 1f);
            rim.color = new Color(0.05f, 0.02f, 0f, 0.8f);
        }

        // invisible walls at both ends
        AddWall(level, "Left Boundary", -6f, true);
        AddWall(level, "Right Boundary", LevelLayout.LevelRight, true);

        // deadly drop under all pits (Lab 5)
        var drop = Obj("DeadlyDrop", level, new Vector3(70f, LevelLayout.DeathY, 0f));
        var dbox = drop.AddComponent<BoxCollider2D>();
        dbox.isTrigger = true;
        dbox.size = new Vector2(220f, 1f);
        drop.AddComponent<DeadlyDrop>();

        // ---------- platforms ----------
        var platRoot = Obj("Platforms", level, Vector3.zero).transform;
        int pi = 0;
        foreach (var p in LevelLayout.Platforms) BuildPlatform(platRoot, p, pi++);

        // ---------- traps ----------
        var trapRoot = Obj("Traps", level, Vector3.zero).transform;
        int si = 1;
        foreach (float x in LevelLayout.Spikes)
        {
            var s = (GameObject)PrefabUtility.InstantiatePrefab(spikesPrefab, trapRoot);
            s.name = "BronzeSpikes_" + si++;
            s.transform.position = new Vector3(x, 0f, 0f);
        }
        var launcher = (GameObject)PrefabUtility.InstantiatePrefab(dartLauncherPrefab, trapRoot);
        launcher.transform.position = new Vector3(LevelLayout.DartLauncherX, 0f, 0f);
        BuildSaw(trapRoot);
        BuildCrusher(trapRoot);

        // ---------- enemies ----------
        var enemyRoot = Obj("Enemies", level, Vector3.zero).transform;
        PlaceEnemy(scorpionPrefab, enemyRoot, "Scorpion_1", LevelLayout.Scorpion1);
        PlaceEnemy(mummyPrefab, enemyRoot, "Mummy_1", LevelLayout.Mummy1);
        PlaceEnemy(scorpionPrefab, enemyRoot, "Scorpion_2", LevelLayout.Scorpion2);
        PlaceEnemy(mummyPrefab, enemyRoot, "Mummy_2", LevelLayout.Mummy2);
        var stalker = (GameObject)PrefabUtility.InstantiatePrefab(stalkerPrefab, enemyRoot);
        stalker.name = "Cursed Mummy (hunter)";
        stalker.transform.position = new Vector3(LevelLayout.StalkerX, 0.05f, 0f);

        // ---------- the Time Keeper NPC (story at the start) ----------
        BuildTimeKeeper(level);

        // ---------- boss area ----------
        var bossArea = Obj("Boss Area", level, Vector3.zero).transform;
        var checkpoint = BuildCheckpoint(bossArea);
        var gate = AddWall(bossArea, "Arena Gate", LevelLayout.ArenaGateX, false);
        // covers the whole arena floor (from the trigger line to the right wall)
        float arenaW = LevelLayout.ArenaRight - LevelLayout.ArenaTriggerX;
        var trig = Obj("BossArenaTrigger", bossArea, new Vector3(LevelLayout.ArenaTriggerX + arenaW * 0.5f, 3f, 0f));
        var tbox = trig.AddComponent<BoxCollider2D>();
        tbox.isTrigger = true; tbox.size = new Vector2(arenaW, 8f);
        trig.AddComponent<BossArenaTrigger>();
        var temple = SpriteOnGround("Egyptian Temple", Obj("Temple", bossArea, new Vector3(LevelLayout.TempleX, -0.1f, 0f)).transform,
                                    FirstSprite(BgPng + "Egyptian_Temple.png"), 2.6f, -12);
        var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, bossArea);
        boss.name = "Cursed Pharaoh (Boss)";
        boss.transform.position = new Vector3(LevelLayout.BossX, 0.05f, 0f);
        var fragment = BuildFragment(bossArea);
        var portal = BuildPortal(bossArea);

        // ---------- decorations ----------
        BuildDecorations(level);

        // ---------- tutorial hints ----------
        var hints = Obj("Tutorial Hints", level, Vector3.zero).transform;
        AddHint(hints, 9f, "DESERT SCORPION ahead!  Press X or J to swing your sword (2 hits).  Touching it hurts (-10 HP).");
        AddHint(hints, 24f, "BRONZE SPIKES: jump over them with SPACE.  Traps cost -15 HP.");
        AddHint(hints, 30.5f, "MUMMY: it chases you and punches.  Hit it after its punch, or dodge with SHIFT.");
        AddHint(hints, 41.5f, "Sandstone platforms: jump from block to block.  Falling into a pit = retry.");
        AddHint(hints, 64f, "DART LAUNCHER: it flashes red before it fires.  Jump the darts, then jump over the launcher.");
        AddHint(hints, 74.5f, "SUN-DISC SAW: it slides along the floor.  Time your jump over it.");
        AddHint(hints, 91.5f, "SANDSTONE CRUSHER: it shakes before it slams.  Run under it while it rises.");
        AddHint(hints, 109f, "CRACKED STONES crumble when you land on them - keep moving!");

        // ---------- player ----------
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.transform.position = LevelLayout.PlayerStart;
        follow.Target = player.transform;

        // ---------- managers ----------
        var managers = new GameObject("Managers").transform;
        var lm = Obj("LevelManager", managers, Vector3.zero).AddComponent<LevelManager>();
        lm.boss = boss;
        lm.fragmentIndex = 0;
        lm.nextScene = "Level2";
        lm.levelTitle = "LEVEL 1  -  ANCIENT EGYPT";
        lm.levelStory = "The boy wakes up near the pyramids, wearing Egyptian clothes. The damaged Chrono Device beside him has six empty sockets.\n\n" +
                        "OBJECTIVE: follow the Chrono Device signal to the temple, defeat the Cursed Pharaoh and recover the first fragment.\n\n" +
                        "Talk to the Time Keeper first. Watch out for scorpions, mummies, spikes, darts, the saw and the crusher.";
        lm.bossIntroMessage = "THE CURSED PHARAOH AWAKENS!\nStay out of his staff range and strike after each attack.";
        lm.fragmentHintMessage = "The Cursed Pharaoh is defeated!\nThe Chrono Device fragment fell in front of the temple steps - grab it!";
        lm.arenaGate = gate;
        lm.fragment = fragment;
        lm.portal = portal;
        lm.cameraFollow = follow;
        lm.arenaCameraMinX = LevelLayout.ArenaGateX - 1f + 8.9f;
        lm.arenaCameraMaxX = LevelLayout.LevelRight - 8.9f;
        ConfigureAudio(Obj("AudioManager", managers, Vector3.zero).AddComponent<AudioManager>());
        var fx = Obj("Effects", managers, Vector3.zero).AddComponent<Effects>();
        fx.puffSprite = Gs("Glow.png");
        fx.slashSprite = Gs("SwordSlash.png");
        Obj("AutoTest (only runs with -autotest)", managers, Vector3.zero).AddComponent<AutoTest>();

        BuildLevelUI(player.GetComponent<PlayerStats>());

        EditorSceneManager.SaveScene(scene, SceneDir + "Level1.unity");
    }

    static void BuildBackground()
    {
        var bg = new GameObject("Background (parallax)").transform;

        // one big sky behind the whole level, so the Scene view is not black outside the camera frame
        // (in the game the camera also carries its own sky, which is drawn on top of this one)
        var worldSky = MakeSprite("Sky (whole level)", bg, FirstSprite(BgPng + "Sky.png"), new Vector3(70f, 6f, 0f), 1f, OrderSky - 1);
        worldSky.transform.localScale = new Vector3(42f, 6.4f, 1f);

        var sunLayer = Obj("Sun", bg, Vector3.zero);
        sunLayer.AddComponent<ParallaxLayer>().parallax = 0.95f;
        MakeSprite("Sun", sunLayer.transform, FirstSprite(BgPng + "Sun_or_Moon.png"), new Vector3(-1f, 7f, 0f), 0.7f, -95);

        var clouds = Obj("Clouds", bg, Vector3.zero);
        clouds.AddComponent<ParallaxLayer>().parallax = 0.85f;
        string[] cloudNames = { "Cloud_Large", "Cloud_Small", "Cloud_Wide" };
        for (int i = 0; i < 9; i++)
            MakeSprite("Cloud " + i, clouds.transform, FirstSprite(BgPng + cloudNames[i % 3] + ".png"),
                       new Vector3(-8f + i * 9.5f, 6.4f + (i % 3) * 0.7f, 0f), 1.4f, -90);

        BuildRepeatingLayer(bg, "Mountains", 0.75f, new[] { "Mountain_A", "Mountain_B" }, 3.2f, 0.3f, -60, -30f, 160f);
        BuildRepeatingLayer(bg, "Hills", 0.55f, new[] { "Hill_A", "Hill_B" }, 2.6f, -0.3f, -50, -30f, 180f);

        var pyramids = Obj("Pyramids", bg, Vector3.zero);
        pyramids.AddComponent<ParallaxLayer>().parallax = 0.4f;
        float[] px = { 8f, 40f, 75f, 105f };
        for (int i = 0; i < px.Length; i++)
            SpriteOnGround("Pyramid " + i, Obj("Pyramid " + i, pyramids.transform, new Vector3(px[i], -0.4f, 0f)).transform,
                           FirstSprite(BgPng + "Pyramid.png"), 2.4f, -45);
    }

    static void BuildRepeatingLayer(Transform parent, string name, float parallax, string[] pieces, float scale, float bottomY, int order, float fromX, float toX)
    {
        var layer = Obj(name, parent, Vector3.zero);
        layer.AddComponent<ParallaxLayer>().parallax = parallax;
        float x = fromX;
        int i = 0;
        while (x < toX)
        {
            var sprite = FirstSprite(BgPng + pieces[i % pieces.Length] + ".png");
            Rect b = OpaqueBounds(sprite);
            float w = b.width * scale;
            var holder = Obj(name + " " + i, layer.transform, new Vector3(x + w * 0.5f, bottomY, 0f));
            SpriteOnGround("Sprite", holder.transform, sprite, scale, order);
            x += w * 0.92f;
            i++;
        }
    }

    static void BuildGroundSegment(Transform parent, LevelLayout.Segment seg, int index)
    {
        var go = Obj("Ground " + index + "  (x " + seg.left + " to " + seg.right + ")", parent, new Vector3((seg.left + seg.right) * 0.5f, 0f, 0f));
        go.layer = groundLayer;
        float width = seg.right - seg.left;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, 8f);
        box.offset = new Vector2(0f, -4f);
        box.sharedMaterial = noFriction;

        var tileA = FirstSprite(BgPng + "Ground_A.png");
        var tileB = FirstSprite(BgPng + "Ground_B.png");
        const float gs = 1.25f;
        Rect b = OpaqueBounds(tileA);
        float tw = b.width * gs;
        int n = Mathf.Max(1, Mathf.CeilToInt((width - 0.1f) / (tw - 0.08f)));
        float step = n > 1 ? (width - tw) / (n - 1) : 0f;
        for (int i = 0; i < n; i++)
        {
            var sprite = i % 2 == 0 ? tileA : tileB;
            Rect tb = OpaqueBounds(sprite);
            float cx = -width * 0.5f + tw * 0.5f + i * step;
            if (n == 1) cx = 0f;
            MakeSprite("Tile " + i, go.transform, sprite, new Vector3(cx - tb.center.x * gs, -tb.yMax * gs + 0.06f, 0f), gs, 30);
        }
        // dark earth under the tiles so the bottom of the screen is never empty
        var fill = MakeSprite("Earth", go.transform, Gs("Pixel.png"), new Vector3(0f, -b.height * gs - 4.5f + 0.2f, 0f), 1f, 29);
        fill.transform.localScale = new Vector3(width - 0.1f, 9f, 1f);
        fill.color = EarthColor;
    }

    static GameObject AddWall(Transform parent, string name, float x, bool invisible)
    {
        var go = Obj(name, parent, new Vector3(x, 0f, 0f));
        go.layer = groundLayer;
        go.tag = "Wall";
        var box = go.AddComponent<BoxCollider2D>();
        if (invisible)
        {
            box.size = new Vector2(1f, 30f);
            box.offset = new Vector2(x < 0 ? -0.5f : 0.5f, 10f);
        }
        else
        {
            var sr = SpriteOnGround("Sprite", go.transform, SpriteNamed(EnvAtlas, "Wall"), 1.55f, 35);
            Rect b = OpaqueBounds(sr.sprite);
            box.size = new Vector2(b.width * 1.55f * 0.9f, b.height * 1.55f);
            box.offset = new Vector2(0f, b.height * 1.55f * 0.5f);
            // a second block on top so the gate cannot be jumped over
            var top = SpriteOnGround("Sprite Top", go.transform, SpriteNamed(EnvAtlas, "Wall"), 1.55f, 35, b.height * 1.55f - 0.1f);
            box.size = new Vector2(box.size.x, b.height * 1.55f * 2f);
            box.offset = new Vector2(0f, b.height * 1.55f);
        }
        box.sharedMaterial = noFriction;
        return go;
    }

    static GameObject BuildPlatform(Transform parent, LevelLayout.PlatformInfo p, int index)
    {
        const float ps = 1.5f;   // platforms 1.5x bigger so they are easy to land on
        var go = Obj((p.cracked ? "CrackedPlatform " : "Platform ") + index, parent, new Vector3(p.x, p.top, 0f));
        go.layer = groundLayer;
        var sprite = SpriteNamed(EnvAtlas, p.type);
        Rect b = OpaqueBounds(sprite);
        var sr = MakeSprite("Sprite", go.transform, sprite, new Vector3(-b.center.x * ps, -b.yMax * ps + 0.06f, 0f), ps, 30);
        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(b.width * ps * 0.94f, 0.4f);
        box.offset = new Vector2(0f, -0.2f);
        box.usedByEffector = true;
        box.sharedMaterial = noFriction;
        var eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 170f;
        if (p.cracked)
        {
            var cp = go.AddComponent<CrackedPlatform>();
            cp.solidCollider = box;
            cp.sr = sr;
        }
        return go;
    }

    static void BuildSaw(Transform parent)
    {
        const float scale = 0.6f;
        var sprite = SpriteNamed(EnvAtlas, "SunDiscSaw");
        Rect b = OpaqueBounds(sprite);
        float radius = Mathf.Max(b.width, b.height) * scale * 0.5f;
        var go = Obj("SunDiscSaw", parent, new Vector3(LevelLayout.SawLeftX, radius * 0.75f, 0f));
        go.tag = "Hazard";
        var spin = Obj("Spin", go.transform, Vector3.zero);
        MakeSprite("Sprite", spin.transform, sprite, new Vector3(-b.center.x * scale, -b.center.y * scale, 0f), scale, 28);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = radius * 0.8f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<Hazard>().damage = 15;
        var saw = go.AddComponent<SawTrap>();
        saw.leftX = LevelLayout.SawLeftX; saw.rightX = LevelLayout.SawRightX; saw.speed = 2.6f; saw.visual = spin.transform;
    }

    static void BuildCrusher(Transform parent)
    {
        const float scale = 0.8f;
        var sprite = SpriteNamed(EnvAtlas, "SandstoneCrusher");
        Rect b = OpaqueBounds(sprite);
        float downY = -b.yMin * scale;
        var go = Obj("SandstoneCrusher", parent, new Vector3(LevelLayout.CrusherX, downY + 3.3f, 0f));
        var visual = Obj("Visual", go.transform, Vector3.zero);
        MakeSprite("Sprite", visual.transform, sprite, new Vector3(-b.center.x * scale, 0f, 0f), scale, OrderTraps);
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
    }

    static void PlaceEnemy(GameObject prefab, Transform parent, string name, Vector3 info)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.position = new Vector3(info.x, 0.05f, 0f);
        var ai = go.GetComponent<EnemyController>();
        ai.patrolLeftX = info.y;
        ai.patrolRightX = info.z;
    }

    static GameObject BuildCheckpoint(Transform parent)
    {
        var go = Obj("Boss Checkpoint", parent, new Vector3(LevelLayout.CheckpointX, 0f, 0f));
        var pillar = SpriteOnGround("Pillar", go.transform, SpriteNamed(EnvAtlas, "Decoration_B"), 0.75f, 20);
        var glow = MakeSprite("Glow", go.transform, Gs("Glow.png"), new Vector3(0f, 1.6f, 0f), 2.2f, 19);
        glow.color = new Color(1f, 0.8f, 0.3f, 0.75f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1.6f, 3f);
        box.offset = new Vector2(0f, 1.5f);
        var cp = go.AddComponent<Checkpoint>();
        cp.glow = glow;
        cp.pillar = pillar;
        return go;
    }

    static ChronoFragment BuildFragment(Transform parent)
    {
        var go = Obj("Chrono Fragment (Egypt)", parent, new Vector3(LevelLayout.FragmentX, 0f, 0f));
        go.tag = "Fragment";
        var glow = MakeSprite("Glow", go.transform, Gs("Glow.png"), new Vector3(0f, 1.1f, 0f), 1.6f, OrderPickup - 1);
        glow.color = new Color(1f, 0.85f, 0.3f, 0.8f);
        var vis = MakeSprite("Fragment", go.transform, Gs("ChronoFragment.png"), new Vector3(0f, 1.1f, 0f), 1.1f, OrderPickup);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.7f;
        col.offset = new Vector2(0f, 1.1f);
        var f = go.AddComponent<ChronoFragment>();
        f.fragmentIndex = 0;
        f.visual = vis.transform;
        f.glow = glow.transform;
        return f;
    }

    static Portal BuildPortal(Transform parent)
    {
        var go = Obj("Portal to the Wild West", parent, new Vector3(LevelLayout.PortalX, 0f, 0f));
        go.tag = "Portal";
        var glow = MakeSprite("Glow", go.transform, Gs("Glow.png"), new Vector3(0f, 1.4f, 0f), 4f, OrderPortal - 1);
        glow.color = new Color(0.5f, 0.85f, 1f, 0.55f);
        var sr = MakeSprite("Portal", go.transform, Gs("Portal.png"), new Vector3(0f, 1.4f, 0f), 1.1f, OrderPortal);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(0.9f, 2.6f);
        box.offset = new Vector2(0f, 1.3f);
        var p = go.AddComponent<Portal>();
        p.sr = sr;
        p.glow = glow;
        return p;
    }

    static void BuildDecorations(Transform level)
    {
        var deco = Obj("Decorations", level, Vector3.zero).transform;
        var palm = SpriteNamed(EnvAtlas, "Decoration_A");
        var pillar = SpriteNamed(EnvAtlas, "Decoration_B");
        var obelisk = FirstSprite(BgPng + "Decoration_B.png");
        var palm2 = FirstSprite(BgPng + "Decoration_A.png");
        float[] palms = { -3f, 20.5f, 33.5f, 57.5f, 86f, 99.5f, 118f };
        for (int i = 0; i < palms.Length; i++)
            SpriteOnGround("Palm " + i, Obj("Palm " + i, deco, new Vector3(palms[i], -0.05f, 0f)).transform, i % 2 == 0 ? palm : palm2, i % 2 == 0 ? 0.75f : 1.1f, 10);
        float[] pillars = { 7.5f, 45.5f, 67f, 102.5f };
        for (int i = 0; i < pillars.Length; i++)
            SpriteOnGround("Pillar " + i, Obj("Pillar " + i, deco, new Vector3(pillars[i], -0.05f, 0f)).transform, pillar, 0.6f, 9);
        float[] obelisks = { 128.5f, 146f };
        for (int i = 0; i < obelisks.Length; i++)
            SpriteOnGround("Obelisk " + i, Obj("Obelisk " + i, deco, new Vector3(obelisks[i], -0.05f, 0f)).transform, obelisk, 1.2f, -11);
        var c1 = SpriteNamed(EnvAtlas, "Cloud_A");
        var c2 = SpriteNamed(EnvAtlas, "Cloud_B");
        for (int i = 0; i < 6; i++)
        {
            var s = MakeSprite("Sand Cloud " + i, deco, i % 2 == 0 ? c1 : c2, new Vector3(15f + i * 24f, 5.6f + (i % 2) * 0.8f, 0f), 0.8f, -70);
            s.color = new Color(1f, 1f, 1f, 0.7f);
        }
    }

    static void AddHint(Transform parent, float x, string text)
    {
        var go = Obj("Hint x" + x, parent, new Vector3(x, 3f, 0f));
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(1f, 8f);
        var t = go.AddComponent<TutorialTrigger>();
        t.hint = text;
        t.duration = 6f;
    }

    // ====================================================================== UI helpers
    static readonly Color Navy = new Color(0.07f, 0.09f, 0.22f, 0.97f);
    static readonly Color NavyLight = new Color(0.12f, 0.16f, 0.36f, 1f);
    static readonly Color Gold = new Color(0.96f, 0.74f, 0.17f, 1f);
    static readonly Color RedBtn = new Color(0.55f, 0.11f, 0.12f, 1f);
    static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);

    static RectTransform UIRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(string name, Transform parent, float inset = 0f)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    static Image Img(string name, Transform parent, Color c, Vector2 anchor, Vector2 pos, Vector2 size, Sprite sprite = null)
    {
        var img = UIRect(name, parent, anchor, pos, size).gameObject.AddComponent<Image>();
        img.color = c;
        if (sprite != null) { img.sprite = sprite; img.preserveAspect = true; }
        return img;
    }

    static Image StretchImg(string name, Transform parent, Color c, float inset = 0f)
    {
        var img = Stretch(name, parent, inset).gameObject.AddComponent<Image>();
        img.color = c;
        return img;
    }

    // gold frame + navy fill, returns the inner (fill) image
    static Image Framed(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color border, Color fill, float thickness = 5f)
    {
        var outer = Img(name, parent, border, anchor, pos, size);
        return StretchImg("Inner", outer.transform, fill, thickness);
    }

    static Text Txt(string name, Transform parent, string text, int size, Color c, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 rectSize, bool outline = false)
    {
        var t = UIRect(name, parent, anchor, pos, rectSize).gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = c;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        if (outline)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.15f, 0.07f, 0f, 1f);
            o.effectDistance = new Vector2(3f, -3f);
        }
        return t;
    }

    static Button Btn(string name, Transform parent, string label, Color bg, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize = 40)
    {
        var frame = Img(name, parent, Gold, anchor, pos, size);
        var inner = StretchImg("Inner", frame.transform, bg, 4f);
        var b = frame.gameObject.AddComponent<Button>();
        b.targetGraphic = inner;
        var colors = b.colors;
        colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        b.colors = colors;
        var t = Txt("Label", frame.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
        return b;
    }

    static Transform MakeCanvas(string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        return go.transform;
    }

    static GameObject Panel(string name, Transform canvas, out Transform box, Vector2 size)
    {
        var dim = StretchImg(name, canvas, Dim);
        box = Framed("Box", dim.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size, Gold, Navy, 6f).transform;
        return dim.gameObject;
    }

    // ====================================================================== Level UI
    static void BuildLevelUI(PlayerStats player, int levelNumber = 1)
    {
        var canvas = MakeCanvas("Canvas (UI)");
        var ui = canvas.gameObject.AddComponent<UIManager>();
        ui.player = player;
        Vector2 TL = new Vector2(0f, 1f), TR = new Vector2(1f, 1f), TC = new Vector2(0.5f, 1f), BC = new Vector2(0.5f, 0f), BL = new Vector2(0f, 0f), C = new Vector2(0.5f, 0.5f);

        // ---- HUD: health (top-left, like the prototype) ----
        var hud = Stretch("HUD", canvas);
        var hpFrame = Framed("Health Bar", hud, TL, new Vector2(40f, -36f), new Vector2(560f, 58f), Gold, new Color(0.1f, 0.1f, 0.15f, 0.9f), 4f);
        var fill = StretchImg("Fill", hpFrame.transform, new Color(0.3f, 0.85f, 0.2f), 4f);
        fill.sprite = Gs("Pixel.png");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        ui.healthFill = fill;
        ui.healthText = Txt("HP Text", hpFrame.transform, "HP 100 / 100", 32, Color.white, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(540f, 58f));
        ui.healthText.gameObject.AddComponent<Shadow>().effectColor = Color.black;
        Img("Fragment Icon", hud, Color.white, TL, new Vector2(40f, -104f), new Vector2(54f, 54f), Gs("ChronoFragment.png"));
        ui.fragmentText = Txt("Fragments Text", hud, "CHRONO FRAGMENTS  0 / 6", 34, Gold, TextAnchor.MiddleLeft, TL, new Vector2(104f, -104f), new Vector2(600f, 54f), true);
        Txt("Controls", hud, "I: Inventory     ESC: Pause", 26, new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleLeft, BL, new Vector2(30f, 20f), new Vector2(600f, 40f), true);

        // ---- boss bar (top-right) ----
        var bossBar = UIRect("Boss Bar", hud, TR, new Vector2(-40f, -30f), new Vector2(640f, 110f));
        ui.bossBarRoot = bossBar.gameObject;
        ui.bossNameText = Txt("Boss Name", bossBar, "CURSED PHARAOH", 34, Gold, TextAnchor.MiddleRight, TR, Vector2.zero, new Vector2(640f, 44f), true);
        var bossFrame = Framed("Bar", bossBar, TR, new Vector2(0f, -50f), new Vector2(640f, 46f), Gold, new Color(0.1f, 0.1f, 0.15f, 0.9f), 4f);
        var bfill = StretchImg("Fill", bossFrame.transform, new Color(0.85f, 0.15f, 0.1f), 4f);
        bfill.sprite = Gs("Pixel.png");
        bfill.type = Image.Type.Filled;
        bfill.fillMethod = Image.FillMethod.Horizontal;
        bfill.fillOrigin = 1;
        ui.bossFill = bfill;

        // ---- message pop-up (top centre) ----
        var msg = Framed("Message Panel", canvas, TC, new Vector2(0f, -150f), new Vector2(1150f, 150f), Gold, Navy, 4f);
        ui.messagePanel = msg.transform.parent.gameObject;
        ui.messageText = Txt("Text", msg.transform, "", 34, Color.white, TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(1100f, 140f));

        // ---- hint (bottom centre) ----
        var hint = Img("Hint Panel", canvas, new Color(0f, 0f, 0f, 0.65f), BC, new Vector2(0f, 70f), new Vector2(1650f, 90f));
        ui.hintPanel = hint.gameObject;
        ui.hintText = Txt("Text", hint.transform, "", 30, new Color(1f, 0.95f, 0.75f), TextAnchor.MiddleCenter, C, Vector2.zero, new Vector2(1600f, 90f));

        // ---- story / objective ----
        Transform box;
        ui.storyPanel = Panel("Story Panel", canvas, out box, new Vector2(1250f, 680f));
        ui.storyTitle = Txt("Title", box, "LEVEL 1", 64, Gold, TextAnchor.MiddleCenter, TC, new Vector2(0f, -40f), new Vector2(1200f, 90f), true);
        ui.storyBody = Txt("Body", box, "", 34, Color.white, TextAnchor.UpperLeft, TC, new Vector2(0f, -160f), new Vector2(1100f, 360f));
        var startBtn = Btn("Start Button", box, "START", RedBtn, BC, new Vector2(0f, 40f), new Vector2(420f, 90f), 44);
        ui.storyButtonText = startBtn.GetComponentInChildren<Text>();
        UnityEventTools.AddPersistentListener(startBtn.onClick, ui.CloseStory);
        Txt("Tip", box, "(Enter / Space)", 24, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, BC, new Vector2(0f, 8f), new Vector2(600f, 30f));

        // ---- game over ----
        ui.gameOverPanel = Panel("Game Over Panel", canvas, out box, new Vector2(1000f, 520f));
        ui.gameOverTitle = Txt("Title", box, "YOU WERE DEFEATED", 70, new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleCenter, TC, new Vector2(0f, -50f), new Vector2(960f, 100f), true);
        ui.gameOverBody = Txt("Body", box, "", 34, Color.white, TextAnchor.MiddleCenter, C, new Vector2(0f, 30f), new Vector2(900f, 140f));
        var retry = Btn("Retry Button", box, "RETRY", RedBtn, BC, new Vector2(-220f, 50f), new Vector2(380f, 90f));
        UnityEventTools.AddPersistentListener(retry.onClick, ui.OnRetryButton);
        var menu1 = Btn("Main Menu Button", box, "MAIN MENU", NavyLight, BC, new Vector2(220f, 50f), new Vector2(380f, 90f));
        UnityEventTools.AddPersistentListener(menu1.onClick, ui.OnMainMenuButton);

        // ---- level complete ----
        ui.levelCompletePanel = Panel("Level Complete Panel", canvas, out box, new Vector2(1100f, 680f));
        Txt("Title", box, "LEVEL " + levelNumber + " COMPLETE", 76, Gold, TextAnchor.MiddleCenter, TC, new Vector2(0f, -50f), new Vector2(1060f, 100f), true);
        Img("Fragment", box, Color.white, TC, new Vector2(0f, -160f), new Vector2(110f, 110f), Gs("ChronoFragment.png"));
        ui.levelCompleteBody = Txt("Body", box, "", 34, Color.white, TextAnchor.UpperCenter, TC, new Vector2(0f, -290f), new Vector2(1000f, 250f));
        var again = Btn("Play Again Button", box, "PLAY AGAIN", NavyLight, BC, new Vector2(-350f, 45f), new Vector2(320f, 90f), 36);
        UnityEventTools.AddPersistentListener(again.onClick, ui.OnPlayAgainButton);
        var menu2 = Btn("Main Menu Button", box, "MAIN MENU", NavyLight, BC, new Vector2(0f, 45f), new Vector2(320f, 90f), 36);
        UnityEventTools.AddPersistentListener(menu2.onClick, ui.OnMainMenuButton);
        var nextBtn = Btn("Next Level Button", box, "NEXT LEVEL", RedBtn, BC, new Vector2(350f, 45f), new Vector2(320f, 90f), 36);
        UnityEventTools.AddPersistentListener(nextBtn.onClick, ui.OnNextLevelButton);
        ui.nextLevelButton = nextBtn.gameObject;

        // ---- NPC dialogue box ----
        BuildDialogueUI(canvas);

        // ---- inventory + pause ----
        var inv = BuildInventory(canvas);
        var pause = BuildPause(canvas, inv);
        inv.pauseMenu = pause;
    }

    // NPC conversation box at the bottom of the screen: portrait, name, typed text
    static void BuildDialogueUI(Transform canvas)
    {
        var d = canvas.gameObject.AddComponent<DialogueUI>();
        // at the TOP of the screen, so the NPC and the player stay visible while they talk
        var inner = Framed("Dialogue Panel", canvas, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(1560f, 270f), Gold, Navy, 5f);
        d.panel = inner.transform.parent.gameObject;
        var pf = Img("Portrait Frame", inner.transform, Gold, new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(220f, 220f));
        StretchImg("Inner", pf.transform, new Color(0.09f, 0.12f, 0.3f), 4f);
        d.portrait = Img("Portrait", pf.transform, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(190f, 205f), Gs("Glow.png"));
        d.speakerText = Txt("Speaker", inner.transform, "TIME KEEPER", 40, Gold, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(272f, -22f), new Vector2(900f, 56f), true);
        d.bodyText = Txt("Text", inner.transform, "", 34, Color.white, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(272f, -86f), new Vector2(1240f, 150f));
        d.continueText = Txt("Continue", inner.transform, "SPACE  >", 26, Color.white, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-26f, 16f), new Vector2(400f, 40f));
    }

    // The Time Keeper: a ghost of the boy from the present (Player sheet = the boy in his modern clothes)
    static void BuildTimeKeeper(Transform parent)
    {
        var idle = SpriteNamed(Chars + "Player/Player.png", "Player_Right_00");
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Chars + "Player/Player.controller");
        Rect b = OpaqueBounds(idle);
        float scale = 1.9f / b.height;
        var root = Obj("Time Keeper (NPC)", parent, new Vector3(LevelLayout.NpcX, 0.25f, 0f));
        var glow = MakeSprite("Glow", root.transform, Gs("Glow.png"), new Vector3(0f, 1.0f, 0f), 2.6f, OrderEnemy - 2);
        glow.color = new Color(0.55f, 0.95f, 1f, 0.3f);
        var visual = Obj("Visual", root.transform, new Vector3(-b.center.x * scale, -b.yMin * scale, 0f));
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = idle;
        sr.sortingOrder = OrderEnemy - 1;
        sr.color = new Color(0.6f, 0.88f, 1f, 0.85f);        // ghostly blue
        var anim = visual.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.updateMode = AnimatorUpdateMode.UnscaledTime;
        var npc = root.AddComponent<NPCDialogue>();
        npc.npcName = "Time Keeper";
        npc.npcPortrait = SpriteNamed(Chars + "Player/Player.png", "Player_Down_00");
        npc.playerPortrait = SpriteNamed(BoyPath + "Pharaohs_Outfit.png", "Boy_Pharaohs_Down_00");
        npc.anim = anim;
        npc.visual = visual.transform;
        npc.glow = glow;
        npc.lines = new[]
        {
            "Easy there, traveler... You are not dreaming. Well - not exactly.",
            "I am the Time Keeper. That strange game you started in your room has pulled you inside it.",
            "BOY: Inside the game?! How do I get out of here?",
            "To escape this game, you must pass through SIX levels: Ancient Egypt, the Wild West, the Roman Empire, the Samurai Era, the Cyberpunk Future and the Viking Era.",
            "In every level a powerful guardian protects one fragment of the Chrono Device. Defeat the guardian and collect its fragment.",
            "Bring all SIX fragments back to the Chrono Device. When it is whole again, it will open a portal home - and you will get your life back.",
            "Your first fragment is here in Egypt, guarded by the Cursed Pharaoh at his temple. Head east... and beware: something in the sand is already awake.",
            "BOY: Six levels, six fragments... OK. Let's go home!"
        };
    }

    static PauseMenu BuildPause(Transform canvas, InventoryUI inv)
    {
        Transform box;
        var panel = Panel("Pause Panel", canvas, out box, new Vector2(820f, 820f));
        var pm = canvas.gameObject.AddComponent<PauseMenu>();
        pm.pausePanel = panel;
        pm.inventory = inv;
        Vector2 TC = new Vector2(0.5f, 1f);
        Txt("Title", box, "PAUSED", 80, Gold, TextAnchor.MiddleCenter, TC, new Vector2(0f, -50f), new Vector2(760f, 100f), true);
        var resume = Btn("Resume Button", box, "RESUME", RedBtn, TC, new Vector2(0f, -180f), new Vector2(480f, 86f));
        UnityEventTools.AddPersistentListener(resume.onClick, pm.Resume);
        Txt("Volume Label", box, "VOLUME", 34, Color.white, TextAnchor.MiddleCenter, TC, new Vector2(0f, -290f), new Vector2(480f, 50f));
        var res = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
        };
        var slider = DefaultControls.CreateSlider(res);
        slider.name = "Volume Slider";
        slider.transform.SetParent(box, false);
        var srt = (RectTransform)slider.transform;
        srt.anchorMin = srt.anchorMax = srt.pivot = TC;
        srt.anchoredPosition = new Vector2(0f, -350f);
        srt.sizeDelta = new Vector2(480f, 40f);
        pm.volumeSlider = slider.GetComponent<Slider>();
        pm.volumeSlider.value = 1f;
        var restart = Btn("Restart Button", box, "RESTART LEVEL", NavyLight, TC, new Vector2(0f, -430f), new Vector2(480f, 86f));
        UnityEventTools.AddPersistentListener(restart.onClick, pm.RestartLevel);
        var exit = Btn("Main Menu Button", box, "EXIT TO MAIN MENU", NavyLight, TC, new Vector2(0f, -540f), new Vector2(480f, 86f), 36);
        UnityEventTools.AddPersistentListener(exit.onClick, pm.ExitToMainMenu);
        Txt("Controls", box, "Move: Arrows / A D    Jump: Space / W\nSword: X / J    Dodge: Shift / K\nInventory: I    Pause: Esc / P", 26,
            new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(760f, 120f));
        return pm;
    }

    // Inventory screen, laid out like the team's "ChronoShift Egyptian Fragment Inventory" design
    static InventoryUI BuildInventory(Transform canvas)
    {
        var dim = StretchImg("Inventory Panel", canvas, new Color(0f, 0f, 0f, 0.55f));
        var inv = canvas.gameObject.AddComponent<InventoryUI>();
        inv.panel = dim.gameObject;
        inv.fragmentSprite = Gs("ChronoFragment.png");
        Vector2 TL = new Vector2(0f, 1f), TR = new Vector2(1f, 1f), TC = new Vector2(0.5f, 1f), C = new Vector2(0.5f, 0.5f);

        var main = Framed("Window", dim.transform, C, Vector2.zero, new Vector2(1560f, 920f), Gold, Navy, 6f).transform;
        Txt("Subtitle", main, "⧗ — CHRONOSHIFT — ⧗", 34, Color.white, TextAnchor.MiddleCenter, TC, new Vector2(0f, -18f), new Vector2(800f, 44f));
        Txt("Title", main, "INVENTORY", 92, Gold, TextAnchor.MiddleCenter, TC, new Vector2(0f, -58f), new Vector2(900f, 110f), true);
        var close = Btn("Close Button", main, "X", RedBtn, TR, new Vector2(-30f, -30f), new Vector2(90f, 90f), 54);
        UnityEventTools.AddPersistentListener(close.onClick, inv.Close);

        // PLAYER panel
        var player = Framed("Player Panel", main, TL, new Vector2(40f, -190f), new Vector2(470f, 620f), Gold, new Color(0.06f, 0.08f, 0.2f), 4f).transform;
        HeaderBar(player, "PLAYER", 470f);
        var boyFront = SpriteNamed(OutfitSheet, OutfitPrefix + "_Down_00");
        Img("Portrait", player, Color.white, TC, new Vector2(0f, -75f), new Vector2(300f, 330f), boyFront);
        InfoRow(player, "Outfit", "OUTFIT: " + OutfitLabel, SpriteNamed(OutfitSheet, OutfitPrefix + "_Right_00"), -420f);
        InfoRow(player, "Weapon", "WEAPON: SWORD", SpriteNamed(OutfitSheet, OutfitPrefix + "_Right_05"), -515f);

        // CHRONO DEVICE panel
        var device = Framed("Chrono Device Panel", main, TL, new Vector2(545f, -190f), new Vector2(975f, 340f), Gold, new Color(0.06f, 0.08f, 0.2f), 4f).transform;
        HeaderBar(device, "CHRONO DEVICE", 975f);
        for (int i = 0; i < 6; i++)
        {
            float x = 40f + i * 152f;
            var slotFrame = Img("Slot " + (i + 1), device, Gold, TL, new Vector2(x, -80f), new Vector2(136f, 136f));
            StretchImg("Inner", slotFrame.transform, new Color(0.09f, 0.12f, 0.3f), 5f);
            var icon = Img("Icon", slotFrame.transform, Color.white, C, Vector2.zero, new Vector2(100f, 100f), Gs("ChronoFragment.png"));
            var btn = slotFrame.gameObject.AddComponent<Button>();
            btn.targetGraphic = slotFrame;
            UnityEventTools.AddIntPersistentListener(btn.onClick, inv.SelectSlot, i);
            inv.slotFrames[i] = slotFrame;
            inv.slotIcons[i] = icon;
            Txt("Number", device, (i + 1).ToString(), 40, Color.white, TextAnchor.MiddleCenter, TL, new Vector2(x, -222f), new Vector2(136f, 50f));
        }
        inv.fragmentsText = Txt("Fragments", device, "FRAGMENTS: 0 / 6", 40, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(900f, 54f));

        // SELECTED ITEM panel
        var sel = Framed("Selected Item Panel", main, TL, new Vector2(545f, -555f), new Vector2(975f, 255f), Gold, new Color(0.06f, 0.08f, 0.2f), 4f).transform;
        HeaderBar(sel, "SELECTED ITEM", 975f);
        var iconFrame = Img("Item Frame", sel, Gold, TL, new Vector2(50f, -72f), new Vector2(165f, 165f));
        StretchImg("Inner", iconFrame.transform, new Color(0.09f, 0.12f, 0.3f), 5f);
        inv.selectedIcon = Img("Icon", iconFrame.transform, Color.white, C, Vector2.zero, new Vector2(120f, 120f), Gs("ChronoFragment.png"));
        inv.selectedName = Txt("Name", sel, "EGYPT FRAGMENT", 50, Gold, TextAnchor.MiddleLeft, TL, new Vector2(250f, -80f), new Vector2(700f, 70f), true);
        inv.selectedDescription = Txt("Description", sel, "A piece of the Chrono Device.", 32, Color.white, TextAnchor.UpperLeft, TL, new Vector2(255f, -155f), new Vector2(700f, 90f));

        // bottom bar
        Img("Line", main, Gold, new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(1480f, 4f));
        Txt("Keys", main, "I: Inventory        ESC: Close        ← →: Select", 34, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(50f, 28f), new Vector2(900f, 60f));
        var ret = Btn("Return Button", main, "RETURN TO GAME", RedBtn, new Vector2(1f, 0f), new Vector2(-40f, 22f), new Vector2(520f, 76f), 44);
        UnityEventTools.AddPersistentListener(ret.onClick, inv.Close);
        return inv;
    }

    static void HeaderBar(Transform parent, string title, float width)
    {
        var bar = Img("Header", parent, Gold, new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(width - 8f + 8f, 62f));
        StretchImg("Inner", bar.transform, NavyLight, 3f);
        Txt("Title", bar.transform, title, 42, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(width - 40f, 60f));
    }

    static void InfoRow(Transform parent, string name, string text, Sprite icon, float y)
    {
        var row = Framed(name, parent, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(410f, 80f), Gold, NavyLight, 3f).transform;
        Img("Icon", row, Color.white, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(64f, 70f), icon);
        Txt("Text", row, text, 32, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(90f, 0f), new Vector2(320f, 70f));
    }

    // ====================================================================== LEVEL TEMPLATES (2-6) for the team
    struct EraInfo
    {
        public string era, folder, story; public Color sky, ground;
        public EraInfo(string era, string folder, Color sky, Color ground, string story) { this.era = era; this.folder = folder; this.sky = sky; this.ground = ground; this.story = story; }
    }

    // GDD order: Egypt, Wild West, Roman Empire, Samurai, Vikings, Cyberpunk (GameProgress.EraNames)
    static readonly EraInfo[] Eras =
    {
        new EraInfo("ANCIENT EGYPT", "Level1_AncientEgypt", Color.cyan, Color.yellow, ""),
        new EraInfo("WILD WEST", "Level2_WildWest", new Color(0.95f, 0.72f, 0.45f), new Color(0.55f, 0.36f, 0.2f),
            "Enemies: Outlaw Cowboy (pistol from range) and Desert Snake (bites on contact).\nTraps: wooden platforms, bear traps, dynamite, spiked log.\nBoss: the Corrupt Sheriff on his horse - holds the 2nd fragment."),
        new EraInfo("ROMAN EMPIRE", "Level3_RomanEmpire", new Color(0.62f, 0.78f, 0.95f), new Color(0.6f, 0.58f, 0.55f),
            "Enemies: Roman Legionary (sword) and Roman Spearman (longer reach).\nTraps: stone platforms, arena spikes, iron saw, crusher, spear launcher.\nBoss: the Arena Champion in the Colosseum - holds the 3rd fragment."),
        new EraInfo("SAMURAI ERA", "Level4_Samurai", new Color(0.95f, 0.75f, 0.8f), new Color(0.35f, 0.45f, 0.25f),
            "Enemies: Rogue Samurai (katana) and Ninja Scout (throws shurikens).\nTraps: narrow wooden blocks, bamboo spikes, shuriken saw, crusher, arrow launcher.\nBoss: the Shadow Samurai in the castle courtyard - holds the 4th fragment."),
        new EraInfo("CYBERPUNK FUTURE", "Level5_Cyberpunk", new Color(0.12f, 0.08f, 0.22f), new Color(0.25f, 0.25f, 0.32f),
            "Enemies: Cyberpunk Soldier (electric baton) and Security Drone (energy shots).\nTraps: metal platforms, electric spikes, neon saw, hydraulic crusher, laser emitter.\nBoss: the Rogue Cyber Commander in the laboratory - holds the 5th fragment."),
        new EraInfo("VIKING ERA", "Level6_Vikings", new Color(0.78f, 0.86f, 0.95f), new Color(0.88f, 0.92f, 0.96f),
            "Enemies: Viking Warrior (axe) and Viking Wolf (bites).\nTraps: snowy platforms, wooden spikes, swinging axes, falling rocks.\nBoss: the Viking Warlord in his fortress - holds the 6th and final fragment.\nAfter this level: the final cutscene (the boy restores the Chrono Device and wakes up)."),
    };

    // creates Level2..Level6 ONLY if the scene does not exist yet (never overwrites a teammate's work)
    public static int CreateMissingLevelScenes()
    {
        if (playerPrefab == null) playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "Player.prefab");
        int made = 0;
        for (int n = 2; n <= 6; n++)
        {
            CreateLevelFolder(n);
            if (File.Exists(SceneDir + "Level" + n + ".unity")) continue;
            BuildLevelTemplate(n);
            made++;
        }
        AssetDatabase.Refresh();
        return made;
    }

    // Assets/Levels/LevelN_Era/{Scripts,Art,Prefabs,Audio} + README: each teammate keeps their files in their own folder
    static void CreateLevelFolder(int n)
    {
        var e = Eras[n - 1];
        string root = "Assets/Levels/" + e.folder;
        foreach (string sub in new[] { "Scripts", "Art", "Prefabs", "Audio" })
        {
            Directory.CreateDirectory(root + "/" + sub);
            string keep = root + "/" + sub + "/.gitkeep";
            if (!File.Exists(keep)) File.WriteAllText(keep, "");
        }
        string readme = root + "/README.md";
        if (!File.Exists(readme))
        {
            File.WriteAllText(readme,
                "# Level " + n + " - " + e.era + "\n\n" +
                "Scene: `Assets/Scenes/Level" + n + ".unity` (fragment index " + (n - 1) + ").\n\n" +
                "## From the GDD\n\n" + e.story.Replace("\n", "\n\n") + "\n\n" +
                "## Rules\n\n" +
                "- Put ALL your new files in this folder (Scripts, Art, Prefabs, Audio). Do not edit other levels' folders.\n" +
                "- Your scene is `Level" + n + "`. Only you edit it.\n" +
                "- Reuse the shared scripts in `Assets/Scripts` (PlayerController, EnemyController, EnemyHealth, Hazard, LevelManager, ...).\n" +
                "  If you need to CHANGE a shared script, tell the group first.\n" +
                "- Your boss script must implement `IBoss` (Activate, ResetBoss) and call `FindObjectOfType<LevelManager>().BossDefeated()` when it dies.\n" +
                "  Then drag the boss into LevelManager > Boss. The fragment and portal are already set up.\n" +
                "- Never run `ChronoShift > Level 1 owner > Rebuild ...` (it rebuilds Level 1 and the menus).\n");
        }
    }

    // a small playable template: ground, player, camera, UI, fragment + portal at the end
    static void BuildLevelTemplate(int n)
    {
        var e = Eras[n - 1];
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        const float length = 60f;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = e.sky;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(3f, 3.4f, -10f);
        var follow = camGo.AddComponent<CameraFollow>();
        follow.minX = -6f + 8.9f; follow.maxX = length - 8.9f;
        follow.minY = 3.4f; follow.maxY = 5.5f;

        var level = new GameObject("Level " + n + " - " + e.era + " (TEMPLATE - replace with your level)").transform;
        var ground = Obj("Ground (placeholder)", level, new Vector3(length * 0.5f - 3f, 0f, 0f));
        ground.layer = groundLayer;
        var box = ground.AddComponent<BoxCollider2D>();
        box.size = new Vector2(length + 6f, 8f);
        box.offset = new Vector2(0f, -4f);
        box.sharedMaterial = noFriction;
        var gsr = MakeSprite("Ground Sprite", ground.transform, Gs("Pixel.png"), new Vector3(0f, -4f, 0f), 1f, 30);
        gsr.transform.localScale = new Vector3(length + 6f, 8f, 1f);
        gsr.color = e.ground;
        AddWall(level, "Left Boundary", -6f, true);
        AddWall(level, "Right Boundary", length, true);
        var drop = Obj("DeadlyDrop", level, new Vector3(length * 0.5f, -4f, 0f));
        var dbox = drop.AddComponent<BoxCollider2D>();
        dbox.isTrigger = true; dbox.size = new Vector2(length + 40f, 1f);
        drop.AddComponent<DeadlyDrop>();

        var area = Obj("Boss Area (add your boss here)", level, Vector3.zero).transform;
        var fragment = BuildFragment(area);
        fragment.fragmentIndex = n - 1;
        fragment.transform.position = new Vector3(length - 10f, 0f, 0f);
        var portal = BuildPortal(area);
        portal.transform.position = new Vector3(length - 4f, 0f, 0f);

        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.transform.position = new Vector3(0f, 0.05f, 0f);
        follow.Target = player.transform;

        var managers = new GameObject("Managers").transform;
        var lm = Obj("LevelManager", managers, Vector3.zero).AddComponent<LevelManager>();
        lm.fragmentIndex = n - 1;
        lm.nextScene = n < 6 ? "Level" + (n + 1) : "";
        lm.levelTitle = "LEVEL " + n + "  -  " + e.era;
        lm.levelStory = "TEMPLATE SCENE - this level is being built by the team.\n\n" + e.story +
                        "\n\nFor now: walk right, take the fragment and enter the portal.";
        lm.bossIntroMessage = "THE GUARDIAN AWAKENS!";
        lm.fragmentHintMessage = "The guardian is defeated! Grab the Chrono Device fragment!";
        lm.fragment = fragment;
        lm.portal = portal;
        lm.cameraFollow = follow;
        var am = Obj("AudioManager", managers, Vector3.zero).AddComponent<AudioManager>();
        am.swordSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sword_Slice.mp3");
        var fx = Obj("Effects", managers, Vector3.zero).AddComponent<Effects>();
        fx.puffSprite = Gs("Glow.png");
        fx.slashSprite = Gs("SwordSlash.png");

        BuildLevelUI(player.GetComponent<PlayerStats>(), n);
        EditorSceneManager.SaveScene(scene, SceneDir + "Level" + n + ".unity");
        Debug.Log("ChronoShift: template Level" + n + " created");
    }

    // ====================================================================== MAIN MENU
    static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.05f, 0.2f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        ConfigureAudio(new GameObject("AudioManager").AddComponent<AudioManager>());

        var canvas = MakeCanvas("Canvas (Main Menu)");
        var mm = canvas.gameObject.AddComponent<MainMenu>();
        Vector2 C = new Vector2(0.5f, 0.5f), TC = new Vector2(0.5f, 1f), BC = new Vector2(0.5f, 0f);

        var bg = StretchImg("Background", canvas, Color.white);
        bg.sprite = FirstSprite(Art + "Timeline/Pharaohs/Background/Pharaohs_Background.png");
        bg.preserveAspect = false;

        var menu = Stretch("Menu Panel", canvas);
        Txt("Title", menu, "CHRONOSHIFT", 150, Gold, TextAnchor.MiddleCenter, TC, new Vector2(0f, -90f), new Vector2(1500f, 180f), true);
        Txt("Subtitle", menu, "Six timelines.  One Chrono Device.  One way home.", 40, Color.white, TextAnchor.MiddleCenter, TC, new Vector2(0f, -270f), new Vector2(1400f, 60f), true);
        Img("Boy", menu, Color.white, new Vector2(0f, 0f), new Vector2(170f, 60f), new Vector2(330f, 420f), SpriteNamed(BoyPath + "Pharaohs_Outfit.png", "Boy_Pharaohs_Right_00"));
        var play = Btn("Play Button", menu, "PLAY", RedBtn, C, new Vector2(0f, 0f), new Vector2(520f, 100f), 52);
        UnityEventTools.AddPersistentListener(play.onClick, mm.Play);
        var intro = Btn("Intro Button", menu, "WATCH INTRO", NavyLight, C, new Vector2(0f, -115f), new Vector2(520f, 80f), 36);
        UnityEventTools.AddPersistentListener(intro.onClick, mm.WatchIntro);
        var reset = Btn("Reset Button", menu, "RESET PROGRESS", NavyLight, C, new Vector2(0f, -210f), new Vector2(520f, 80f), 36);
        UnityEventTools.AddPersistentListener(reset.onClick, mm.ResetProgress);
        var quit = Btn("Quit Button", menu, "QUIT", NavyLight, C, new Vector2(0f, -305f), new Vector2(520f, 80f), 36);
        UnityEventTools.AddPersistentListener(quit.onClick, mm.Quit);
        mm.progressText = Txt("Progress", menu, "Chrono Device fragments: 0 / 6", 34, Gold, TextAnchor.MiddleCenter, BC, new Vector2(0f, 40f), new Vector2(900f, 50f), true);

        // level select: 1..6 (handy for the team to test their own level)
        Txt("Levels Label", menu, "LEVELS", 28, Color.white, TextAnchor.MiddleRight, C, new Vector2(-420f, 112f), new Vector2(200f, 50f), true);
        for (int i = 0; i < 6; i++)
        {
            var lb = Btn("Level " + (i + 1) + " Button", menu, (i + 1).ToString(), i == 0 ? RedBtn : NavyLight, C, new Vector2(-262f + i * 105f, 112f), new Vector2(88f, 64f), 34);
            UnityEventTools.AddIntPersistentListener(lb.onClick, mm.LoadLevel, i + 1);
        }

        EditorSceneManager.SaveScene(scene, SceneDir + "MainMenu.unity");
    }

    // music + real sound effects from the team's sound pack (Assets/Audio)
    static void ConfigureAudio(AudioManager am)
    {
        am.music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Egypt_Music.mp3");
        am.swordSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Sword_Slice.mp3");
        am.mummySound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Mummy.mp3");
        am.musicVolume = 0.6f;
    }

    // ====================================================================== INTRO (opening cut-scene)
    static void BuildIntro()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        // video player draws the cut-scene on the whole screen
        var vp = camGo.AddComponent<UnityEngine.Video.VideoPlayer>();
        vp.playOnAwake = false;
        vp.renderMode = UnityEngine.Video.VideoRenderMode.CameraNearPlane;
        vp.targetCamera = cam;
        vp.aspectRatio = UnityEngine.Video.VideoAspectRatio.FitInside;
        var vas = camGo.AddComponent<AudioSource>();
        vp.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.AudioSource;
        vp.SetTargetAudioSource(0, vas);

        var canvas = MakeCanvas("Canvas (Intro)");
        var ic = canvas.gameObject.AddComponent<IntroCutscene>();
        ic.player = vp;
        ic.video = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>("Assets/Video/Intro.mp4");
        var panel = StretchImg("Text Version", canvas, Color.black);
        ic.textPanel = panel.gameObject;
        ic.storyText = Txt("Story", panel.transform, "", 56, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 400f));
        Txt("Skip", canvas, "Press any key to skip", 28, new Color(1f, 1f, 1f, 0.6f), TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(600f, 50f));
        Debug.Log("ChronoShift: intro video " + (ic.video != null ? "found" : "not found (text version)"));

        EditorSceneManager.SaveScene(scene, SceneDir + "Intro.unity");
    }
}
