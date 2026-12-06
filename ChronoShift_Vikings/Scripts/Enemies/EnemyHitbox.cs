using UnityEngine;

namespace ChronoShift.Vikings
{
    // Trigger collider in front of an enemy, switched on only while it swings or bites.
    public class EnemyHitbox : MonoBehaviour
    {
        VikingEnemyController owner;

        void Awake()
        {
            owner = GetComponentInParent<VikingEnemyController>();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player") || owner == null) return;
            VikingPlayerStats stats = other.GetComponent<VikingPlayerStats>();
            if (stats != null) stats.TakeDamage(owner.damage, owner.transform.position);
        }
    }
}
