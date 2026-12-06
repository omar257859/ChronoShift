using UnityEngine;

public class Trap : MonoBehaviour
{
    public enum Kind
    {
        Bamboo, Saw, Press, Launcher
    }
    public Kind kind;
    public float offset;
    const float Cycle = 2.95f, StrikeAt = 2f, WarningDuration = .5f;
    const float MotionScale = 1.45f;
    const float Descent = .2f / MotionScale, Ascent = (1f / 3f) / MotionScale;
    Vector3 start;
    public bool warning, active;
    public Vector2 Signal => new Vector2(start.x, kind == Kind.Launcher ? 2.1f : 1.7f);
    void Start()
    {
        start = transform.position;
    }
    void Update()
    {
        Journey g = Journey.instance;
        if (!g.Playing)
            return;
        float t = Mathf.Repeat(Time.time + offset, Cycle);
        warning = t >= StrikeAt - WarningDuration && t < StrikeAt;
        bool was = active;
        active = t >= StrikeAt;
        float drop = active ? Mathf.Min(1, Mathf.Min((t - StrikeAt) / Descent, (Cycle - t) / Ascent)) : 0;
        if (kind == Kind.Saw || kind == Kind.Press)
        {
            transform.position = start + Vector3.down * (drop * (start.y - .84f));
            if (kind == Kind.Saw)
                transform.Rotate(0, 0, -Time.deltaTime * MotionScale * (active ? 520 : 105));
        }
        if (kind == Kind.Launcher && active && !was && Mathf.Abs(start.x - g.hero.P.x) < 12)
            g.Shoot(new Vector2(start.x - .75f, .75f), -1, 2);
        Vector2 d = g.hero.P + Vector2.up * .63f - (Vector2)transform.position;
        if (kind == Kind.Bamboo ? Mathf.Abs(d.x) < .92f && Mathf.Abs(d.y) < .92f :
            active && kind != Kind.Launcher && Mathf.Abs(d.x) < 1 && Mathf.Abs(d.y) < 1.24f)
            g.hero.Damage(1);
    }
}
