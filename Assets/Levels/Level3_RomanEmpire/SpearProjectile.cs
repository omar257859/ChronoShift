namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class SpearProjectile : MonoBehaviour
    {
        public float speed = 6.5f, travelDistance = 9;
        void Start()
        {
            GetComponent<Rigidbody2D>().velocity = Vector2.left * speed;
            Destroy(gameObject, travelDistance / speed);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerStats stats)) return;
            stats.TakeDamage(1);
            Destroy(gameObject);
        }
    }

}
