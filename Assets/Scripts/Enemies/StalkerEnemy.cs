using UnityEngine;

// The Cursed Mummy: an enemy that HUNTS the player through the whole level until the player kills it.
//  * waits under the sand until the player passes activateX, then rises
//  * no patrol limits: always walks towards the player, jumps over walls and up to higher ground
//  * if the player gets too far away, or it falls into a pit, it sinks into the sand
//    and rises again a few steps BEHIND the player
//  * it hides under the sand during the boss fight, and comes back after it
//  * only stops when its health reaches 0 (3 sword hits)
public class StalkerEnemy : EnemyController
{
    [Header("Hunter")]
    public float activateX = 22f;          // starts hunting when the player passes this x
    public float maxDistance = 11f;        // farther than this -> burrow and re-appear behind the player
    public float emergeBehind = 6f;        // how far behind the player it rises
    public float underGroundTime = 1.4f;
    public float jumpVelocity = 11f;
    public LayerMask groundMask;
    [TextArea] public string appearMessage = "A CURSED MUMMY rises from the sand!\nIt will hunt you until you destroy it (3 sword hits).";

    private enum Phase { Waiting, Rising, Hunting, Sinking, Underground }
    private Phase phase = Phase.Waiting;
    private float phaseTimer;
    private Vector3 riseTarget;
    private bool announced;
    private LevelManager lm;
    private PlayerController pc;

    public bool IsHunting { get { return phase == Phase.Hunting; } }
    public bool IsUnderground { get { return phase == Phase.Waiting || phase == Phase.Underground; } }

    protected override void Start()
    {
        base.Start();
        lm = FindObjectOfType<LevelManager>();
        pc = FindObjectOfType<PlayerController>();
        SetVisible(false);
    }

    void SetVisible(bool visible)
    {
        // body, aura and eyes (the health bar is handled below)
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>(true))
            if (hp.healthBarRoot == null || !r.transform.IsChildOf(hp.healthBarRoot.transform)) r.enabled = visible;
        rb.simulated = visible && phase == Phase.Hunting;
        if (hp.healthBarRoot != null) hp.healthBarRoot.SetActive(visible && !hp.isDead);
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = visible;
    }

    protected override void Update()
    {
        if (player == null || hp.isDead) { if (hp.isDead) base.Update(); return; }

        bool bossFight = lm != null && lm.BossFightStarted && !lm.BossDefeatedFlag;
        cooldownTimer -= Time.deltaTime;

        switch (phase)
        {
            case Phase.Waiting:
                if (player.position.x >= activateX) Emerge(true);
                break;

            case Phase.Rising:
                phaseTimer -= Time.deltaTime;
                transform.position = Vector3.Lerp(riseTarget + Vector3.down * 2.3f, riseTarget, 1f - Mathf.Clamp01(phaseTimer / 0.8f));
                if (Random.value < 0.3f) Effects.Dust(riseTarget, 1, 0.4f);
                PlayAnim("Idle_" + (facingRight ? "Right" : "Left"));
                if (phaseTimer <= 0f)
                {
                    transform.position = riseTarget;
                    phase = Phase.Hunting;
                    state = State.Chase;
                    rb.simulated = true;
                    rb.velocity = Vector2.zero;
                }
                break;

            case Phase.Hunting:
                if (bossFight || Mathf.Abs(player.position.x - transform.position.x) > maxDistance || transform.position.y < -1.5f)
                {
                    Sink();
                    break;
                }
                Hunt();
                break;

            case Phase.Sinking:
                phaseTimer -= Time.deltaTime;
                transform.position += Vector3.down * 3f * Time.deltaTime;
                if (phaseTimer <= 0f)
                {
                    phase = Phase.Underground;
                    phaseTimer = underGroundTime;
                    SetVisible(false);
                }
                break;

            case Phase.Underground:
                phaseTimer -= Time.deltaTime;
                if (phaseTimer <= 0f && !bossFight && !playerStats.isDead) Emerge(false);
                break;
        }
    }

    // chase without limits, attack with the normal wind-up / recovery of EnemyController
    void Hunt()
    {
        string dir = facingRight ? "Right" : "Left";
        if (hp.hurtTimer > 0f) { PlayAnim("Hurt_" + dir); return; }

        float dx = player.position.x - transform.position.x;
        float dy = player.position.y - transform.position.y;

        if (state == State.Windup || state == State.Recover)
        {
            base.Update();          // EnemyController handles wind-up flash, hit and recovery
            return;
        }

        facingRight = dx > 0f;
        if (playerStats.isDead) { Stop(); PlayAnim("Idle_" + dir); return; }

        if (Mathf.Abs(dx) <= attackRange && Mathf.Abs(dy) < 1.5f && cooldownTimer <= 0f)
        {
            StartAttack();
            return;
        }

        rb.velocity = new Vector2(Mathf.Sign(dx) * chaseSpeed, rb.velocity.y);
        PlayAnim("Walk_" + (facingRight ? "Right" : "Left"));

        // jump over walls / up to the player
        bool grounded = Physics2D.Raycast(transform.position + Vector3.up * 0.1f, Vector2.down, 0.3f, groundMask);
        Vector2 ahead = new Vector2(facingRight ? 1f : -1f, 0f);
        bool wall = Physics2D.Raycast(transform.position + Vector3.up * 0.5f, ahead, 0.7f, groundMask);
        bool playerAbove = dy > 1.2f && Mathf.Abs(dx) < 4f;
        if (grounded && (wall || playerAbove))
            rb.velocity = new Vector2(rb.velocity.x, jumpVelocity);
    }

    void Sink()
    {
        phase = Phase.Sinking;
        phaseTimer = 0.6f;
        rb.simulated = false;
        state = State.Patrol;
        if (sr != null) sr.color = Color.white;
        Effects.Dust(transform.position, 4, 0.5f);
    }

    // public so DeadlyDrop can send it back under the sand instead of destroying it
    public void FellIntoPit()
    {
        if (phase == Phase.Hunting) Sink();
    }

    void Emerge(bool first)
    {
        Vector3 spot;
        if (first)
            spot = FindGround(transform.position.x, transform.position.y);
        else
        {
            float behind = pc != null && pc.facingRight ? -1f : 1f;
            spot = FindGround(player.position.x + behind * emergeBehind, player.position.y);
            if (float.IsNaN(spot.x)) spot = FindGround(player.position.x - behind * emergeBehind, player.position.y);
        }
        if (float.IsNaN(spot.x)) { phaseTimer = 0.5f; return; }   // no ground here, try again soon

        riseTarget = spot;
        phase = Phase.Rising;
        phaseTimer = 0.8f;
        facingRight = player.position.x > spot.x;
        transform.position = spot + Vector3.down * 2.3f;
        SetVisible(true);
        rb.simulated = false;
        AudioManager.PlayFor("mummy", 2.5f);
        CameraFollow.Shake(0.08f, 0.3f);

        if (!announced && UIManager.Instance != null)
        {
            announced = true;
            UIManager.Instance.ShowMessage(appearMessage, 4f);
        }
    }

    // ground point near x (tries a few positions around it), NaN if none
    Vector3 FindGround(float x, float nearY)
    {
        float[] offsets = { 0f, 1f, -1f, 2f, -2f, 3f, -3f };
        foreach (float o in offsets)
        {
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(x + o, nearY + 4f), Vector2.down, 9f, groundMask);
            if (hit.collider != null && !hit.collider.isTrigger && hit.point.y > -1f)
                return new Vector3(x + o, hit.point.y + 0.05f, 0f);
        }
        return new Vector3(float.NaN, 0f, 0f);
    }
}
