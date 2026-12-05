using System.Collections.Generic;
using UnityEngine;

// Based on Lab 2 (Exercise #06) + Lab 3 (Exercises #08, #09), extended for ChronoShift:
// run, jump, sword attack (enemy -25 HP) and dodge (0 damage while dodging) - see Level 1 flowchart.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement (Lab 2)")]
    public float moveSpeed = 6f;              //how fast the character moves
    public float jumpHeight = 12f;            //the jump velocity
    public KeyCode Spacebar = KeyCode.Space;  //jump button
    public KeyCode L = KeyCode.LeftArrow;     //left movement button
    public KeyCode R = KeyCode.RightArrow;    //right movement button
    public KeyCode AltL = KeyCode.A;          //second left button
    public KeyCode AltR = KeyCode.D;          //second right button
    public KeyCode AltJump = KeyCode.W;       //second jump button

    [Header("Ground check (Lab 2)")]
    public Transform groundCheck;             //an invisible point at the player's feet
    public float groundCheckRadius = 0.2f;    //how big the circle around the player's feet is
    public LayerMask whatIsGround;            //what is considered ground
    private bool grounded;                    //is the character standing on solid ground?
    private float coyoteTimer;                //small grace time to jump right after leaving a ledge

    [Header("Sword attack")]
    public KeyCode AttackKey = KeyCode.X;
    public KeyCode AltAttackKey = KeyCode.J;
    public int attackDamage = 25;             //flowchart: "Attack: enemy -25 HP"
    public Vector2 attackBoxSize = new Vector2(1.7f, 1.6f);
    public float attackReach = 0.95f;         //how far in front of the player the hit box is
    public float attackCooldown = 0.4f;
    private float attackCooldownTimer;
    private float attackAnimTimer;

    [Header("Dodge")]
    public KeyCode DodgeKey = KeyCode.LeftShift;
    public KeyCode AltDodgeKey = KeyCode.K;
    public float dodgeSpeed = 11f;
    public float dodgeDuration = 0.3f;        //flowchart: "Dodge: 0 damage"
    public float dodgeCooldown = 0.8f;
    private float dodgeTimer;
    private float dodgeCooldownTimer;

    [Header("Animation (Lab 3)")]
    public Animator anim;                     //the Animator on the "Visual" child
    public SpriteRenderer sr;
    public bool facingRight = true;
    private string currentAnim = "";

    [HideInInspector] public float hurtTimer; //set by PlayerStats when the player is hit
    [HideInInspector] public bool inputLocked; //used by cut-scenes / level complete

    // Simulated buttons used only by the AutoTest script (automatic play test)
    [HideInInspector] public bool botControl;
    [HideInInspector] public float botMove;
    [HideInInspector] public bool botJump, botAttack, botDodge, botJumpHeld;

    private Rigidbody2D rb;
    private PlayerStats stats;

    // "game feel": the supplied run cycle has only 2 poses, so the code adds
    // a small bounce while running, stretch when jumping, squash when landing and dust.
    private Transform visual;
    private Vector3 visualBasePos, visualBaseScale;
    private Vector2 squash = Vector2.one;     //current squash/stretch (1,1 = normal)
    private bool wasGrounded = true;
    private float dustTimer;
    private float airTime;
    private float ghostTimer;
    private float attackHitTimer = -1f;       // sword wind-up: the hit lands a moment after the key press

    public bool IsGrounded { get { return grounded; } }
    public bool IsDodging { get { return dodgeTimer > 0f; } }
    public bool IsAttacking { get { return attackAnimTimer > 0f; } }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<PlayerStats>();
        // never let the physics body "sleep": a trap that switches ON under a player who stands still
        // (electric spikes, laser gates) must still detect him
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        if (anim == null) anim = GetComponentInChildren<Animator>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        visual = anim.transform;
        visualBasePos = visual.localPosition;
        visualBaseScale = visual.localScale;
    }

    // bounce + squash & stretch + dust (only changes the picture, not the physics)
    void LateUpdate()
    {
        if (visual == null) return;
        bool running = grounded && Mathf.Abs(rb.velocity.x) > 0.5f && dodgeTimer <= 0f;

        if (!grounded) airTime += Time.deltaTime;
        if (grounded && !wasGrounded && airTime > 0.12f)
        {
            squash = new Vector2(1.18f, 0.82f);              // landing squash
            Effects.Dust(transform.position, 4, 0.45f);
        }
        if (grounded) airTime = 0f;
        wasGrounded = grounded;

        if (running)
        {
            dustTimer -= Time.deltaTime;
            if (dustTimer <= 0f) { Effects.Dust(transform.position, 1, 0.3f); dustTimer = 0.18f; }
        }

        // afterimages while dodging
        if (dodgeTimer > 0f)
        {
            ghostTimer -= Time.deltaTime;
            if (ghostTimer <= 0f) { Effects.Ghost(sr, visual.position, visual.lossyScale); ghostTimer = 0.04f; }
        }

        squash = Vector2.Lerp(squash, Vector2.one, Time.deltaTime * 12f);
        float bob = running ? Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 0.07f : 0f;
        float tilt = running ? (facingRight ? -4f : 4f) : 0f;
        bool idle = grounded && !running && attackAnimTimer <= 0f && hurtTimer <= 0f && (stats == null || !stats.isDead);
        float breath = idle ? Mathf.Sin(Time.time * 2.6f) * 0.018f : 0f;          // breathing while standing
        if (!grounded) tilt = Mathf.Clamp(-rb.velocity.x * 0.6f, -6f, 6f);         // lean into the jump

        visual.localPosition = visualBasePos + new Vector3(0f, bob, 0f);
        visual.localScale = new Vector3(visualBaseScale.x * squash.x, visualBaseScale.y * (squash.y + breath), 1f);
        visual.localRotation = Quaternion.Lerp(visual.localRotation, Quaternion.Euler(0f, 0f, tilt), Time.deltaTime * 10f);
    }

    bool CanControl()
    {
        if (inputLocked || Time.timeScale == 0f) return false;
        if (stats != null && stats.isDead) return false;
        if (UIManager.Instance != null && UIManager.Instance.BlocksGameplayInput()) return false;
        return true;
    }

    void Update()
    {
        // timers
        attackCooldownTimer -= Time.deltaTime;
        attackAnimTimer -= Time.deltaTime;
        dodgeCooldownTimer -= Time.deltaTime;
        hurtTimer -= Time.deltaTime;
        coyoteTimer = grounded ? 0.1f : coyoteTimer - Time.deltaTime;
        if (attackHitTimer >= 0f)
        {
            attackHitTimer -= Time.deltaTime;
            if (attackHitTimer < 0f && (stats == null || !stats.isDead)) AttackHit();
        }

        bool control = CanControl();

        // ---- read the keyboard (or the AutoTest bot) ----
        float move = 0f;
        bool jumpPressed = false, jumpHeld = false, attackPressed = false, dodgePressed = false;
        if (control)
        {
            if (botControl)
            {
                move = botMove;
                jumpPressed = botJump; jumpHeld = botJumpHeld || botJump;
                attackPressed = botAttack; dodgePressed = botDodge;
                botJump = botAttack = botDodge = false;
            }
            else
            {
                if (Input.GetKey(L) || Input.GetKey(AltL)) move -= 1f;
                if (Input.GetKey(R) || Input.GetKey(AltR)) move += 1f;
                jumpPressed = Input.GetKeyDown(Spacebar) || Input.GetKeyDown(AltJump) || Input.GetKeyDown(KeyCode.UpArrow);
                jumpHeld = Input.GetKey(Spacebar) || Input.GetKey(AltJump) || Input.GetKey(KeyCode.UpArrow);
                attackPressed = Input.GetKeyDown(AttackKey) || Input.GetKeyDown(AltAttackKey);
                dodgePressed = Input.GetKeyDown(DodgeKey) || Input.GetKeyDown(AltDodgeKey);
            }
        }

        if (dodgeTimer > 0f)
        {
            // while dodging the player dashes forward and cannot be damaged
            dodgeTimer -= Time.deltaTime;
            rb.velocity = new Vector2((facingRight ? 1f : -1f) * dodgeSpeed, rb.velocity.y);
        }
        else if (hurtTimer > 0f)
        {
            // knock-back from PlayerStats is playing, do not override the velocity
        }
        else if (control)
        {
            // Lab 2: horizontal movement without disrupting the jump
            rb.velocity = new Vector2(move * moveSpeed, rb.velocity.y);
            if (move > 0.01f) facingRight = true;
            if (move < -0.01f) facingRight = false;

            if (jumpPressed && coyoteTimer > 0f)
                Jump();

            // short hop when the jump button is released early
            if (!jumpHeld && rb.velocity.y > jumpHeight * 0.5f && !grounded)
                rb.velocity = new Vector2(rb.velocity.x, jumpHeight * 0.5f);

            if (attackPressed && attackCooldownTimer <= 0f)
                Attack();

            if (dodgePressed && dodgeCooldownTimer <= 0f)
                Dodge();
        }
        else if (stats == null || !stats.isDead)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        UpdateAnimation();
    }

    void FixedUpdate()
    {
        //Lab 2: when is the character standing on the ground?
        grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround);
    }

    void Jump()
    {
        rb.velocity = new Vector2(rb.velocity.x, jumpHeight);
        coyoteTimer = 0f;
        squash = new Vector2(0.85f, 1.15f);   // stretch when taking off
        Effects.Dust(transform.position, 3, 0.35f);
        AudioManager.Play("jump");
    }

    void Dodge()
    {
        dodgeTimer = dodgeDuration;
        dodgeCooldownTimer = dodgeCooldown;
        squash = new Vector2(1.25f, 0.8f);
        Effects.Dust(transform.position, 3, 0.4f);
        AudioManager.Play("dodge");
    }

    // Sword attack: every enemy inside the box in front of the player loses attackDamage HP
    // Two animation poses: wind-up (sword raised, 0.07 s) then the strike, when the hit lands.
    void Attack()
    {
        attackCooldownTimer = attackCooldown;
        attackAnimTimer = 0.32f;
        attackHitTimer = 0.07f;
    }

    void AttackHit()
    {
        AudioManager.Play("sword");
        Vector2 center = AttackCenter();
        Effects.Slash(center + new Vector2(0f, 0.1f), facingRight);
        squash = new Vector2(1.1f, 0.93f);
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, attackBoxSize, 0f);
        HashSet<EnemyHealth> alreadyHit = new HashSet<EnemyHealth>();
        foreach (Collider2D hit in hits)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.isDead && !alreadyHit.Contains(enemy))
            {
                alreadyHit.Add(enemy);
                enemy.TakeDamage(attackDamage, transform.position.x);
            }
        }
    }

    public Vector2 AttackCenter()
    {
        return (Vector2)transform.position + new Vector2((facingRight ? 1f : -1f) * attackReach, 0.95f);
    }

    // Lab 3: choose the animation from the character's state.
    // The supplied Animator Controller has no transitions, so we play the states by name.
    void UpdateAnimation()
    {
        string dir = facingRight ? "Right" : "Left";
        string state;
        if (stats != null && stats.isDead) state = "Death_";
        else if (hurtTimer > 0f) state = "Hurt_";
        else if (attackAnimTimer > 0f) state = attackHitTimer >= 0f ? "JumpRise_" : "Attack_";   // sword raised, then strike
        else if (!grounded && rb.velocity.y > 0.1f) state = "JumpRise_";
        else if (!grounded && rb.velocity.y < -0.1f) state = "JumpFall_";
        else if (Mathf.Abs(rb.velocity.x) > 0.1f) state = "Run_";
        else state = "Idle_";

        PlayAnim(state + dir);

        // half transparent while dodging (= invulnerable), red tint when hurt
        if (sr != null)
        {
            Color c = hurtTimer > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
            c.a = IsDodging ? 0.45f : 1f;
            sr.color = c;
        }
    }

    void PlayAnim(string stateName)
    {
        if (anim == null || currentAnim == stateName) return;
        anim.Play(stateName);
        currentAnim = stateName;
    }

    public void ResetState()
    {
        dodgeTimer = 0f; hurtTimer = 0f; attackAnimTimer = 0f; attackHitTimer = -1f;
        currentAnim = "";
        if (rb != null) rb.velocity = Vector2.zero;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(AttackCenter(), attackBoxSize);
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
