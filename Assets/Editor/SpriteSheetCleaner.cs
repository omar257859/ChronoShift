using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// The character sheets were cut on a fixed grid, and some drawings spill over their cell borders.
// So a frame can contain small pieces of the NEIGHBOUR frame (a sword tip, a shoe...).
// This tool shrinks every frame's rectangle to the character itself:
//   - it finds the bands of rows / columns that contain pixels,
//   - keeps the biggest band (the character) and drops small separate pieces,
//   - keeps the frame's name, ID and pivot point, so all animations keep working.
// Menu: ChronoShift > Team > Clean Sprite Sheets (also run automatically by the builder).
public static class SpriteSheetCleaner
{
    public static readonly string[] Sheets =
    {
        "Assets/ChronoShiftArt/Characters/Player/Player.png",
        "Assets/ChronoShiftArt/Characters/Mummy/Mummy.png",
        "Assets/ChronoShiftArt/Characters/DesertScorpion/DesertScorpion.png",
        "Assets/ChronoShiftArt/Characters/CursedPharaoh/CursedPharaoh.png",
        "Assets/ChronoShiftArt/Timeline/Pharaohs/Outfit/Pharaohs_Outfit.png",
        // Level 5 - Cyberpunk
        "Assets/Levels/Level5_Cyberpunk/Art/Outfit/Cyberpunk_Outfit.png",
        "Assets/Levels/Level5_Cyberpunk/Art/Characters/CyberpunkSoldier/CyberpunkSoldier.png",
        "Assets/Levels/Level5_Cyberpunk/Art/Characters/SecurityDrone/SecurityDrone.png",
        "Assets/Levels/Level5_Cyberpunk/Art/Characters/RogueCyberCommander/RogueCyberCommander.png",
    };

    const int AlphaMin = 40;      // a pixel counts if it is at least this opaque
    const int MinPixels = 2;      // a row/column counts if it has at least this many pixels
    const int MaxGap = 6;         // empty rows/columns that still belong to the same piece
    const int Pad = 2;            // keep a small border

    [MenuItem("ChronoShift/Team/Clean Sprite Sheets (remove stray pieces)", false, 22)]
    public static void CleanAllMenu()
    {
        int n = CleanAll();
        EditorUtility.DisplayDialog("ChronoShift", n + " frames were trimmed.", "OK");
    }

    // Fixes floating / sinking characters WITHOUT rebuilding any scene:
    // 1) pivot of every frame on the feet, 2) every character prefab's "Visual" child at y = -0.1
    // (feet 0.1 into the sand). Scenes use these prefabs, so they update by themselves.
    [MenuItem("ChronoShift/Team/Fix Character Feet (no scene rebuild)", false, 23)]
    public static void FixFeetMenu()
    {
        int frames = CleanAll();
        int prefabs = FixPrefabFeet();
        // the Time Keeper NPC lives in the Level1 scene (not a prefab)
        foreach (NPCDialogue npc in Object.FindObjectsOfType<NPCDialogue>())
        {
            Transform v = npc.transform.Find("Visual");
            if (v == null) continue;
            Undo.RecordObject(v, "Fix NPC feet");
            v.localPosition = new Vector3(v.localPosition.x, -0.1f, 0f);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(npc.gameObject.scene);
        }
        EditorUtility.DisplayDialog("ChronoShift", frames + " frames re-aligned, " + prefabs + " prefabs fixed.\nSave your scene (Ctrl+S).", "OK");
    }

    public static readonly string[] CharacterPrefabs =
    {
        "Assets/Prefabs/Player.prefab", "Assets/Prefabs/Mummy.prefab", "Assets/Prefabs/CursedMummy.prefab",
        "Assets/Prefabs/DesertScorpion.prefab", "Assets/Prefabs/CursedPharaoh.prefab",
        "Assets/Levels/Level5_Cyberpunk/Prefabs/CyberpunkSoldier.prefab", "Assets/Levels/Level5_Cyberpunk/Prefabs/RogueCyberCommander.prefab",
    };

