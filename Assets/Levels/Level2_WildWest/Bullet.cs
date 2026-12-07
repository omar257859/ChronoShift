namespace ChronoShiftLevels.West
{
    using UnityEngine;

    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class Bullet : MonoBehaviour
    {
        public float speed = 6.5f, travelDistance = 9;
        public float direction = -1;
        bool playerShot, spent;
        Vector2 heading;

        public void FireFromPlayer(Vector2 aim)
        {
            playerShot = true;
            heading = aim;
            speed = 19f;
            travelDistance = 12f;
            transform.right = aim;
            GetComponent<Rigidbody2D>().useFullKinematicContacts = true;
        }

        void Start()
        {
            GetComponent<Rigidbody2D>().velocity = (playerShot ? heading : Vector2.right * direction) * speed;
            Destroy(gameObject, travelDistance / speed);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent) return;
            if (playerShot)
            {
                if (other.TryGetComponent(out WestEnemy enemy))
                {
                    if (enemy.health <= 0) return;
                    enemy.level.HitEnemy(enemy);
                }
                else if (other.isTrigger || other.GetComponent<PlayerStats>()) return;
            }
            else
            {
                if (!other.TryGetComponent(out PlayerStats stats)) return;
                stats.TakeDamage(1);
            }
            spent = true;
            Destroy(gameObject);
        }
    }

}
