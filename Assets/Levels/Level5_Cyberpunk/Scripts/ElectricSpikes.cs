using UnityEngine;

// Electric spikes (GDD 4.1.5, Cyberpunk): OFF (dark, safe) -> WARNING (flickering) -> ON (bright, sparks, -15 HP).
// Several panels with a different startDelay make a "wave" of electricity that runs along the floor.
public class ElectricSpikes : MonoBehaviour
{
    public float offTime = 1.6f;
    public float warningTime = 0.8f;      // "at least one second" in total before it hurts, with the flicker
    public float onTime = 1.2f;
    public float startDelay = 0f;         // phase offset: panels with growing delays = a running wave
    public Hazard hazard;
    public SpriteRenderer sr;
    public SpriteRenderer glow;

    private float t;

    public bool IsOn { get { return Phase() == 2; } }

    void Start()
    {
        t = -startDelay;
    }

    // 0 = off, 1 = warning, 2 = on
    int Phase()
    {
        float period = offTime + warningTime + onTime;
        float p = Mathf.Repeat(t, period);
        if (p < offTime) return 0;
        if (p < offTime + warningTime) return 1;
        return 2;
    }

    void Update()
    {
        t += Time.deltaTime;
        int phase = Phase();
        if (hazard != null) hazard.isActive = phase == 2;

        if (phase == 0)
        {
            sr.color = new Color(0.35f, 0.38f, 0.5f);
            if (glow != null) glow.enabled = false;
        }
        else if (phase == 1)
        {
            bool flick = Mathf.Repeat(Time.time * 12f, 1f) > 0.5f;
            sr.color = flick ? Color.white : new Color(0.45f, 0.5f, 0.65f);
            if (glow != null) { glow.enabled = flick; glow.color = new Color(0.3f, 0.9f, 1f, 0.3f); }
        }
        else
        {
            sr.color = Color.white;
            if (glow != null)
            {
                glow.enabled = true;
                glow.color = new Color(0.3f, 0.95f, 1f, 0.5f + 0.2f * Mathf.Sin(Time.time * 30f));
            }
            if (Random.value < 0.08f) Effects.Spark(transform.position + new Vector3(Random.Range(-1f, 1f), 0.5f, 0f), new Color(0.4f, 0.95f, 1f), 2);
        }
    }
}
