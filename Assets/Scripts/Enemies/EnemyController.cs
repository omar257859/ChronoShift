using UnityEngine;

// Lab 6 (Exercise #19) - super class for all enemies, extended for ChronoShift.
// Enemies patrol between two points, react when the player comes close, and
// attack with a short wind-up (so the player can read and dodge the attack).
// The Mummy and the Desert Scorpion inherit from this class.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyHealth))]
public class EnemyController : MonoBehaviour
{
    [Header("Movement")]
    public float maxSpeed = 2f;
    public float chaseSpeed = 3f;
    public float patrolLeftX = -2f;      //world x where the patrol turns around
    public float patrolRightX = 2f;
    public bool chasePlayer = true;
    public float detectRange = 6f;       //"Enemies react when the player approaches" (GDD 4.1.4)

    [Header("Attack")]
    public int damage = 10;              //flowchart: "Enemy hit: player -10 HP"
    public float attackRange = 1.3f;
    public float attackWindup = 0.4f;    //time between "raising the arm" and the hit
    public float attackRecovery = 0.6f;  //recovery period = the player's chance to strike back
    public float attackCooldown = 1.0f;
    public bool contactDamage = true;    //touching the enemy also hurts

    [Header("Animation")]
    public Animator anim;
    public SpriteRenderer sr;

    protected Rigidbody2D rb;
    protected EnemyHealth hp;
    protected Transform player;
    protected PlayerStats playerStats;
    protected bool facingRight = false;
    protected bool movingRight = false;

    protected enum State { Patrol, Chase, Windup, Recover }
    protected State state = State.Patrol;
    protected float stateTimer;
    protected float cooldownTimer;
    private string currentAnim = "";

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = GetComponent<EnemyHealth>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        PlayerStats ps = FindObjectOfType<PlayerStats>();
        if (ps != null) { playerStats = ps; player = ps.transform; }
    }

    // kept from Lab 6: turn around
    public void Flip()
    {
        movingRight = !movingRight;
    }

    protected virtual void Update()
    {
        cooldownTimer -= Time.deltaTime;
        string dir = facingRight ? "Right" : "Left";

        if (hp.isDead)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            PlayAnim("Death_" + dir);
            return;
        }

        if (hp.hurtTimer > 0f)
        {
            // hurt: interrupt the attack
            state = State.Recover;
            stateTimer = Mathf.Max(stateTimer, 0.3f);
            PlayAnim("Hurt_" + dir);
            return;
        }

        float dx = player != null ? player.position.x - transform.position.x : 999f;
        float dy = player != null ? player.position.y - transform.position.y : 999f;
        bool playerAlive = playerStats != null && !playerStats.isDead;
        bool playerNear = playerAlive && Mathf.Abs(dx) < detectRange && Mathf.Abs(dy) < 2.5f
                          && player.position.x > patrolLeftX - 2f && player.position.x < patrolRightX + 2f;

        switch (state)
        {
            case State.Patrol:
            case State.Chase:
                if (chasePlayer && playerNear)
                {
                    state = State.Chase;
                    facingRight = dx > 0f;
                    if (Mathf.Abs(dx) <= attackRange && Mathf.Abs(dy) < 1.5f && cooldownTimer <= 0f)
                    {
                        StartAttack();
                    }
                    else if (Mathf.Abs(dx) > attackRange * 0.7f)
                    {
                        MoveTowards(dx > 0f ? 1f : -1f, chaseSpeed);
                        PlayAnim("Walk_" + (facingRight ? "Right" : "Left"));
                    }
                    else
                    {
                        Stop();
                        PlayAnim("Idle_" + (facingRight ? "Right" : "Left"));
                    }
                }
                else
                {
                    state = State.Patrol;
                    Patrol();
                }
                break;

            case State.Windup:
                Stop();
                stateTimer -= Time.deltaTime;
                PlayAnim("Attack_" + dir);
                // flash before the hit so the player can react
                if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.55f), Mathf.PingPong(Time.time * 8f, 1f));
                if (stateTimer <= 0f)
                {
                    if (sr != null) sr.color = Color.white;
                    DoAttackHit();
                    state = State.Recover;
                    stateTimer = attackRecovery;
                    cooldownTimer = attackCooldown;
                }
                break;

            case State.Recover:
                Stop();
                if (sr != null) sr.color = Color.white;
                stateTimer -= Time.deltaTime;
                PlayAnim("Idle_" + dir);
                if (stateTimer <= 0f) state = State.Patrol;
                break;
        }
    }

    protected virtual void Patrol()
    {
        if (transform.position.x >= patrolRightX) movingRight = false;
        if (transform.position.x <= patrolLeftX) movingRight = true;
        facingRight = movingRight;
        MoveTowards(movingRight ? 1f : -1f, maxSpeed);
        PlayAnim("Walk_" + (facingRight ? "Right" : "Left"));
    }

    protected void MoveTowards(float direction, float speed)
    {
        // never leave the patrol area (so enemies do not fall into pits)
        if (direction > 0f && transform.position.x >= patrolRightX + 1.5f) { Stop(); return; }
        if (direction < 0f && transform.position.x <= patrolLeftX - 1.5f) { Stop(); return; }
        rb.velocity = new Vector2(direction * speed, rb.velocity.y);
    }

    protected void Stop()
    {
        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    protected virtual void StartAttack()
    {
        state = State.Windup;
        stateTimer = attackWindup;
        Stop();
    }

    // the actual hit, after the wind-up
    protected virtual void DoAttackHit()
    {
        if (player == null || playerStats == null) return;
        float dx = player.position.x - transform.position.x;
        float dy = player.position.y - transform.position.y;
        bool inFront = facingRight ? dx > -0.2f : dx < 0.2f;
        if (inFront && Mathf.Abs(dx) <= attackRange + 0.3f && Mathf.Abs(dy) < 1.6f)
            playerStats.TakeDamage(damage, transform.position.x);
    }

    // Lab 6: touching the enemy hurts the player (the trigger collider is on a child object)
    protected virtual void OnTriggerStay2D(Collider2D other)
    {
        if (!contactDamage || hp == null || hp.isDead) return;
        if (other.CompareTag("Player"))
        {
            PlayerStats ps = other.GetComponent<PlayerStats>();
            if (ps != null) ps.TakeDamage(damage, transform.position.x);
        }
        else if (other.CompareTag("Wall"))
        {
            Flip();
        }
    }

    protected void PlayAnim(string stateName)
    {
        if (anim == null || currentAnim == stateName) return;
        anim.Play(stateName);
        currentAnim = stateName;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(patrolLeftX, transform.position.y + 0.2f), new Vector3(patrolRightX, transform.position.y + 0.2f));
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, detectRange);
    }
}
