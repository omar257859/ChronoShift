using System.Collections;
using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 2 + Lab 3: movement, jump with groundCheck, and Animator parameters
    // (Speed, Height, Grounded) that drive the Idle/Run states and the Jumping blend tree.
    public class VikingPlayerController : MonoBehaviour
    {
        [Header("Movement (Lab 2)")]
        public float speed = 5f;
        public float jumpForce = 12.5f;

        [Header("Ground check (Lab 2)")]
        public Transform groundCheck;
        public float groundCheckRadius = 0.2f;
        public LayerMask whatIsGround;

        [Header("Sword attack (J)")]
        public GameObject swordHitbox;      // child with a trigger collider (see SwordHitbox)
        public float attackCooldown = 0.45f;
        public float hitboxTime = 0.15f;
        public AudioClip swordSound;

        [Header("Sound")]
        public AudioClip jumpSound;

        [HideInInspector] public bool canMove = true;

        Rigidbody2D rb;
        Animator anim;
        SpriteRenderer spriteRenderer;
        bool grounded;
        bool facingRight = true;
        bool isDead;
        float attackTimer;
        float knockbackTimer;

        public bool IsDead { get { return isDead; } }

        void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (swordHitbox != null) swordHitbox.SetActive(false);
        }

        void Update()
        {
            attackTimer -= Time.deltaTime;
            knockbackTimer -= Time.deltaTime;
            if (isDead || Time.timeScale == 0f) return;

            // Move left and right (Lab 2)
            float move = canMove ? Input.GetAxis("Horizontal") : 0f;
            if (knockbackTimer <= 0f)
                rb.velocity = new Vector2(move * speed, rb.velocity.y);

            // Face the direction of movement with FlipX (Lab 2). The sprites face right.
            if (move > 0.01f) facingRight = true;
            else if (move < -0.01f) facingRight = false;
            spriteRenderer.flipX = !facingRight;
            if (swordHitbox != null)
            {
                Vector3 p = swordHitbox.transform.localPosition;
                p.x = Mathf.Abs(p.x) * (facingRight ? 1f : -1f);
                swordHitbox.transform.localPosition = p;
            }

            // Jump only when standing on the ground (Lab 2)
            bool jumpPressed = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            if (canMove && grounded && jumpPressed)
            {
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);
                if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(jumpSound);
            }

            // Attack
            if (canMove && Input.GetKeyDown(KeyCode.J) && attackTimer <= 0f)
                StartCoroutine(Attack());

            // Animator parameters (Lab 3)
            anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
            anim.SetFloat("Height", rb.velocity.y);
            anim.SetBool("Grounded", grounded);
        }

        void FixedUpdate()
        {
            // Is the groundCheck circle touching the Ground layer? (Lab 2)
            grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround);
        }

        IEnumerator Attack()
        {
            attackTimer = attackCooldown;
            anim.SetTrigger("Attack");
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(swordSound);
            yield return new WaitForSeconds(0.08f);
            if (swordHitbox != null) swordHitbox.SetActive(true);
            yield return new WaitForSeconds(hitboxTime);
            if (swordHitbox != null) swordHitbox.SetActive(false);
        }

        // Called by VikingPlayerStats when the player is hit.
        public void Knockback(Vector2 fromPosition)
        {
            if (isDead) return;
            knockbackTimer = 0.25f;
            float dir = transform.position.x >= fromPosition.x ? 1f : -1f;
            rb.velocity = new Vector2(dir * 6f, 4f);
            anim.SetTrigger("Hurt");
        }

        public void Die()
        {
            isDead = true;
            StopAllCoroutines();
            if (swordHitbox != null) swordHitbox.SetActive(false);
            rb.velocity = new Vector2(0f, rb.velocity.y);
            anim.SetBool("Dead", true);
        }

        public void Respawn(Vector3 position)
        {
            StopAllCoroutines();
            if (swordHitbox != null) swordHitbox.SetActive(false);
            isDead = false;
            canMove = true;
            knockbackTimer = 0f;
            transform.position = position;
            rb.velocity = Vector2.zero;
            facingRight = true;
            spriteRenderer.flipX = false;
            anim.SetBool("Dead", false);
            anim.Play("Idle", 0, 0f);
        }

        void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
