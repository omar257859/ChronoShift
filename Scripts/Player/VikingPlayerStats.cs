using UnityEngine;
using UnityEngine.UI;

namespace ChronoShift.Vikings
{
    // Lab 6 PlayerStats (health, temporary immunity, sprite flicker, TakeDamage)
    // + Lab 7 static values that survive scene changes + Lab 8 health bar and counter.
    public class VikingPlayerStats : MonoBehaviour
    {
        // Lab 7: static values. The fragment count comes from the team's GameProgress (saved with PlayerPrefs).
        public static int fragments = 0;
        public static bool vikingFragmentCollected = false;

        [Header("Health (flowchart: HP 100)")]
        public int maxHealth = 100;
        public int health;

        [Header("Temporary immunity (Lab 6)")]
        public float immunityDuration = 1f;
        public float flickerDuration = 0.1f;

        [Header("HUD (Lab 8)")]
        public Image greenBar;
        public Text healthText;
        public Text fragmentCounter;

        [Header("Sound")]
        public AudioClip hurtSound;

        bool isImmune;
        float immunityTime;
        float flickerTime;
        bool isDead;
        SpriteRenderer spriteRenderer;
        VikingPlayerController controller;

        public bool IsDead { get { return isDead; } }
        public bool IsImmune { get { return isImmune; } }

        void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            controller = GetComponent<VikingPlayerController>();
            health = maxHealth;
            UpdateHealthBar();
        }

        void Update()
        {
            if (isImmune)
            {
                SpriteFlicker();
                immunityTime += Time.deltaTime;
                if (immunityTime >= immunityDuration)
                {
                    isImmune = false;
                    spriteRenderer.enabled = true;
                }
            }

            if (fragmentCounter != null) fragmentCounter.text = "Chrono Fragments: " + fragments + "/6";
        }

        void SpriteFlicker()
        {
            if (flickerTime < flickerDuration)
            {
                flickerTime += Time.deltaTime;
            }
            else
            {
                spriteRenderer.enabled = !spriteRenderer.enabled;
                flickerTime = 0f;
            }
        }

        public void TakeDamage(int damage, Vector2 fromPosition)
        {
            if (isImmune || isDead) return;

            health -= damage;
            if (health < 0) health = 0;
            UpdateHealthBar();
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(hurtSound);

            if (health == 0)
            {
                isDead = true;
                spriteRenderer.enabled = true;
                controller.Die();
                VikingLevelManager levelManager = FindObjectOfType<VikingLevelManager>();
                if (levelManager != null) levelManager.PlayerDied();
            }
            else
            {
                isImmune = true;
                immunityTime = 0f;
                controller.Knockback(fromPosition);
            }
        }

        // Checkpoints restore health (design document).
        public void RestoreHealth()
        {
            if (isDead) return;
            health = maxHealth;
            UpdateHealthBar();
        }

        public void Revive()
        {
            isDead = false;
            health = maxHealth;
            isImmune = true;
            immunityTime = 0f;
            spriteRenderer.enabled = true;
            UpdateHealthBar();
        }

        void UpdateHealthBar()
        {
            if (greenBar != null) greenBar.fillAmount = (float)health / maxHealth;
            if (healthText != null) healthText.text = health + " / " + maxHealth;
        }
    }
}
