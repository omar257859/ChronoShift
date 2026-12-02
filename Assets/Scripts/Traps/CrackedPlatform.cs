using UnityEngine;

// Cracked sandstone block: shakes when the player stands on it, then crumbles and falls.
// It comes back after a few seconds so the player can always retry.
public class CrackedPlatform : MonoBehaviour
{
    public float shakeTime = 0.6f;
    public float respawnTime = 3f;
    public Collider2D solidCollider;
    public SpriteRenderer sr;

    private Vector3 startPos;
    private float timer;
    private enum Phase { Solid, Shaking, Fallen }
    private Phase phase = Phase.Solid;

    void Start()
    {
        startPos = transform.position;
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (solidCollider == null) solidCollider = GetComponent<Collider2D>();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (phase != Phase.Solid || !collision.gameObject.CompareTag("Player")) return;
        // only when the player lands on top
        if (collision.transform.position.y > transform.position.y)
        {
            phase = Phase.Shaking;
            timer = shakeTime;
            AudioManager.Play("crack");
        }
    }

    void Update()
    {
        switch (phase)
        {
            case Phase.Shaking:
                timer -= Time.deltaTime;
                transform.position = startPos + new Vector3(Mathf.Sin(Time.time * 50f) * 0.05f, 0f, 0f);
                if (timer <= 0f)
                {
                    phase = Phase.Fallen;
                    timer = respawnTime;
                    solidCollider.enabled = false;
                }
                break;
            case Phase.Fallen:
                timer -= Time.deltaTime;
                transform.position += Vector3.down * 6f * Time.deltaTime;
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / respawnTime));
                if (timer <= 0f)
                {
                    phase = Phase.Solid;
                    transform.position = startPos;
                    sr.color = Color.white;
                    solidCollider.enabled = true;
                }
                break;
        }
    }
}
