using System.Collections;
using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 6 "EnemyController" super class. VikingWarrior, VikingWolf and VikingWarlord inherit from it.
    // - Walks and turns around (Flip) when it touches an object tagged "Wall" (Lab 6).
    // - Follows the player when he comes close (Lab 6 follower enemy).
    // - Attacks: wind-up (warning) -> hitbox on -> recovery (the player's chance to hit back).
    // - Has health and TakeDamage, like the Lab 9 enemy that is hit by bullets.
    // The Animator uses parameters: Speed (float), Windup (bool), Attack (trigger), Hurt (trigger), Dead (bool).
    public class VikingEnemyController : MonoBehaviour
    {
        [Header("Stats (flowchart: enemy HP 50, enemy hit -10)")]
        public int maxHealth = 50;
        public int damage = 10;
        public float moveSpeed = 2f;
        public bool isFacingRight = false;   // the Viking art faces left

        [Header("Following the player")]
        public float detectRange = 7f;
        public float attackRange = 1.4f;
        public float leftLimit;               // the enemy only chases between these x values
        public float rightLimit;

        [Header("Attack")]
        public GameObject attackHitbox;       // child trigger collider (see EnemyHitbox)
        public float windupTime = 0.5f;
        public float hitboxTime = 0.2f;
        public float recoveryTime = 0.8f;
        public float lungeSpeed = 0f;         // the wolf jumps forward when it bites
        public bool knockedBackByHits = true;

        [Header("UI and sound")]
        public WorldHealthBar healthBar;
        public AudioClip attackSound;
        public AudioClip hurtSound;
        public AudioClip deathSound;

        protected int health;
        protected Rigidbody2D rb;
        protected Animator anim;
        protected Transform player;
        protected VikingPlayerStats playerStats;
        protected bool isBusy;
        protected bool isDead;
        protected bool isChasing;
        protected Vector3 startPosition;

        public bool IsDead { get { return isDead; } }
        public int Health { get { return health; } }

        protected virtual void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            anim = GetComponent<Animator>();
            health = maxHealth;
            startPosition = transform.position;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                playerStats = p.GetComponent<VikingPlayerStats>();
            }
            if (attackHitbox != null) attackHitbox.SetActive(false);
            UpdateHealthBar();
        }

        protected virtual void FixedUpdate()
        {
            if (isDead) return;
            anim.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
            if (isBusy) return;

            isChasing = PlayerIsClose();
            if (isChasing) FollowPlayer();
            else Patrol();
        }

        bool PlayerIsClose()
        {
            if (player == null || playerStats == null || playerStats.IsDead) return false;
            if (player.position.x < leftLimit - 1f || player.position.x > rightLimit + 1f) return false;
            return Vector2.Distance(transform.position, player.position) <= detectRange;
        }

        // Lab 6 walking enemy: keep walking; walls (OnTriggerEnter2D) make it turn around.
        void Patrol()
        {
            if (transform.position.x < leftLimit && !isFacingRight) Flip();
            else if (transform.position.x > rightLimit && isFacingRight) Flip();
            float dir = isFacingRight ? 1f : -1f;
            rb.velocity = new Vector2(dir * moveSpeed * 0.5f, rb.velocity.y);
        }

        // Lab 6 follower enemy: move toward the player, then attack when close enough.
        void FollowPlayer()
        {
            float dx = player.position.x - transform.position.x;
            if ((dx > 0f && !isFacingRight) || (dx < 0f && isFacingRight)) Flip();

            if (Mathf.Abs(dx) <= attackRange)
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
                StartCoroutine(AttackRoutine());
            }
            else
            {
                rb.velocity = new Vector2(Mathf.Sign(dx) * moveSpeed, rb.velocity.y);
            }
        }

        IEnumerator AttackRoutine()
        {
            isBusy = true;

            // 1) Wind-up: leans back and flashes (the warning)
            anim.SetBool("Windup", true);
            yield return new WaitForSeconds(windupTime);

            // 2) Swing: the hitbox is active for a short time
            anim.SetBool("Windup", false);
            anim.SetTrigger("Attack");
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(attackSound);
            if (attackHitbox != null) attackHitbox.SetActive(true);
            if (lungeSpeed > 0f) rb.velocity = new Vector2((isFacingRight ? 1f : -1f) * lungeSpeed, rb.velocity.y);
            yield return new WaitForSeconds(hitboxTime);
            if (attackHitbox != null) attackHitbox.SetActive(false);
            rb.velocity = new Vector2(0f, rb.velocity.y);

            // 3) Recovery: the enemy stands still, the player can attack
            yield return new WaitForSeconds(recoveryTime);
            isBusy = false;
        }

        // Lab 6: turn around
        public void Flip()
        {
            isFacingRight = !isFacingRight;
            Vector3 scale = transform.localScale;
            scale.x *= -1f;
            transform.localScale = scale;
        }

        // Lab 6: turn around when touching a wall
        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Wall") && !isChasing && !isBusy) Flip();
        }

        // Lab 9: the enemy loses health when the player's attack hits it
        public virtual void TakeDamage(int amount, Vector2 fromPosition)
        {
            if (isDead) return;
            health -= amount;
            if (health < 0) health = 0;
            UpdateHealthBar();
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(hurtSound);

            if (health == 0)
            {
                Die();
                return;
            }

            anim.SetTrigger("Hurt");
            if (knockedBackByHits && !isBusy)
            {
                float dir = transform.position.x >= fromPosition.x ? 1f : -1f;
                rb.velocity = new Vector2(dir * 3f, 2f);
            }
        }

        protected virtual void Die()
        {
            isDead = true;
            StopAllCoroutines();
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(deathSound);
            if (attackHitbox != null) attackHitbox.SetActive(false);
            if (healthBar != null) healthBar.gameObject.SetActive(false);
            anim.SetBool("Windup", false);
            anim.SetBool("Dead", true);
            rb.velocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
            Invoke("AfterDeath", 1f);
        }

        protected virtual void AfterDeath()
        {
            Destroy(gameObject);
        }

        protected void UpdateHealthBar()
        {
            if (healthBar != null) healthBar.SetFraction((float)health / maxHealth);
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(leftLimit, transform.position.y + 0.2f), new Vector3(rightLimit, transform.position.y + 0.2f));
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
