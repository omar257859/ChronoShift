using UnityEngine;

// Security Drone (GDD 3.1, Cyberpunk): "Mechanical floating unit with a bright sensor.
// Stops at firing distance and launches energy projectiles."
//  * hovers (no gravity), patrols between two x positions
//  * when it sees the player: moves to ~5 units from him, stops, flashes red (wind-up) and fires
//    an energy shot AIMED at the player (-10 HP). Then it cools down: that is the moment to hit it.
//  * HP 50 = 2 sword hits (jump to reach it). When it dies it falls to the ground.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyHealth))]
public class SecurityDrone : MonoBehaviour
{
    public float patrolLeftX = -3f, patrolRightX = 3f;
    public float speed = 2.2f;
    public float hoverY = 1.9f;            // height of the drone above the ground (world y)
    public float detectRange = 9f;
    public float keepDistance = 5f;
    public float windup = 0.6f;
    public float cooldown = 1.8f;
    public int damage = 10;
    public GameObject shotPrefab;
    public Animator anim;
    public SpriteRenderer sr;

    private Rigidbody2D rb;
    private EnemyHealth hp;
    private Transform player;
    private PlayerStats ps;
    private bool facingRight;
    private bool movingRight = true;
    private float timer;
    private bool winding;
    private string currentAnim = "";

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = GetComponent<EnemyHealth>();
        rb.gravityScale = 0f;
        ps = FindObjectOfType<PlayerStats>();
        if (ps != null) player = ps.transform;
        hp.OnDied += () => { rb.gravityScale = 3f; if (sr != null) sr.color = Color.white; };
        timer = cooldown * 0.5f;
    }

    void Update()
    {
        string dir = facingRight ? "Right" : "Left";
        if (hp.isDead) { Play("Death_" + dir); return; }
        if (hp.hurtTimer > 0f) { Play("Hurt_" + dir); winding = false; return; }
        timer -= Time.deltaTime;

        float dx = player != null ? player.position.x - transform.position.x : 999f;
        bool sees = player != null && !ps.isDead && Mathf.Abs(dx) < detectRange
                    && player.position.x > patrolLeftX - 4f && player.position.x < patrolRightX + 4f;

        Vector2 vel = Vector2.zero;
        if (winding)
        {
            facingRight = dx > 0f;
            Play("Attack_" + (facingRight ? "Right" : "Left"));
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), Mathf.PingPong(Time.time * 10f, 1f));
            if (timer <= 0f) Fire();
        }
        else if (sees)
        {
            facingRight = dx > 0f;
            // stay keepDistance away from the player, on the side where the drone already is
            float wantX = player.position.x - Mathf.Sign(dx) * keepDistance;
            wantX = Mathf.Clamp(wantX, patrolLeftX - 3f, patrolRightX + 3f);
            float mx = wantX - transform.position.x;
            if (Mathf.Abs(mx) > 0.3f) vel.x = Mathf.Sign(mx) * speed;
            if (timer <= 0f && Mathf.Abs(mx) < 1.5f) { winding = true; timer = windup; AudioManager.Play("charge"); }
            Play((Mathf.Abs(vel.x) > 0.1f ? "Walk_" : "Idle_") + (facingRight ? "Right" : "Left"));
        }
        else
        {
            if (transform.position.x >= patrolRightX) movingRight = false;
            if (transform.position.x <= patrolLeftX) movingRight = true;
            facingRight = movingRight;
            vel.x = (movingRight ? 1f : -1f) * speed * 0.6f;
            Play("Walk_" + (facingRight ? "Right" : "Left"));
        }

        // hover with a small bob
        float wantY = hoverY + Mathf.Sin(Time.time * 3f) * 0.12f;
        vel.y = (wantY - transform.position.y) * 4f;
        rb.velocity = vel;
    }

    void Fire()
    {
        winding = false;
        timer = cooldown;
        sr.color = Color.white;
        if (shotPrefab == null || player == null) return;
        Vector3 from = transform.position + new Vector3(facingRight ? 0.6f : -0.6f, 0.1f, 0f);
        Vector2 aim = (player.position + Vector3.up * 0.9f) - from;
        GameObject shot = Instantiate(shotPrefab, from, Quaternion.identity);
        Projectile p = shot.GetComponent<Projectile>();
        if (p != null) { p.direction = aim.normalized; p.damage = damage; }
        AudioManager.Play("laser");
    }

    void Play(string state)
    {
        if (anim == null || currentAnim == state) return;
        anim.Play(state);
        currentAnim = state;
    }

    // touching the drone hurts a little
    void OnTriggerStay2D(Collider2D other)
    {
        if (hp.isDead || !other.CompareTag("Player")) return;
        PlayerStats p = other.GetComponent<PlayerStats>();
        if (p != null) p.TakeDamage(damage, transform.position.x);
    }
}
