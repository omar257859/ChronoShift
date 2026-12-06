using System.Collections.Generic;
using UnityEngine;

namespace ChronoShift.Vikings
{
    // Trigger collider in front of the player. The controller switches it on for a moment
    // when the player attacks; any enemy it touches loses health (like the Lab 9 bullet).
    public class SwordHitbox : MonoBehaviour
    {
        public int damage = 25;   // flowchart: attack -25 HP

        readonly HashSet<VikingEnemyController> hitThisSwing = new HashSet<VikingEnemyController>();

        void OnEnable()
        {
            hitThisSwing.Clear();
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            VikingEnemyController enemy = other.GetComponentInParent<VikingEnemyController>();
            if (enemy != null && hitThisSwing.Add(enemy))
                enemy.TakeDamage(damage, transform.position);
        }
    }
}
