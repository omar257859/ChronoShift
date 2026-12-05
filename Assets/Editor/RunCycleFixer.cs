using System.IO;
using UnityEditor;
using UnityEngine;

// The boy's outfit sheets have only 2 run poses (RunA, RunB) and in both the SAME leg is in front,
// so the supplied Run clips look like "walking on one leg".
// This tool rewrites Run_Right / Run_Left as a 4-step stride that alternates the legs:
//   1. RunA (one leg forward)            2. Idle (legs passing)
//   3. RunA of the OTHER direction,      4. Idle (legs passing)
//      mirrored (flipX) -> now the other leg is in front
// The clips keep their files and GUIDs, so the Animator Controllers do not change.
// Menu: ChronoShift > Team > Fix Run Cycles (also run automatically by the builders).
public static class RunCycleFixer
{
    // folder of the outfit (with Run_Right.anim / Run_Left.anim) + sprite sheet + sprite name prefix
    public static readonly string[][] Outfits =
    {
        new[] { "Assets/ChronoShiftArt/Timeline/Pharaohs/Outfit/", "Pharaohs_Outfit.png", "Boy_Pharaohs" },
        new[] { "Assets/Levels/Level5_Cyberpunk/Art/Outfit/", "Cyberpunk_Outfit.png", "Boy_Cyberpunk" },
    };

    const float StepTime = 0.1f;     // 4 steps = one full stride in 0.4 s

    [MenuItem("ChronoShift/Team/Fix Run Cycles (alternate legs)", false, 24)]
    public static void FixAllMenu()
    {
        int n = FixAll();
        EditorUtility.DisplayDialog("ChronoShift", n + " run clips rewritten.", "OK");
    }

    public static int FixAll()
    {
        int n = 0;
        foreach (string[] o in Outfits)
        {
            if (!File.Exists(o[0] + o[1])) continue;
            n += Fix(o[0] + "Run_Right.anim", o[0] + o[1], o[2], "Right", "Left") ? 1 : 0;
            n += Fix(o[0] + "Run_Left.anim", o[0] + o[1], o[2], "Left", "Right") ? 1 : 0;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("ChronoShift: run cycles fixed, " + n + " clips");
        return n;
    }

    static Sprite Find(string sheet, string name)
    {
        foreach (Object a in AssetDatabase.LoadAllAssetsAtPath(sheet))
            if (a is Sprite s && s.name == name) return s;
        return null;
    }

    // dir = the clip's direction; other = the opposite row used mirrored
    // The supplied Left clips already show the left row with flipX = 0, the Right clips the right row with flipX = 0.
    static bool Fix(string clipPath, string sheet, string prefix, string dir, string other)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        Sprite runA = Find(sheet, prefix + "_" + dir + "_01");
        Sprite idle = Find(sheet, prefix + "_" + dir + "_00");
        Sprite mirrored = Find(sheet, prefix + "_" + other + "_01");
        if (clip == null || runA == null || idle == null || mirrored == null) return false;

        clip.ClearCurves();
        var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new[]
        {
            new ObjectReferenceKeyframe { time = 0f, value = runA },
            new ObjectReferenceKeyframe { time = StepTime, value = idle },
            new ObjectReferenceKeyframe { time = StepTime * 2f, value = mirrored },
            new ObjectReferenceKeyframe { time = StepTime * 3f, value = idle },
            new ObjectReferenceKeyframe { time = StepTime * 4f, value = runA },
        };
        AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keys);

        // flipX: only the borrowed frame of the other direction is mirrored (stepped, no blending)
        var flip = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(StepTime * 2f, 1f), new Keyframe(StepTime * 3f, 0f), new Keyframe(StepTime * 4f, 0f));
        for (int i = 0; i < flip.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(flip, i, AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyRightTangentMode(flip, i, AnimationUtility.TangentMode.Constant);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(SpriteRenderer), "m_FlipX"), flip);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.stopTime = StepTime * 4f;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        clip.frameRate = 10f;
        EditorUtility.SetDirty(clip);
        return true;
    }
}
