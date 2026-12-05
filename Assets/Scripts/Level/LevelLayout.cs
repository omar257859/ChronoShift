using UnityEngine;

// All the positions of Level 1 in one place (units = Unity world units, ground surface = y 0).
// The editor tool (ChronoShift > Build Level 1) places the objects from these numbers,
// and the AutoTest uses the same numbers to check that every jump is possible.
//
//  x:  -6 ........ 19 | pit | 22 ....... 41 |  pit + 3 platforms  | 53 ........... 88 | pit | 91 ....... 110 | cracked pit | 117 ......... 146
//      start, scorpion     spikes, mummy        (jump section)      scorpion, darts, saw    crusher, spikes, mummy             checkpoint, BOSS ARENA, portal
public static class LevelLayout
{
    public struct Segment { public float left, right; public Segment(float l, float r) { left = l; right = r; } }
    public struct PlatformInfo
    {
        public float x, top; public string type; public bool cracked;
        public PlatformInfo(float x, float top, string type, bool cracked) { this.x = x; this.top = top; this.type = type; this.cracked = cracked; }
    }

    public const float GroundY = 0f;
    public const float DeathY = -4f;
    public static readonly Vector2 PlayerStart = new Vector2(0f, 0.05f);

    // solid ground pieces (the spaces between them are pits)
    public static readonly Segment[] Ground =
    {
        new Segment(-6f, 19f),
        new Segment(22f, 41f),
        new Segment(53f, 88f),
        new Segment(91f, 110f),
        new Segment(117f, 147f),
    };

    // floating platforms (x = centre, top = height of the walkable surface)
    public static readonly PlatformInfo[] Platforms =
    {
        new PlatformInfo(44.3f, 1.4f, "Jump_Short", false),
        new PlatformInfo(47.9f, 2.6f, "Jump_Medium", false),
        new PlatformInfo(51.4f, 1.4f, "Jump_Short", false),
        new PlatformInfo(112.3f, 1.0f, "Jump_Cracked", true),
        new PlatformInfo(115.1f, 1.4f, "Jump_Cracked", true),
    };

    // enemies: x position and patrol limits
    public static readonly Vector3 Scorpion1 = new Vector3(14f, 10f, 18f);   // (x, patrolLeft, patrolRight)
    public static readonly Vector3 Mummy1 = new Vector3(36f, 32f, 39.5f);
    public static readonly Vector3 Scorpion2 = new Vector3(61f, 57f, 65f);
    public static readonly Vector3 Mummy2 = new Vector3(105f, 101f, 109f);

    // traps
    public static readonly float[] Spikes = { 28f, 98.5f };
    public const float DartLauncherX = 71f;
    public const float SawLeftX = 76.5f, SawRightX = 84.5f;
    public const float CrusherX = 94.5f;

    // story + hunter
    public const float NpcX = 4.5f;               // Time Keeper (talks the first time the player comes close)
    public const float StalkerX = 27f;            // Cursed Mummy rises here...
    public const float StalkerActivateX = 22f;    // ...when the player passes this x, then hunts him until it dies

    // boss area
    public const float CheckpointX = 120f;
    public const float ArenaGateX = 123f;
    public const float ArenaTriggerX = 126f;
    public const float ArenaLeft = 124f, ArenaRight = 145f;
    public const float BossX = 138f;
    public const float FragmentX = 132f;
    public const float PortalX = 143f;
    public const float LevelRight = 147f;
    public const float TempleX = 134.5f;
}
