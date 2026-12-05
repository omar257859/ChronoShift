using UnityEngine;

// Boss of Level 1 - the Cursed Pharaoh (GDD 3.1 + 5.1.1 + Level 1 flowchart)
//  * HP 200, each sword hit -25 (8 hits)
//  * "magical stick that makes gold laser": shoots a gold laser bolt from range
//  * staff strike at close range
//  * every boss hit: player -20 HP
//  * "The boy must move outside the staff range and counterattack after each strike":
//    after every attack the Pharaoh has a recovery period where he stands still.
//  * Under 50% HP he gets angry: moves faster, recovers faster and fires two bolts.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyHealth))]
public class CursedPharaohBoss : MonoBehaviour, IBoss
{
    [Header("Stats")]
    public int staffDamage = 20;          //flowchart: "Boss hit: player -20 HP"
    public int laserDamage = 20;
    public int contactDamage = 20;
    public float moveSpeed = 1.8f;
    public float staffRange = 2.0f;
    public float laserMinDistance = 4f;

    [Header("Timing (wind-up = warning, recovery = player's chance to attack)")]
    public float staffWindup = 0.7f;
    public float laserWindup = 0.9f;
    public float recoverTime = 1.3f;
    public float laserCooldown = 2.5f;

    [Header("References")]
    public GameObject laserPrefab;
    public Transform laserSpawnPoint;     //in front of the staff
    public Animator anim;
    public SpriteRenderer sr;
    public float arenaLeftX = 120f, arenaRightX = 140f;

    [HideInInspector] public bool isActive;
    public bool Enraged { get { return hp != null && hp.health <= hp.maxHealth / 2; } }

