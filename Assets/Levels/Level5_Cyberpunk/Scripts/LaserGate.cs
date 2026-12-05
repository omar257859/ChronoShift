using UnityEngine;

// Laser gate (GDD 4.1.5, Cyberpunk "laser emitter"): an emitter in the ceiling shoots a beam straight down.
// OFF (no beam, safe) -> WARNING (thin flickering line) -> ON (thick red beam, -15 HP).
// Two gates with different startDelay alternate, so the player must find the moment both are off.
public class LaserGate : MonoBehaviour
{
    public float offTime = 1.8f;
    public float warningTime = 0.7f;
    public float onTime = 1.3f;
    public float startDelay = 0f;
    public float beamLength = 5f;         // from the emitter down to the floor / platform
    public Hazard hazard;                 // trigger box along the beam
    public SpriteRenderer beam;           // stretched white pixel, tinted red
    public SpriteRenderer beamGlow;
    public SpriteRenderer emitterLight;

    private float t;

    public bool IsOn { get { return Phase() == 2; } }

    void Start()
    {
        t = -startDelay;
    }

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

        float width;
        Color c;
        if (phase == 0) { width = 0f; c = Color.clear; }
        else if (phase == 1)
        {
            bool flick = Mathf.Repeat(Time.time * 14f, 1f) > 0.4f;
            width = 0.06f;
            c = flick ? new Color(1f, 0.3f, 0.3f, 0.8f) : new Color(1f, 0.3f, 0.3f, 0.2f);
        }
        else
        {
            width = 0.32f + 0.04f * Mathf.Sin(Time.time * 40f);
            c = new Color(1f, 0.25f, 0.3f, 1f);
        }

        beam.enabled = phase != 0;
        beam.color = c;
        beam.transform.localScale = new Vector3(width, beamLength, 1f);
        if (beamGlow != null)
        {
            beamGlow.enabled = phase == 2;
            beamGlow.transform.localScale = new Vector3(1.4f, beamLength * 1.05f, 1f);
        }
        if (emitterLight != null)
            emitterLight.color = phase == 0 ? new Color(0.2f, 0.9f, 1f, 0.6f) : new Color(1f, 0.2f, 0.2f, 0.9f);
    }
}