    public static int FixPrefabFeet()
    {
        int n = 0;
        foreach (string path in CharacterPrefabs)
        {
            if (!File.Exists(path)) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform v = root.transform.Find("Visual");
            if (v != null && Mathf.Abs(v.localPosition.y + 0.1f) > 0.001f)
            {
                v.localPosition = new Vector3(v.localPosition.x, -0.1f, 0f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                n++;
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
        return n;
    }

    public static int CleanAll()
    {
        int total = 0;
        foreach (string path in Sheets)
            if (File.Exists(path)) total += Clean(path);
        Debug.Log("ChronoShift: sprite sheets cleaned, " + total + " frames trimmed");
        return total;
    }

    public static int Clean(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || importer.spriteImportMode != SpriteImportMode.Multiple) return 0;

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(tex, File.ReadAllBytes(path));
        Color32[] px = tex.GetPixels32();
        int texW = tex.width, texH = tex.height;
        Object.DestroyImmediate(tex);

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();
        SpriteRect[] rects = dp.GetSpriteRects();

        int changed = 0;
        foreach (SpriteRect sr in rects)
        {
            RectInt r = new RectInt(Mathf.RoundToInt(sr.rect.x), Mathf.RoundToInt(sr.rect.y),
                                    Mathf.RoundToInt(sr.rect.width), Mathf.RoundToInt(sr.rect.height));
            r.x = Mathf.Clamp(r.x, 0, texW - 1); r.y = Mathf.Clamp(r.y, 0, texH - 1);
            r.width = Mathf.Min(r.width, texW - r.x); r.height = Mathf.Min(r.height, texH - r.y);

            // 1) rows: keep the biggest vertical piece
            int[] rows = new int[r.height];
            for (int y = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++)
                    if (px[(r.y + y) * texW + r.x + x].a >= AlphaMin) rows[y]++;
            Vector2Int ry = BiggestBand(rows);
            if (ry.x < 0) continue;

            // 2) columns, only inside those rows: keep the biggest horizontal piece
            int[] cols = new int[r.width];
            for (int y = ry.x; y <= ry.y; y++)
                for (int x = 0; x < r.width; x++)
                    if (px[(r.y + y) * texW + r.x + x].a >= AlphaMin) cols[x]++;
            Vector2Int cx = BiggestBand(cols);
            if (cx.x < 0) continue;

            int nx = Mathf.Max(0, cx.x - Pad), ny = Mathf.Max(0, ry.x - Pad);
            int nw = Mathf.Min(r.width, cx.y + 1 + Pad) - nx;
            int nh = Mathf.Min(r.height, ry.y + 1 + Pad) - ny;
            Rect newRect = new Rect(r.x + nx, r.y + ny, nw, nh);

            // pivot: x stays on the same texture pixel (no sideways jitter between frames),
            // y goes to the lowest drawn row = the FEET. The AI sheets put the feet at a
            // different height in every frame; with the pivot on the feet, every frame
            // (idle, walk, attack, hurt) stands exactly on the ground.
            Vector2 pivotPixel = sr.rect.position + Vector2.Scale(sr.pivot, sr.rect.size);
            Vector2 newPivot = new Vector2((pivotPixel.x - newRect.x) / newRect.width,
                                           (r.y + ry.x - newRect.y) / newRect.height);

            bool sameRect = Mathf.Approximately(newRect.x, sr.rect.x) && Mathf.Approximately(newRect.y, sr.rect.y)
                            && Mathf.Approximately(newRect.width, sr.rect.width) && Mathf.Approximately(newRect.height, sr.rect.height);
            if (sameRect && Vector2.Distance(newPivot, sr.pivot) < 0.001f) continue;   // already clean

            sr.pivot = newPivot;
            sr.alignment = SpriteAlignment.Custom;
            sr.rect = newRect;
            changed++;
        }

        if (changed > 0)
        {
            dp.SetSpriteRects(rects);
            dp.Apply();
            importer.SaveAndReimport();
        }
        return changed;
    }

    // groups the non-empty entries into bands (small gaps allowed) and returns the band with the most pixels
    static Vector2Int BiggestBand(int[] counts)
    {
        Vector2Int best = new Vector2Int(-1, -1);
        int bestSum = 0;
        int start = -1, end = -1, sum = 0, gap = 0;
        for (int i = 0; i <= counts.Length; i++)
        {
            bool filled = i < counts.Length && counts[i] >= MinPixels;
            if (filled)
            {
                if (start < 0) { start = i; sum = 0; }
                end = i; sum += counts[i]; gap = 0;
            }
            else if (start >= 0)
            {
                gap++;
                if (gap > MaxGap || i == counts.Length)
                {
                    if (sum > bestSum) { bestSum = sum; best = new Vector2Int(start, end); }
                    start = -1; gap = 0;
                }
            }
        }
        return best;
    }
}
