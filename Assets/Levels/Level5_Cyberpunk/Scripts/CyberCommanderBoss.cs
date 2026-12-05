using System.Collections;
using UnityEngine;

// Boss of Level 5 - the Rogue Cyber Commander (GDD 3.1 + 5.1.5):
// "Dominant robotic commander with large armour. Fires stronger energy shots."
// "The boy must dodge energy volleys, approach between shots and attack during the firing cooldown."
//  * HP 250 (10 sword hits)
//  * VOLLEY: pink wind-up glow, then 3 aimed energy shots (-20 HP each). Then a long COOLDOWN: attack now!
//  * SHOCK: if the player is close, a short wind-up then an electric punch (-20 HP)
//  * under 50% HP (enraged): 5 shots in a fan, shorter cooldown, faster
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyHealth))]
public class CyberCommanderBoss : MonoBehaviour, IBoss
{
    [Header("Stats")]
    public int shotDamage = 20;
    public int shockDamage = 20;
    public int contactDamage = 10;
    public float moveSpeed = 2f;
    public float shockRange = 1.9f;
    public float volleyMinDistance = 3.5f;

    [Header("Timing")]
    public float volleyWindup = 0.9f;
    public float shotInterval = 0.28f;
    public float cooldown = 1.8f;           // the window to counter-attack
    public float shockWindup = 0.55f;

    [Header("References")]
    public GameObject shotPrefab;
    public Transform muzzle;                // gun position when facing right
    public Animator anim;
    public SpriteRenderer sr;
    public float arenaLeftX = 152f, arenaRightX = 174f;

    public bool IsActive { get; private set; }
    public bool Enraged { get { return hp != null && hp.health <= hp.maxHealth / 2; } }
    public int ShotsFired { get; private set; }

