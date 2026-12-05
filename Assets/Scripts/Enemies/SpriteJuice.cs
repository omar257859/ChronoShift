using UnityEngine;

// Extra animation for enemies on top of their sprite-sheet frames:
//  * breathing while standing, a bounce while walking
//  * squash when hit (EnemyHealth calls Hit())
//  * on death: falls flat, sinks a little and fades away
public class SpriteJuice : MonoBehaviour
{
    public Transform visual;
    public float walkBob = 0.06f;
    public float breathe = 0.02f;

    private Rigidbody2D rb;
    private EnemyHealth hp;
    private SpriteRenderer sr;
    private Vector3 basePos, baseScale;
    private Vector2 squash = Vector2.one;
    private float deathTime;
    private float seed;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = GetComponent<EnemyHealth>();
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        sr = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
        basePos = visual.localPosition;
        baseScale = visual.localScale;
        seed = Random.value * 10f;
    }

    public void Hit()
    {
        squash = new Vector2(1.18f, 0.84f);
    }

    void LateUpdate()
    {
        if (visual == null) return;
        float t = Time.time + seed;
        bool moving = rb != null && rb.simulated && Mathf.Abs(rb.velocity.x) > 0.3f;

        if (hp != null && hp.isDead)
        {
            deathTime += Time.deltaTime;
            float k = Mathf.Clamp01((deathTime - 0.35f) / 0.8f);
            visual.localPosition = basePos + Vector3.down * 0.25f * k;
            visual.localScale = new Vector3(baseScale.x * (1f + 0.1f * k), baseScale.y * (1f - 0.15f * k), 1f);
            if (sr != null) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - k);
            return;
        }

        squash = Vector2.Lerp(squash, Vector2.one, Time.deltaTime * 10f);
        float bob = moving ? Mathf.Abs(Mathf.Sin(t * 11f)) * walkBob : 0f;
        float breath = moving ? 0f : Mathf.Sin(t * 2.4f) * breathe;
        visual.localPosition = basePos + Vector3.up * bob;
        visual.localScale = new Vector3(baseScale.x * squash.x, baseScale.y * (squash.y + breath), 1f);
    }
}