    private enum State { Idle, Approach, StaffWindup, LaserWindup, Recover }
    private State state = State.Idle;
    private float stateTimer, laserTimer;
    private int boltsLeft;
    private Rigidbody2D rb;
    private EnemyHealth hp;
    private Transform player;
    private PlayerStats playerStats;
    private bool facingRight = false;
    private string currentAnim = "";
    private Vector3 startPosition;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = GetComponent<EnemyHealth>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        startPosition = transform.position;
    }

    void Start()
    {
        playerStats = FindObjectOfType<PlayerStats>();
        if (playerStats != null) player = playerStats.transform;
        hp.OnDied += OnBossDied;
    }

    public void Activate()
    {
        isActive = true;
        state = State.Recover;      // short pause before the first attack
        stateTimer = 1.0f;
        laserTimer = 1.5f;
    }

    // Retry checkpoint: "HP: 100; boss: 200"
    public void ResetBoss()
    {
        isActive = false;
        state = State.Idle;
        transform.position = startPosition;
        rb.velocity = Vector2.zero;
        hp.ResetHealth();
        gameObject.SetActive(true);
        if (sr != null) sr.color = Color.white;
        currentAnim = "";
    }

    void Update()
    {
        string dir = facingRight ? "Right" : "Left";
        laserTimer -= Time.deltaTime;

        if (hp.isDead)
        {
            rb.velocity = Vector2.zero;
            if (sr != null) sr.color = Color.white;
            PlayAnim("Death_" + dir);
            return;
        }

        if (!isActive || player == null || playerStats.isDead)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            PlayAnim("Idle_" + dir);
            return;
        }

        float dx = player.position.x - transform.position.x;
        float speed = Enraged ? moveSpeed * 1.5f : moveSpeed;

        switch (state)
        {
            case State.Idle:
            case State.Approach:
                facingRight = dx > 0f;
                if (Mathf.Abs(dx) <= staffRange)
                {
                    StartWindup(State.StaffWindup, staffWindup);
                }
                else if (Mathf.Abs(dx) >= laserMinDistance && laserTimer <= 0f)
                {
                    boltsLeft = Enraged ? 2 : 1;
                    StartWindup(State.LaserWindup, laserWindup);
                }
                else
                {
                    float nextX = transform.position.x + Mathf.Sign(dx) * speed * Time.deltaTime;
                    if (nextX > arenaLeftX && nextX < arenaRightX)
                        rb.velocity = new Vector2(Mathf.Sign(dx) * speed, rb.velocity.y);
                    else
                        rb.velocity = new Vector2(0f, rb.velocity.y);
                    PlayAnim("Walk_" + (facingRight ? "Right" : "Left"));
                }
                break;

            case State.StaffWindup:
            case State.LaserWindup:
                rb.velocity = new Vector2(0f, rb.velocity.y);
                stateTimer -= Time.deltaTime;
                PlayAnim("Attack_" + dir);
                // golden warning flash = "the staff is charging"
                if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.2f), Mathf.PingPong(Time.time * 10f, 1f));
                if (stateTimer <= 0f)
                {
                    if (state == State.StaffWindup) StaffStrike();
                    else FireLaser();
                }
                break;

            case State.Recover:
                rb.velocity = new Vector2(0f, rb.velocity.y);
                if (sr != null) sr.color = Color.white;
                stateTimer -= Time.deltaTime;
                PlayAnim("Idle_" + dir);
                if (stateTimer <= 0f) state = State.Approach;
                break;
        }
    }

    void StartWindup(State windupState, float time)
    {
        state = windupState;
        stateTimer = time;
        rb.velocity = new Vector2(0f, rb.velocity.y);
        AudioManager.Play("charge");
    }

    void StaffStrike()
    {
        AudioManager.Play("staff");
        CameraFollow.Shake(0.1f, 0.15f);
        float dx = player.position.x - transform.position.x;
        float dy = player.position.y - transform.position.y;
        bool inFront = facingRight ? dx > -0.3f : dx < 0.3f;
        if (inFront && Mathf.Abs(dx) <= staffRange + 0.4f && Mathf.Abs(dy) < 2f)
            playerStats.TakeDamage(staffDamage, transform.position.x);
        EnterRecover();
    }

    void FireLaser()
    {
        if (laserPrefab != null)
        {
            Vector3 spawn = laserSpawnPoint != null ? laserSpawnPoint.position : transform.position + Vector3.up;
            // the spawn point is set up for facing right, mirror it when facing left
            if (laserSpawnPoint != null)
            {
                float offsetX = Mathf.Abs(laserSpawnPoint.localPosition.x);
                spawn = transform.position + new Vector3(facingRight ? offsetX : -offsetX, laserSpawnPoint.localPosition.y, 0f);
            }
            GameObject bolt = Instantiate(laserPrefab, spawn, Quaternion.identity);
            Projectile p = bolt.GetComponent<Projectile>();
            if (p != null)
            {
                p.direction = facingRight ? Vector2.right : Vector2.left;
                p.damage = laserDamage;
            }
            AudioManager.Play("laser");
        }

        boltsLeft--;
        if (boltsLeft > 0)
        {
            // enraged: second bolt shortly after the first one
            state = State.LaserWindup;
            stateTimer = 0.45f;
            return;
        }

        laserTimer = laserCooldown;
        EnterRecover();
    }

    void EnterRecover()
    {
        state = State.Recover;
        stateTimer = Enraged ? recoverTime * 0.7f : recoverTime;
        if (sr != null) sr.color = Color.white;
    }

    void OnBossDied()
    {
        isActive = false;
        LevelManager lm = FindObjectOfType<LevelManager>();
        if (lm != null) lm.BossDefeated();
    }

    // touching the Pharaoh hurts (trigger collider on a child)
    void OnTriggerStay2D(Collider2D other)
    {
        if (!isActive || hp.isDead) return;
        if (other.CompareTag("Player"))
        {
            PlayerStats ps = other.GetComponent<PlayerStats>();
            if (ps != null) ps.TakeDamage(contactDamage, transform.position.x);
        }
    }

    void PlayAnim(string stateName)
    {
        if (anim == null || currentAnim == stateName) return;
        anim.Play(stateName);
        currentAnim = stateName;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up, staffRange);
    }
}
