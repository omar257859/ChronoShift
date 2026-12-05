using UnityEngine;

// Used by the dart launcher (darts) and by the Cursed Pharaoh (gold laser).
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    public Vector2 direction = Vector2.left;
    public float speed = 8f;
    public int damage = 15;
    public float lifeTime = 4f;
    public bool destroyOnGround = true;

    private Rigidbody2D rb;
    private SpriteRenderer sr;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        rb.velocity = direction.normalized * speed;
        // the art points to the LEFT: turn it to face the flight direction (also diagonal shots)
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + 180f);
        if (sr != null) sr.flipX = false;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerStats ps = other.GetComponent<PlayerStats>();
            if (ps != null)
            {
                bool wasDodging = ps.GetComponent<PlayerController>() != null && ps.GetComponent<PlayerController>().IsDodging;
                ps.TakeDamage(damage, transform.position.x - direction.x);
                if (!wasDodging) Destroy(gameObject);   // a dodge lets the shot fly through
            }
        }
        else if (destroyOnGround && other.gameObject.layer == LayerMask.NameToLayer("Ground") && !other.isTrigger)
        {
            Destroy(gameObject);
        }
    }
}
