using UnityEngine;

namespace ChronoShift.Vikings
{
    // Trigger that hurts the player on contact (wooden spikes, swinging-axe blade). Flowchart: trap hit -15 HP.
    public class VikingHazard : MonoBehaviour
    {
        public int damage = 15;
        public float bounceUpForce = 7f;

        void OnTriggerEnter2D(Collider2D other) { Hit(other); }
        void OnTriggerStay2D(Collider2D other) { Hit(other); }

        void Hit(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            VikingPlayerStats stats = other.GetComponent<VikingPlayerStats>();
            if (stats == null || stats.IsDead || stats.IsImmune) return;

            stats.TakeDamage(damage, transform.position);
            Rigidbody2D playerRb = other.attachedRigidbody;
            if (playerRb != null && !stats.IsDead && bounceUpForce > 0f)
                playerRb.velocity = new Vector2(playerRb.velocity.x, bounceUpForce);
        }
    }
}
