using UnityEngine;

public partial class Journey
{
    Color night = new Color(.057f, .043f, .13f, .95f), milk = new Color(1, .96f, .86f), red = new Color(.72f, .14f, .2f);
    float w, h, s;
    Font serif;
    Texture2D ring, disc;
    GUIStyle label;
    string[] places = { "Blossom Road", "The Watchtowers", "Broken Pass", "Castle Courtyard" };
    void Primary()
    {
        if (mode == "title" || mode == "pause")
            ScreenMode("play");
        else
            Reload(mode != "win");
    }
    Texture2D Circle(bool hollow)
    {
        var t = new Texture2D(256, 256);
        for (int x = 0; x < 256; x++)
            for (int y = 0; y < 256; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(hollow ? 2 - Mathf.Abs(d - 124) : 125 - d)));
            }
        t.Apply();
        return t;
    }
    void Box(float x, float y, float a, float b, Color c, Texture2D tex = null)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, a, b), tex ? tex : Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    void Gem(float x, float y, float size, Color c)
    {
        Matrix4x4 old = GUI.matrix;
        GUI.matrix = old * Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.Euler(0, 0, 45), Vector3.one) * Matrix4x4.Translate(new Vector3(-x, -y, 0));
        Box(x - size / 2, y - size / 2, size, size, c);
        GUI.matrix = old;
    }
    void Text(float x, float y, float a, float b, string msg, int size, Color c, bool center = false, bool display = false)
    {
        label.font = display ? serif : null;
        label.fontSize = size;
        label.fontStyle = display || size >= 23 ? FontStyle.Normal : FontStyle.Bold;
        label.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        label.normal.textColor = c;
        GUI.Label(new Rect(x, y, a, b), msg, label);
    }
    bool Button(float x, float y, float a, string msg, bool primary)
    {
        Rect r = new Rect(x, y, a, 55);
        bool hover = r.Contains(Event.current.mousePosition);
        Box(x, y, a, 55, hover ? gold : primary ? red : new Color(.23f, .17f, .31f));
        Text(x, y, a, 55, msg, 19, hover ? night : milk, true);
        return GUI.Button(r, "", GUIStyle.none);
    }
    Vector2 At(Vector2 p)
    {
        var v = view.WorldToViewportPoint(p);
        return new Vector2(w * v.x, h * (1 - v.y));
    }
    void OnGUI()
    {
        if (label == null)
        {
            label = new GUIStyle();
            serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Liberation Serif" }, 60);
            ring = Circle(true);
            disc = Circle(false);
        }
        s = Mathf.Min(Screen.width / 1280f, Screen.height / 900f);
        w = Screen.width / s;
        h = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float time = Time.unscaledTime;
        for (int i = 0; i < 35; i++)
        {
            float x = Mathf.Repeat(i * 341 + time * (42 + i) - pan * 55 + 18 * Mathf.Sin(i + time), w);
            Box(x, Mathf.Repeat(i * 227 + time * (28 + i), h), 5 + i % 6, 3 + i % 4, new Color(1, .72f, .82f, .67f), disc);
        }
        if (mode == "title")
        {
            Title();
            return;
        }
        if (hero)
        {
            Markers();
            HUD();
        }
        if (mode == "inventory")
            InventoryPanel();
        else if (!Playing)
            Dialog();
    }
    void Title()
    {
        float a = w * .41f, y = h * .5f - 342;
        Box(0, 0, a, h, night);
        Box(a, 0, 3, h, gold);
        float x = a * .11f, b = a - 2 * x;
        Box(x, y, 54, 60, red);
        Text(x, y, 54, 60, "IV", 32, milk, true, true);
        Text(x + 75, y, 350, 60, "C H R O N O S H I F T", 21, gold);
        Box(x, y + 104, b, 1, gold);
        Text(x, y + 132, b, 36, "SAMURAI ERA     /     TIMELINE  04   OF   06", 17, gold);
        Text(x - 3, y + 181, b, 91, "Castle of", 72, milk, false, true);
        Text(x - 3, y + 263, b, 91, "Shadows", 72, milk, false, true);
        Text(x, y + 384, b, 38, "Defeat all six keepers. Collect their parts.", 23, milk);
        Text(x, y + 423, b, 38, "Press I to track the parts and unlock the gate.", 21, milk);
        if (Button(x, y + 513, b, "ENTER THE ERA      /      ENTER", true))
            Primary();
        Text(x, y + 609, b, 30, "A / D    Move       SPACE    Jump       J    Strike", 18, milk);
        Text(x, y + 645, b, 30, "K    Dash       L SHIFT    Dodge       ESC    Pause", 18, gold);
    }
    void Markers()
    {
        foreach (var e in guards)
        {
            if (e.hp <= 0 || !e.gameObject.activeSelf)
                continue;
            var p = At(e.P + Vector2.up * (e.Boss ? 2.98f : 2.13f));
            if (e.state == Guard.Action.Warn)
                Badge(p, "!", rose);
            else if (e.Boss && e.state == Guard.Action.Recover)
                Badge(p, "+", jade);
            else if (!e.Boss)
            {
                Box(p.x - 30, p.y, 60, 8, night);
                Box(p.x - 28, p.y + 2, 56f * e.hp / e.MaxHealth, 4, rose);
            }
        }
        foreach (var t in traps)
            if (t.kind != Trap.Kind.Bamboo)
                Badge(At(t.Signal), t.warning || t.active ? "!" : "·", t.active ? rose : t.warning ? gold : jade);
        for (int i = 1; i < 4; i++)
        {
            var p = At(new Vector2(shrines[i], 2.94f));
            Gem(p.x, p.y, 29, night);
            Gem(p.x, p.y, 18, i <= checkpoint ? jade : gold);
            Gem(p.x, p.y, 7, night);
        }
        DrawParts();
        if (PortalReady)
        {
            var p = At(new Vector2(189.5f, 1.53f));
            float r = h / view.orthographicSize * .77f;
            Box(p.x - r * .63f, p.y - r, 1.26f * r, 2 * r, new Color(.1f, .04f, .36f, .78f), disc);
            for (int i = 0; i < 4; i++)
            {
                float k = r * (1.04f - i * .085f + .025f * Mathf.Sin(Time.time * 4 + i));
                Box(p.x - k * .63f, p.y - k, 1.26f * k, 2 * k, i % 2 == 0 ? jade : gold, ring);
            }
            Gem(p.x, p.y, 25, jade);
        }
    }
    void Badge(Vector2 p, string msg, Color c)
    {
        Gem(p.x, p.y, 32, night);
        Gem(p.x, p.y, 25, c);
        Text(p.x - 20, p.y - 20, 40, 40, msg, 22, night, true);
    }
    void HUD()
    {
        Box(30, 28, 279, 94, night);
        Box(30, 28, 4, 94, gold);
        for (int i = 0; i < 5; i++)
        {
            Gem(72 + i * 49, 58, 22, gold);
            Gem(72 + i * 49, 58, 18, i < hero.health ? rose : night);
        }
        Text(54, 82, 102, 30, "K   DASH", 16, jade);
        Box(152, 93, 130, 7, Color.gray);
        Box(152, 93, 130 * Mathf.Clamp01(1 - hero.dashRemaining / hero.dashCooldown), 7, jade);
        Box(w - 306, 28, 276, 94, night);
        Gem(w - 273, 57, 17, gold);
        Text(w - 246, 39, 211, 36, "PARTS           " + Collected + " / 6", 19, milk);
        Text(w - 280, 80, 232, 30, "I   INVENTORY    •    ESC   II", 16, gold);
        float m = w / 2;
        bool duel = arena && boss.hp > 0;
        Box(m - 218, 28, 436, duel ? 99 : 74, night);
        Text(m - 215, 30, 430, 55, duel ? "Shadow Samurai" : places[District(hero.P.x)], 31, milk, true, true);
        Box(m - 185, 87, 370, duel ? 12 : 3, new Color(.34f, .25f, .4f));
        Box(m - 185, 87, 370 * (duel ? (float)boss.hp / boss.MaxHealth : Mathf.Clamp01(hero.P.x / 189)), duel ? 12 : 3, duel ? rose : gold);
        if (!duel)
            Gem(m - 185 + 370 * Mathf.Clamp01(hero.P.x / 189), 88, 10, gold);
        float x = hero.P.x;
        string hint = PortalReady ? "All six parts fitted. Enter the courtyard portal on the right." :
            Time.time < pickupUntil ? pickupMessage :
            boss.hp == 0 ? "Gate locked. Press I to locate missing parts and travel back." :
            duel ? boss.state == Guard.Action.Recover ? "Guard open! Strike now." : boss.SecondPhase ? "Two slashes! Evade both, then strike on green." : "Evade the slash. Strike when the mark turns green." :
            Time.time < toastUntil ? "Checkpoint lit. Health restored." :
            x < 6 ? "A / D or arrows to move. Hold SPACE for a longer jump." :
            x < 17 ? "Hold J to strike. K teleports in your last move direction." :
            x < 31 ? "Jump the bamboo. Release SPACE early for a short hop." :
            x < 47 ? "Jump first, then press K in midair to cross a gap." :
            x < 58 ? "Scouts throw in pairs. Jump or dodge with LEFT SHIFT." :
            x < 91 ? "Green is safe. Gold warns of a trap. Red means danger." :
            x < 110 ? "Watch the launcher. Jump the arrow or dodge through it." :
            x < 135 ? "The signal is stronger across the pass. Aim for the wood." :
            x < 152 ? "Dodge the saw. The scout is covering the far side." :
            x < 166 ? "One more lantern before the courtyard." :
            "Your blade cannot pierce his guard. Wait for the green mark.";
        Box(m - 422, h - 90, 844, 60, night);
        Text(m - 398, h - 90, 134, 60, duel ? "DUEL" : "DEVICE", 17, duel ? rose : jade);
        Box(m - 300, h - 76, 1, 32, gold);
        Text(m - 276, h - 90, 681, 60, hint, 20, milk);
    }
    void Dialog()
    {
        bool pause = mode == "pause", win = mode == "win";
        float x = w / 2 - 315, y = h / 2 - 238;
        Box(0, 0, w, h, new Color(.04f, .02f, .12f, .58f));
        Box(x, y, 630, 476, night);
        Box(x, y, 630, 3, gold);
        Text(x, y + 33, 630, 38, win ? "V     /     CYBERPUNK FUTURE" : "IV     /     " + places[checkpoint].ToUpperInvariant(), 19, gold, true);
        Text(x, y + 82, 630, 85, pause ? "Paused" : win ? "Device reassembled" : mode == "fall" ? "Lost in the ravine" : "Fallen in battle", 49, milk, true, true);
        if (pause)
        {
            Text(x + 62, y + 200, 130, 40, "VOLUME", 18, jade);
            var v = GUI.HorizontalSlider(new Rect(x + 187, y + 215, 377, 25), AudioListener.volume, 0, 1);
            if (v != AudioListener.volume)
            {
                AudioListener.volume = v;
                PlayerPrefs.SetFloat("ChronoVolume", v);
            }
        }
        else
            Text(x, y + 190, 630, 65, win ? fragments + " / 6 fragments    •    Samurai Era complete" : "Return to " + places[checkpoint] + " with full health.", 23, jade, true);
        if (Button(x + 62, y + 284, 506, (pause ? "RESUME" : win ? "REPLAY ERA" : "RETRY CHECKPOINT") + "      /      ENTER", true))
            Primary();
        if (Button(x + 62, y + 359, 506, win ? "EXIT GAME" : "MAIN MENU", false))
        {
            if (!win)
                Reload(false);
            else
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
