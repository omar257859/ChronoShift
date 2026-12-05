using UnityEngine;

// Keeps track of the six Chrono Device fragments.
// GDD 4.1.6: fragments are unique (0/6 -> 6/6), never spent and never duplicated.
// GDD 4.1.3: "fragments from completed levels remain collected" -> saved with PlayerPrefs.
public static class GameProgress
{
    public const int TotalFragments = 6;

    // Index 0 = Ancient Egypt (Level 1), 1 = Wild West, 2 = Roman Empire, 3 = Samurai, 4 = Cyberpunk, 5 = Vikings (final)
    public static readonly string[] EraNames = { "EGYPT", "WILD WEST", "ROMAN EMPIRE", "SAMURAI ERA", "CYBERPUNK", "VIKING ERA" };
    public static readonly string[] BossNames = { "Cursed Pharaoh", "Corrupt Sheriff", "Arena Champion", "Shadow Samurai", "Rogue Cyber Commander", "Viking Warlord" };

    static string Key(int index)
    {
        return "ChronoShift_Fragment_" + index;
    }

    public static bool HasFragment(int index)
    {
        return PlayerPrefs.GetInt(Key(index), 0) == 1;
    }

    // Returns true only the first time the fragment is collected (no duplicates)
    public static bool CollectFragment(int index)
    {
        if (HasFragment(index))
            return false;

        PlayerPrefs.SetInt(Key(index), 1);
        PlayerPrefs.Save();
        return true;
    }

    public static int FragmentCount()
    {
        int count = 0;
        for (int i = 0; i < TotalFragments; i++)
        {
            if (HasFragment(i))
                count++;
        }
        return count;
    }

    public static void ResetProgress()
    {
        for (int i = 0; i < TotalFragments; i++)
            PlayerPrefs.DeleteKey(Key(i));
        PlayerPrefs.Save();
    }
}
