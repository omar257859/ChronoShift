using UnityEngine;

// Health for every enemy and for the boss.
// Flowchart: Mummy / Scorpion HP 50, Cursed Pharaoh HP 200, each sword hit -25.
public class EnemyHealth : MonoBehaviour
{
    public string displayName = "Enemy";
    public int maxHealth = 50;
    public int health = 50;
    public bool isDead = false;
    public bool destroyOnDeath = true;
    public float knockbackForce = 3f;

    [Header("Small health bar above the head (optional)")]
    public GameObject healthBarRoot;
    public Transform healthBarFill;
    private float barWidth = 1f;

    [HideInInspector] public float hurtTimer;

    public System.Action OnDamaged;
    public System.Action OnDied;

    private Rigidbody2D rb;

    private SpriteRenderer sr;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();   //the "Visual" child (first child)
        health = maxHealth;
        if (healthBarFill != null) barWidth = healthBarFill.localScale.x;
        UpdateBar();
    }

    void Update()
    {
        // red flash while hurt
        if (hurtTimer > 0f)
        {
            hurtTimer -= Time.deltaTime;
            if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), Mathf.Clamp01(hurtTimer / 0.25f));
            if (hurtTimer <= 0f && sr != null) sr.color = Color.white;
        }
    }

    public void TakeDamage(int damage, float fromX)
    {
        if (isDead) return;

        health -= damage;
        if (health < 0) health = 0;
        hurtTimer = 0.25f;
        AudioManager.Play("hit");
        Effects.Hit(transform.position + Vector3.up * 1.1f);
        CameraFollow.Shake(0.06f, 0.1f);
        SpriteJuice juice = GetComponent<SpriteJuice>();
        if (juice != null) juice.Hit();

        if (rb != null && knockbackForce > 0f)
        {
            float dir = transform.position.x >= fromX ? 1f : -1f;
            rb.velocity = new Vector2(dir * knockbackForce, rb.velocity.y);
        }

        UpdateBar();
        if (OnDamaged != null) OnDamaged();

        if (health == 0)
            Die();
    }

    void Die()
    {
        isDead = true;
        if (healthBarRoot != null) healthBarRoot.SetActive(false);

        // stop colliding with the player, keep standing on the ground while the death pose shows
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            if (col.isTrigger) col.enabled = false;
        }
        if (rb != null) rb.velocity = Vector2.zero;

        if (OnDied != null) OnDied();

        // flowchart: "Enemy dead? -> Remove enemy"
        if (destroyOnDeath)
            Destroy(gameObject, 1.2f);
    }

    public void ResetHealth()
    {
        isDead = false;
        health = maxHealth;
        hurtTimer = 0f;
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
            col.enabled = true;
        if (healthBarRoot != null) healthBarRoot.SetActive(true);
        UpdateBar();
    }

    void UpdateBar()
    {
        if (healthBarFill == null) return;
        float t = maxHealth > 0 ? (float)health / maxHealth : 0f;
        Vector3 s = healthBarFill.localScale;
        s.x = barWidth * t;
        healthBarFill.localScale = s;
        // keep the bar anchored to its left side
        Vector3 p = healthBarFill.localPosition;
        p.x = -barWidth * (1f - t) * 0.5f;
        healthBarFill.localPosition = p;
    }
}
