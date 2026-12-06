using UnityEngine;
using System;

// Session progress survives scene reloads. Slots are in route order, independent
// of the order Unity returns objects and of the order enemies are defeated.
public partial class Journey
{
    enum PartState
    {
        Carried, Dropped, Collected
    }
    static readonly string[] names = { "Drive Gear", "Copper Coil", "Balance Wheel", "Time Spring", "Crystal Dial", "Moon Lens" };
    static readonly PartState[] parts = new PartState[6];
    static readonly Vector2[] drops = new Vector2[6];
    public int Collected
    {
        get; private set;
    }
    public bool PortalReady => Collected == names.Length && boss.hp == 0;
    float pickupUntil;
    string pickupMessage;
    int District(float x) => x >= 166 ? 3 : x >= 110 ? 2 : x >= 58 ? 1 : 0;
    void RestoreInventory(bool continuing)
    {
        Array.Sort(guards, (a, b) => a.left.CompareTo(b.left));
        if (!continuing)
        {
            Array.Clear(parts, 0, parts.Length);
            fragments = 3;
        }
        Collected = kills = 0;
        for (int i = 0; i < guards.Length; i++)
        {
            if (parts[i] == PartState.Carried)
                continue;
            guards[i].hp = 0;
            guards[i].gameObject.SetActive(false);
            kills++;
            if (parts[i] == PartState.Collected)
                Collected++;
        }
        fragment = PortalReady;
    }
    public void Drop(Guard enemy)
    {
        int i = Array.IndexOf(guards, enemy);
        if (i < 0 || parts[i] != PartState.Carried || enemy.hp > 0)
            return;
        kills++;
        parts[i] = PartState.Dropped;
        drops[i] = enemy.P + Vector2.up;
        Burst(drops[i], gold);
        Note(420, 400);
        pickupMessage = names[i] + " dropped. Touch the gold marker to collect it.";
        pickupUntil = Time.time + 2.3f;
    }
    void CollectNearby()
    {
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != PartState.Dropped || Vector2.Distance(hero.P + Vector2.up, drops[i]) > .86f)
                continue;
            parts[i] = PartState.Collected;
            Collected++;
            Burst(drops[i], jade);
            Note(650, 650);
            pickupMessage = names[i] + " collected. Press I to inspect your device.";
            pickupUntil = Time.time + 1.75f;
            if (PortalReady)
            {
                fragment = true;
                fragments = 4;
            }
        }
    }
    // Travel never restores health or changes the furthest retry checkpoint.
    public void Travel(int district)
    {
        if (mode != "inventory" || district < 0 || district > checkpoint || (arena && boss.hp > 0) || hero.P.y < -.3f)
            return;
        hero.body.position = new Vector2(shrines[district], .05f);
        hero.body.velocity = Vector2.zero;
        pan = hero.P.x + 1;
        pickupUntil = toastUntil = 0;
        ScreenMode("play");
    }

    void PartIcon(float x, float y, int i, Color color)
    {
        Box(x - 38, y - 38, 76, 76, night, disc);
        Box(x - 37, y - 37, 74, 74, color, ring);
        if (i == 0 || i == 2 || i == 4)
        {
            int count = i == 0 ? 8 : i == 2 ? 3 : 12;
            for (int j = 0; j < count; j++)
            {
                float a = j * 2 * Mathf.PI / count;
                Gem(x + 21 * Mathf.Sin(a), y + 21 * Mathf.Cos(a), i == 4 ? 4 : 9, color);
            }
            Box(x - 19, y - 19, 38, 38, color, disc);
            Box(x - 13, y - 13, 26, 26, night, disc);
            if (i == 4)
            {
                Box(x - 1, y - 12, 3, 13, color);
                Box(x, y, 10, 3, color);
            }
            else
                Gem(x, y, 7, color);
        }
        else if (i == 1 || i == 3)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (i == 1)
                {
                    Box(x - 20, y - 9 + 13 * j, 40, 18, color, disc);
                    Box(x - 13, y - 5 + 13 * j, 26, 10, night, disc);
                }
                else
                {
                    Gem(x, y + 11 * j, 20, color);
                    Gem(x, y + 11 * j, 12, night);
                }
            }
        }
        else
        {
            Box(x - 21, y - 21, 42, 42, color, disc);
            Box(x - 8, y - 24, 34, 34, night, disc);
            Gem(x + 12, y - 9, 8, color);
        }
    }
    void DrawParts()
    {
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i] != PartState.Dropped)
                continue;
            var p = At(drops[i] + Vector2.up * .12f * Mathf.Sin(Time.time * 4));
            PartIcon(p.x, p.y, i, gold);
            Box(p.x - 94, p.y - 84, 188, 32, night);
            Text(p.x - 94, p.y - 84, 188, 32, names[i], 18, gold, true);
        }
        if (!PortalReady && boss.hp == 0)
        {
            var p = At(new Vector2(189.5f, 2.9f));
            Box(p.x - 130, p.y - 24, 260, 48, night);
            Text(p.x - 130, p.y - 24, 260, 48, "SEALED     /     " + Collected + " OF 6", 20, gold, true);
        }
    }
    void InventoryPanel()
    {
        float x = w / 2 - 535, y = h / 2 - 387;
        Box(0, 0, w, h, new Color(.035f, .02f, .1f, .76f));
        Box(x, y, 1070, 774, night);
        Box(x, y, 1070, 3, gold);
        Text(x + 48, y + 27, 570, 38, "IV      /      SAMURAI ERA     •     INVENTORY", 18, gold);
        Text(x + 45, y + 65, 590, 70, "Chrono Device", 48, milk, false, true);
        Text(x + 705, y + 44, 314, 42, Collected + " / 6    PARTS FITTED", 24, milk, true);
        Text(x + 705, y + 87, 314, 32, PortalReady ? "PORTAL OPEN" : "PORTAL SEALED", 18, PortalReady ? jade : rose, true);
        for (int i = 0; i < 6; i++)
        {
            float a = x + 47 + i % 2 * 496, b = y + 153 + i / 2 * 124;
            bool held = parts[i] == PartState.Collected, loose = parts[i] == PartState.Dropped;
            Color c = held ? jade : loose ? gold : new Color(.78f, .68f, .88f);
            Box(a, b, 480, 112, new Color(.15f, .106f, .24f));
            Box(a, b, 3, 112, c);
            PartIcon(a + 58, b + 56, i, c);
            Text(a + 111, b + 13, 246, 39, names[i], 26, milk, false, true);
            Text(a + 345, b + 17, 120, 32, held ? "FITTED" : loose ? "DROPPED" : "GUARDED", 16, c, true);
            Text(a + 111, b + 58, 355, 34, places[District(guards[i].left)] + "  /  " + guards[i].name, 18, c);
        }
        bool locked = arena && boss.hp > 0 || hero.P.y < -.3f;
        Text(x + 48, y + 538, 980, 35, locked ? "LANTERN TRAVEL UNAVAILABLE" : "TRAVEL TO A LIT LANTERN", 18, gold);
        for (int j = 0; j < 4; j++)
        {
            float a = x + 47 + j * 247;
            if (j <= checkpoint && !locked)
            {
                if (Button(a, y + 589, 235, places[j], false))
                    Travel(j);
            }
            else
                Text(a, y + 589, 235, 55, places[j], 19, Color.gray, true);
        }
        Text(x + 48, y + 677, 700, 54, "Defeat each keeper and touch the part it drops.", 21, milk);
        if (Button(x + 753, y + 676, 270, "RETURN     /     I", true))
            ScreenMode("play");
    }
}