    private enum State { Idle, Approach, Volley, ShockWindup, Cooldown }
    private State state = State.Idle;
    private float timer;
    private Rigidbody2D rb;
    private EnemyHealth hp;
    private Transform player;
    private PlayerStats ps;
    private bool facingRight;
    private string currentAnim = "";
    private Vector3 startPos;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = GetComponent<EnemyHealth>();
        startPos = transform.position;
    }

    void Start()
    {
        ps = FindObjectOfType<PlayerStats>();
        if (ps != null) player = ps.transform;
        hp.OnDied += () =>
        {
            IsActive = false;
            StopAllCoroutines();
            LevelManager lm = FindObjectOfType<LevelManager>();
            if (lm != null) lm.BossDefeated();
        };
    }

    public void Activate()
    {
        IsActive = true;
        state = State.Cooldown;
        timer = 1.2f;
    }

    public void ResetBoss()
    {
        StopAllCoroutines();
        IsActive = false;
        state = State.Idle;
        transform.position = startPos;
        rb.velocity = Vector2.zero;
        hp.ResetHealth();
        gameObject.SetActive(true);
        if (sr != null) sr.color = Color.white;
        currentAnim = "";
    }

    void Update()
    {
        string dir = facingRight ? "Right" : "Left";
        if (hp.isDead) { rb.velocity = Vector2.zero; Play("Death_" + dir); return; }
        if (!IsActive || player == null || ps.isDead) { rb.velocity = new Vector2(0f, rb.velocity.y); Play("Idle_" + dir); return; }

        float dx = player.position.x - transform.position.x;
        timer -= Time.deltaTime;

        switch (state)
        {
            case State.Idle:
            case State.Approach:
                facingRight = dx > 0f;
                if (Mathf.Abs(dx) <= shockRange) { state = State.ShockWindup; timer = shockWindup; AudioManager.Play("charge"); break; }
                if (Mathf.Abs(dx) >= volleyMinDistance) { StartCoroutine(Volley()); break; }
                // too close for a volley, too far for a shock: step back to shooting distance
                float away = -Mathf.Sign(dx);
                float nx = transform.position.x + away * moveSpeed * Time.deltaTime;
                rb.velocity = new Vector2(nx > arenaLeftX && nx < arenaRightX ? away * moveSpeed : 0f, rb.velocity.y);
                if (rb.velocity.x == 0f) { StartCoroutine(Volley()); break; }
                Play("Walk_" + dir);
                break;

            case State.ShockWindup:
                rb.velocity = new Vector2(0f, rb.velocity.y);
                Play("Attack_" + dir);
                if (sr != null) sr.color = Color.Lerp(Color.white, new Color(0.4f, 0.9f, 1f), Mathf.PingPong(Time.time * 12f, 1f));
                if (timer <= 0f)
                {
                    if (sr != null) sr.color = Color.white;
                    if (Mathf.Abs(player.position.x - transform.position.x) <= shockRange + 0.4f && Mathf.Abs(player.position.y - transform.position.y) < 2f)
                        ps.TakeDamage(shockDamage, transform.position.x);
                    Effects.Spark(transform.position + new Vector3(facingRight ? 1f : -1f, 1f, 0f), new Color(0.4f, 0.95f, 1f), 10);
                    CameraFollow.Shake(0.12f, 0.2f);
                    AudioManager.Play("staff");
                    state = State.Cooldown;
                    timer = Enraged ? cooldown * 0.7f : cooldown;
                }
                break;

            case State.Volley:
                rb.velocity = new Vector2(0f, rb.velocity.y);
                break;

            case State.Cooldown:
                rb.velocity = new Vector2(0f, rb.velocity.y);
                if (sr != null) sr.color = Color.white;
                Play("Idle_" + dir);
                if (timer <= 0f) state = State.Approach;
                break;
        }
    }

    IEnumerator Volley()
    {
        state = State.Volley;
        rb.velocity = Vector2.zero;
        AudioManager.Play("charge");
        float w = Enraged ? volleyWindup * 0.75f : volleyWindup;
        for (float t = 0; t < w; t += Time.deltaTime)
        {
            facingRight = player.position.x > transform.position.x;
            Play("Attack_" + (facingRight ? "Right" : "Left"));
            if (sr != null) sr.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.85f), Mathf.PingPong(Time.time * 10f, 1f));
            yield return null;
        }
        if (sr != null) sr.color = Color.white;

        int shots = Enraged ? 5 : 3;
        for (int i = 0; i < shots; i++)
        {
            if (hp.isDead || ps.isDead) break;
            facingRight = player.position.x > transform.position.x;
            Vector3 from = transform.position + new Vector3(facingRight ? Mathf.Abs(muzzle.localPosition.x) : -Mathf.Abs(muzzle.localPosition.x), muzzle.localPosition.y, 0f);
            Vector2 aim = ((player.position + Vector3.up * 0.9f) - from).normalized;
            if (Enraged)
            {
                // fan: -20 .. +20 degrees around the aim
                float spread = Mathf.Lerp(-20f, 20f, shots == 1 ? 0.5f : (float)i / (shots - 1));
                aim = Quaternion.Euler(0f, 0f, spread) * aim;
            }
            GameObject s = Instantiate(shotPrefab, from, Quaternion.identity);
            Projectile p = s.GetComponent<Projectile>();
            if (p != null) { p.direction = aim; p.damage = shotDamage; }
            ShotsFired++;
            AudioManager.Play("laser");
            yield return new WaitForSeconds(Enraged ? shotInterval * 0.6f : shotInterval);
        }
        state = State.Cooldown;
        timer = Enraged ? cooldown * 0.7f : cooldown;
    }

    void Play(string s)
    {
        if (anim == null || currentAnim == s) return;
        anim.Play(s);
        currentAnim = s;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!IsActive || hp.isDead || !other.CompareTag("Player")) return;
        PlayerStats p = other.GetComponent<PlayerStats>();
        if (p != null) p.TakeDamage(contactDamage, transform.position.x);
    }
}
