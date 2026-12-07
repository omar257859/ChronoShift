namespace ChronoShiftLevels.West
{
    using UnityEngine;

    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public class BearTrap : MonoBehaviour
    {
        public Sprite closed;
        Sprite open;
        SpriteRenderer jaws;
        Vector3 resting;
        float rearmAt;

        void Awake()
        {
            jaws = GetComponent<SpriteRenderer>();
            open = jaws.sprite;
            resting = transform.position;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (rearmAt > 0 || !other.TryGetComponent(out PlayerStats player)) return;
            jaws.sprite = closed;
            transform.position = resting - Vector3.up * (open.bounds.extents.y - closed.bounds.extents.y);
            rearmAt = Time.time + 1.6f;
            player.TakeDamage(1);
        }

        void Update()
        {
            if (rearmAt <= 0 || Time.time < rearmAt) return;
            jaws.sprite = open;
            transform.position = resting;
            rearmAt = 0;
        }
    }

}
