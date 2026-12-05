using UnityEngine;

// All positions of Level 5 (Cyberpunk Future). Ground surface = y 0.
//  -6 ....... 22 | moving platform | 34 ........... 66 | 2 moving + 1 static platform | 82 ............ 118 | laser on platform | 126 ............. 176
//  E-spikes, soldier                  laser gate, drone, E-spike wave                  checkpoint, 3 crushers, soldier+drone, saw      2 alternating lasers, wave+drone, checkpoint, BOSS
public static class Level5Layout
{
    public static readonly Vector2 PlayerStart = new Vector2(0f, 0.05f);
    public const float LevelRight = 176f;

    public static readonly LevelLayout.Segment[] Ground =
    {
        new LevelLayout.Segment(-6f, 22f),
        new LevelLayout.Segment(34f, 66f),
        new LevelLayout.Segment(82f, 118f),
        new LevelLayout.Segment(126f, 177f),
    };

    // moving platforms: start point (x = centre, y = top), offset to the other end, speed
    public struct Mover { public Vector2 start, offset; public float speed; public string type;
        public Mover(float x, float top, float ox, float oy, float speed, string type) { start = new Vector2(x, top); offset = new Vector2(ox, oy); this.speed = speed; this.type = type; } }
    public static readonly Mover[] Movers =
    {
        new Mover(24.6f, 0.6f, 7.0f, 0f, 2.2f, "Jump_Medium"),     // pit 1: ride across
        new Mover(68.4f, 1.2f, 5.8f, 0f, 2.4f, "Jump_Short"),      // pit 2: first ride...
        new Mover(80.6f, 0.4f, 0f, 2.4f, 1.6f, "Jump_Short"),      // ...then a lift up to the next ground
    };

    // static platforms (x centre, top)
    public static readonly LevelLayout.PlatformInfo[] Platforms =
    {
        new LevelLayout.PlatformInfo(77.4f, 2.4f, "Jump_Medium", false),   // between the two moving ones
        new LevelLayout.PlatformInfo(122f, 1.4f, "Jump_Medium", false),    // under a laser gate!
    };

    // electric spike panels (x, startDelay) - groups with growing delays are "waves"
    public static readonly Vector2[] ElectricSpikes =
    {
        new Vector2(9f, 0f),                                                     // intro: alone
        new Vector2(57.5f, 0f), new Vector2(60.2f, 0.35f), new Vector2(62.9f, 0.7f),           // wave 1
        new Vector2(136f, 0f), new Vector2(138.7f, 0.3f), new Vector2(141.4f, 0.6f), new Vector2(144.1f, 0.9f), // wave 2 + drone
    };

    // laser gates (x, startDelay, beam bottom y)
    public static readonly Vector3[] LaserGates =
    {
        new Vector3(40f, 0f, 0f),          // intro: alone
        new Vector3(122f, 0f, 1.4f),       // shoots down onto the platform over pit 3
        new Vector3(130.5f, 0f, 0f),       // two alternating gates:
        new Vector3(133f, 0.6f, 0f),       //   both are off only for ~0.8 s
    };
    public const float LaserTopY = 6.2f;

    public static readonly float[] Crushers = { 92f, 95.5f, 99f };   // slam one after the other (0, 0.5, 1.0 s)
    public const float SawLeftX = 111f, SawRightX = 116.5f;

    // enemies (x, patrolLeft, patrolRight)
    public static readonly Vector3 Soldier1 = new Vector3(16f, 13f, 20f);
    public static readonly Vector3 Drone1 = new Vector3(50f, 46f, 55f);
    public static readonly Vector3 Soldier2 = new Vector3(105f, 102f, 109.5f);
    public static readonly Vector3 Drone2 = new Vector3(107f, 103f, 112f);
    public static readonly Vector3 Drone3 = new Vector3(141f, 137f, 145f);

    public const float Checkpoint1X = 85.5f;
    public const float Checkpoint2X = 149f;
    public const float ArenaGateX = 152f;
    public const float ArenaTriggerX = 155f;
    public const float ArenaLeft = 153f, ArenaRight = 175f;
    public const float BossX = 168f;
    public const float FragmentX = 161f;
    public const float PortalX = 173f;
    public const float LabX = 164f;
}
