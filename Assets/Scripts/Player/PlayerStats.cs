using UnityEngine;

// Based on Lab 6 (Exercise #18), extended for ChronoShift.
// Level 1 flowchart: player starts with HP 100, enemy hit -10, trap hit -15, boss hit -20,
// dodge = 0 damage, falling = dead. There are no lives: the player has unlimited retries (GDD 4.1.3).
public class PlayerStats : MonoBehaviour
{
    public int maxHealth = 100;
    public int health = 100;
    public bool isDead = false;

    private float flickerTime = 0f;
    public float flickerDuration = 0.1f;

    public SpriteRenderer sr;

    public bool isImmune = false;
    private float immunityTime = 0f;
    public float immunityDuration = 1.0f;

    public Vector2 knockback = new Vector2(5f, 6f);

    [HideInInspector] public bool godMode;     // only used by the automatic test
    [HideInInspector] public int dodgedHits;   // how many hits were avoided by dodging

    private PlayerController controller;
    private Rigidbody2D rb;

    void Start()
    {
        controller = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody2D>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        health = maxHealth;
    }

    void Update()
    {
        if (isImmune == true)
        {
            SpriteFlicker();
            immunityTime = immunityTime + Time.deltaTime;
            if (immunityTime >= immunityDuration)
            {
                isImmune = false;
                sr.enabled = true;
            }
        }
    }

    void SpriteFlicker()
    {
        if (flickerTime < flickerDuration)
        {
            flickerTime = flickerTime + Time.deltaTime;
        }
        else if (flickerTime >= flickerDuration)
        {
            sr.enabled = !(sr.enabled);
            flickerTime = 0;
        }
    }

    // sourceX = x position of whatever hit the player (used for the knock-back direction)
    public void TakeDamage(int damage, float sourceX)
    {
        if (isDead || isImmune)
            return;

        if (controller != null && controller.IsDodging)
        {
            dodgedHits++;          // flowchart: "Dodge: 0 damage"
            return;
        }

        if (!godMode)
            health = health - damage;
        if (health < 0)
            health = 0;

        Debug.Log("Player Health:" + health.ToString());
        AudioManager.Play("hurt");
        CameraFollow.Shake(0.15f, 0.2f);

        // knock-back away from the damage source
        float dir = transform.position.x >= sourceX ? 1f : -1f;
        rb.velocity = new Vector2(dir * knockback.x, knockback.y);
        if (controller != null) controller.hurtTimer = 0.3f;

        if (health == 0)
        {
            Die(false);
        }
        else
        {
            isImmune = true;
            immunityTime = 0f;
        }
    }

    // Called by DeadlyDrop when the player falls into a pit
    public void FallDeath()
    {
        if (isDead) return;
        health = 0;
        Die(true);
    }

    void Die(bool fell)
    {
        isDead = true;
        isImmune = false;
        sr.enabled = true;
        AudioManager.Play("death");
        if (fell)
            rb.velocity = Vector2.zero;
        else
            rb.velocity = new Vector2(0f, rb.velocity.y);

        LevelManager lm = FindObjectOfType<LevelManager>();
        if (lm != null) lm.PlayerDied(fell);
    }

    // Checkpoints and retries restore the full health (HP 100)
    public void RestoreFullHealth()
    {
        health = maxHealth;
    }

    public void Revive()
    {
        isDead = false;
        isImmune = false;
        immunityTime = 0f;
        sr.enabled = true;
        health = maxHealth;
        if (controller != null) controller.ResetState();
    }
}
