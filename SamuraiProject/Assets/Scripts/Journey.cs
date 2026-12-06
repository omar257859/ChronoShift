using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public partial class Journey : MonoBehaviour
{
    public static Journey instance;
    public Traveler hero;
    public Camera view;
    public SpriteRenderer backdrop;
    public Transform moon, clouds, peaks, hills, castle;
    public Sprite star;
    public Guard boss;
    public Guard[] guards;
    public Trap[] traps;
    public bool arena, fragment;
    public int kills;
    public float shake;
    public string mode = "title";
    public bool Playing => mode == "play";
    public static Color gold = new Color(1, .81f, .44f), jade = new Color(.3f, 1, .86f), rose = new Color(1, .27f, .34f);
    public static int fragments = 3;
    static int retry = -1;
    public float[] shrines = { 0, 58, 110, 166 };
    public int checkpoint;

    float pan, toastUntil;
    AudioSource fx;
    Material ink;
    ParticleSystem sparks;
    void Awake()
    {
        instance = this;
        AudioListener.volume = PlayerPrefs.GetFloat("ChronoVolume", .7f);
        fx = gameObject.AddComponent<AudioSource>();
        ink = new Material(Shader.Find("Sprites/Default"));
        sparks = new GameObject("Embers").AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = sparks.emission;
        emission.enabled = false;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ink;
        renderer.sortingOrder = 26;
    }
    void Start()
    {
        if (!hero)
        {
            ScreenMode("win");
            return;
        }
        checkpoint = Mathf.Max(0, retry);
        pan = shrines[checkpoint] + (retry < 0 ? -2 : 2);
        hero.body.position = new Vector2(shrines[checkpoint], .025f);
        RestoreInventory(retry >= 0);
        ScreenMode(retry < 0 ? "title" : "play");
        retry = -1;
    }
    void OnDestroy()
    {
        Time.timeScale = 1;
        Destroy(ink);
        if (disc)
            Destroy(disc);
        if (ring)
            Destroy(ring);
        if (serif)
            Destroy(serif);
    }
    public void ScreenMode(string next)
    {
        mode = next;
        Time.timeScale = Playing ? 1 : 0;
        if (mode == "win")
            Note(523, 523);
    }
    public void Reload(bool resume)
    {
        retry = resume ? checkpoint : -1;
        if (!resume)
        {

            fragments = 3;
        }
        Time.timeScale = 1;
        SceneManager.LoadScene(0);
    }
    void Update()
    {
        if (mode == "inventory")
        {
            if (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.Escape))
                ScreenMode("play");
            return;
        }
        if (Playing && (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab)))
        {
            ScreenMode("inventory");
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Playing)
                ScreenMode("pause");
            else if (mode == "pause")
                ScreenMode("play");
            else if (mode != "title")
                Reload(false);
            return;
        }
        if (!Playing)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Primary();
            return;
        }
        float x = hero.P.x;
        if (checkpoint < 3 && x >= shrines[checkpoint + 1] - .55f)
        {
            checkpoint++;

            hero.health = 5;
            hero.shield = 1;
            Burst(hero.P + Vector2.up, jade);
            Note(520, 390);
            toastUntil = Time.time + 2;
        }
        if (x >= 171)
            arena = true;
        float min = arena && boss.hp > 0 ? 170 : -4;
        if (x < min || x > 191)
            hero.body.position = new Vector2(Mathf.Clamp(x, min, 191), hero.P.y);
        CollectNearby();
        if (PortalReady && x >= 188.5f && hero.P.y < 2)
        {
            mode = "win";
            SceneManager.LoadScene("Next Signal");
        }
    }
    void LateUpdate()
    {
        if (Playing)
            pan = Mathf.Lerp(pan, Mathf.Clamp(hero.P.x + hero.facing * 1.42f, -1, 186), 1 - Mathf.Exp(-9 * Time.deltaTime));
        shake = Mathf.Max(0, shake - Time.deltaTime);
        view.orthographicSize = Mathf.Max(5.2f, 7.5f / view.aspect);
        view.transform.position = new Vector3(pan, 2.65f, -10) + (Vector3)(Random.insideUnitCircle * shake * .48f);
        float width = view.orthographicSize * 2 * view.aspect;
        if (hero)
        {
            float dusk = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(52, 175, pan));
            backdrop.color = Color.Lerp(Color.white, new Color(.46f, .55f, .88f), dusk);
            var b = backdrop.sprite.bounds.size;
            backdrop.transform.localScale = new Vector3((width + .3f) / b.x, (view.orthographicSize * 2 + .25f) / b.y, 1);
            backdrop.transform.position = view.transform.position + Vector3.forward * 15;
            moon.position = Vector3.right * (pan * .979f);
            clouds.position = Vector3.right * (pan * .86f + .65f * Mathf.Sin(Time.time * .11f));
            peaks.position = Vector3.right * (pan * .91f);
            hills.position = Vector3.right * (pan * .72f);
            castle.position = Vector3.right * (pan * .952f + 5.3f);
            castle.localScale = Vector3.one * Mathf.Lerp(1, 1.28f, dusk);
            return;
        }
        float size = Mathf.Max(width + 5, view.orthographicSize * 3.58f);
        backdrop.transform.localScale = Vector3.one * size / backdrop.sprite.bounds.size.x;
        backdrop.transform.position = view.transform.position + new Vector3(1.4f - pan * .019f, 0, 15);
    }
    public void Burst(Vector2 p, Color color)
    {
        for (int i = 0; i < 22; i++)
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = p,
                velocity = Random.insideUnitCircle * 5,
                startColor = color,
                startSize = Random.Range(.03f, .09f),
                startLifetime = Random.Range(.17f, .48f)
            }, 1);
    }
    public void Note(float pitch, float slide)
    {
        float[] data = new float[4200];
        float phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = (float)i / data.Length;
            phase += 2 * Mathf.PI * (pitch + t * slide) / 22050;
            data[i] = Mathf.Sin(phase) * Mathf.Min(1, t * 45) * (1 - t) * (1 - t) * .18f;
        }
        var clip = AudioClip.Create("Chime", data.Length, 1, 22050, false);
        clip.SetData(data, 0);
        fx.PlayOneShot(clip);
        Destroy(clip, 1);
    }
    LineRenderer Line(string label, Color c, float weight, int count)
    {
        var l = new GameObject(label).AddComponent<LineRenderer>();
        l.sharedMaterial = ink;
        l.startColor = l.endColor = c;
        l.startWidth = weight;
        l.endWidth = .018f;
        l.sortingOrder = 22;
        l.positionCount = count;
        return l;
    }
    public void Swipe(Vector2 p, int sign, float length, Color c)
    {
        var l = Line("Slash", c, .105f, 26);
        for (int i = 0; i < 26; i++)
        {
            float a = i * .08f - .95f;
            l.SetPosition(i, p + new Vector2(sign * length * Mathf.Cos(a), .8f + .83f * Mathf.Sin(a)));
        }
        Destroy(l.gameObject, .16f);
    }
    public void Shoot(Vector2 p, int sign, int kind)
    {
        StartCoroutine(Flight(p, sign, kind));
    }
    IEnumerator Flight(Vector2 p, int sign, int kind)
    {
        var color = kind == 0 ? jade : gold;
        var trail = Line("Projectile", color, kind == 2 ? .07f : .16f, 2);
        var tip = new GameObject("Star").AddComponent<SpriteRenderer>();
        tip.transform.parent = trail.transform;
        tip.sprite = star;
        tip.sortingOrder = 23;
        tip.transform.localScale = Vector3.one * (kind == 1 ? .49f : .28f) / star.bounds.size.x;
        if (kind != 1)
            tip.enabled = false;
        Vector2 dir = Vector2.right * sign;
        LineRenderer head = null;
        if (kind == 2)
        {
            head = Line("Arrowhead", gold, .075f, 3);
            head.transform.parent = trail.transform;
        }
        // Preserve projectile range as speeds change so safe landings stay safe.
        float speed = kind == 2 ? 8f * 1.35f : kind == 1 ? 9f : 12f;
        float range = kind == 2 ? 9.2f : kind == 1 ? 11.36f : 17.04f;
        for (float life = 0; life < range / speed; life += Time.deltaTime)
        {
            p += dir * Time.deltaTime * speed;
            trail.SetPosition(0, p);
            trail.SetPosition(1, p - dir * .94f);
            if (head)
            {
                head.SetPosition(0, p - dir * .21f + Vector2.up * .12f);
                head.SetPosition(1, p);
                head.SetPosition(2, p - dir * .21f - Vector2.up * .12f);
            }
            tip.transform.position = p;
            tip.transform.Rotate(0, 0, Time.deltaTime * 740);
            bool hit = false;
            if (kind == 0)
            {
                foreach (var e in guards)
                    if (e.hp > 0 && e.gameObject.activeSelf && Vector2.Distance(p, e.P + Vector2.up * .75f) < .68f)
                    {
                        e.Hit();
                        hit = true;
                        break;
                    }
            }
            else if (Mathf.Abs(p.x - hero.P.x) < .48f && Mathf.Abs(p.y - hero.P.y - .64f) < .74f)
            {
                hero.Damage(1);
                hit = true;
            }
            if (hit || Physics2D.OverlapPoint(p, 1 << 8))
                break;
            yield return null;
        }
        Destroy(trail.gameObject);
    }
}
