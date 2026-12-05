using UnityEngine;

// Sandstone crusher (GDD 4.1.5): "Every timed hazard has a visible safe state, warning and active state."
// Up (safe) -> shaking (warning) -> slams down (active, -15 HP) -> stays down -> rises slowly (safe)
public class CrusherTrap : MonoBehaviour
{
    public float upY = 5f;                //height when safe
    public float downY = 1f;              //height when it hits the ground
    public float safeTime = 1.8f;
    public float startDelay = 0f;         //lets several crushers slam one after the other (a "wave")
    public float warningTime = 1.0f;
    public float slamSpeed = 18f;
    public float downTime = 0.6f;
    public float riseSpeed = 2.5f;
    public Hazard hazard;                 //trigger under the block
    public Transform visual;

    private enum Phase { Up, Warning, Slam, Down, Rise }
    private Phase phase = Phase.Up;
    private float timer;

    public bool IsDangerous { get { return phase == Phase.Slam || phase == Phase.Down; } }

    void Start()
    {
        timer = safeTime + startDelay;
        SetY(upY);
    }

    void Update()
    {
        timer -= Time.deltaTime;
        Vector3 shake = Vector3.zero;

        switch (phase)
        {
            case Phase.Up:
                if (timer <= 0f) { phase = Phase.Warning; timer = warningTime; }
                break;
            case Phase.Warning:
                shake = new Vector3(Mathf.Sin(Time.time * 60f) * 0.06f, 0f, 0f);
                if (timer <= 0f) phase = Phase.Slam;
                break;
            case Phase.Slam:
                SetY(Mathf.MoveTowards(transform.position.y, downY, slamSpeed * Time.deltaTime));
                if (transform.position.y <= downY + 0.001f)
                {
                    phase = Phase.Down; timer = downTime;
                    AudioManager.Play("crush");
                    CameraFollow.Shake(0.12f, 0.2f);
                }
                break;
            case Phase.Down:
                if (timer <= 0f) phase = Phase.Rise;
                break;
            case Phase.Rise:
                SetY(Mathf.MoveTowards(transform.position.y, upY, riseSpeed * Time.deltaTime));
                if (transform.position.y >= upY - 0.001f) { phase = Phase.Up; timer = safeTime; }
                break;
        }

        if (visual != null) visual.localPosition = shake;
        if (hazard != null) hazard.isActive = IsDangerous;
    }

    void SetY(float y)
    {
        Vector3 p = transform.position;
        p.y = y;
        transform.position = p;
    }
}
