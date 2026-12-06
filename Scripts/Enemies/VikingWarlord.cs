using UnityEngine;
using UnityEngine.UI;

namespace ChronoShift.Vikings
{
    // Boss. Waits in the fortress until BossArenaTrigger wakes him up. He is not knocked back,
    // and below half health he gets faster. When he dies he drops the Chrono fragment.
    public class VikingWarlord : VikingEnemyController
    {
        [Header("Boss")]
        public GameObject fragmentPrefab;
        public GameObject bossBar;      // HUD object with the boss name and bar
        public Image bossGreenBar;      // Filled image (Lab 8)
        public float enragedSpeed = 2f;
        public float enragedWindup = 0.6f;

        bool isActive;
        bool enraged;
        float normalSpeed;
        float normalWindup;

        protected override void Start()
        {
            base.Start();
            normalSpeed = moveSpeed;
            normalWindup = windupTime;
            if (bossBar != null) bossBar.SetActive(false);
        }

        protected override void FixedUpdate()
        {
            if (!isActive || isDead)
            {
                if (rb != null && !isDead) rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }
            base.FixedUpdate();
        }

        protected override void OnTriggerEnter2D(Collider2D other)
        {
            // The boss does not patrol, so walls are ignored.
        }

        public void Activate()
        {
            if (isActive || isDead) return;
            isActive = true;
            if (bossBar != null) bossBar.SetActive(true);
            UpdateBossBar();
            VikingDialogueManager dialogue = FindObjectOfType<VikingDialogueManager>();
            if (dialogue != null)
                dialogue.ShowMessage("VIKING WARLORD: \"No one takes the fragment from my fortress!\"", 3f);
        }

        public override void TakeDamage(int amount, Vector2 fromPosition)
        {
            if (!isActive) Activate();
            base.TakeDamage(amount, fromPosition);
            UpdateBossBar();

            if (!isDead && !enraged && health <= maxHealth / 2)
            {
                enraged = true;
                moveSpeed = enragedSpeed;
                windupTime = enragedWindup;
                VikingDialogueManager dialogue = FindObjectOfType<VikingDialogueManager>();
                if (dialogue != null) dialogue.ShowMessage("The Warlord is enraged! His swings are faster now.", 2.5f);
            }
        }

        void UpdateBossBar()
        {
            if (bossGreenBar != null) bossGreenBar.fillAmount = (float)health / maxHealth;
        }

        protected override void Die()
        {
            base.Die();
            if (bossBar != null) bossBar.SetActive(false);
            if (fragmentPrefab != null)
                Instantiate(fragmentPrefab, transform.position + new Vector3(0f, 1.2f, 0f), Quaternion.identity);
            VikingLevelManager levelManager = FindObjectOfType<VikingLevelManager>();
            if (levelManager != null) levelManager.BossDefeated();
        }

        protected override void AfterDeath()
        {
            gameObject.SetActive(false);
        }

        // Retry at the boss checkpoint: the boss is back to full health and waiting (flowchart).
        public void ResetBoss()
        {
            if (isDead) return;
            StopAllCoroutines();
            isActive = false;
            isBusy = false;
            enraged = false;
            moveSpeed = normalSpeed;
            windupTime = normalWindup;
            health = maxHealth;
            transform.position = startPosition;
            rb.velocity = Vector2.zero;
            if (attackHitbox != null) attackHitbox.SetActive(false);
            if (isFacingRight) Flip();
            anim.Rebind();
            anim.Update(0f);
            UpdateHealthBar();
            if (bossBar != null) bossBar.SetActive(false);
        }
    }
}
