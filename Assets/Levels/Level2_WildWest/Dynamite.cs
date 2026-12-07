namespace ChronoShiftLevels.West
{
    using UnityEngine;

    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class Dynamite : MonoBehaviour
    {
        public float fuse = 1.05f;
        public float radius = 2.1f;
        float remaining;
        PlayerStats target;
        SpriteRenderer art;

        void Awake() { art = GetComponent<SpriteRenderer>(); }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (target || !other.TryGetComponent(out PlayerStats player)) return;
            target = player;
            remaining = fuse;
        }

        void Update()
        {
            if (!target) return;
            remaining -= Time.deltaTime;
            art.color = Mathf.Repeat(remaining, .19f) < .09f ? Color.white : Color.red;
            if (remaining > 0) return;
            enabled = false;
            GetComponent<BoxCollider2D>().enabled = false;
            art.sprite = Resources.Load<Sprite>("Frontier/Blast");
            art.color = Color.white;
            transform.localScale = Vector3.one * (radius * 2f / art.sprite.bounds.size.x);
            FindObjectOfType<AudioManager>().effects.PlayOneShot(Resources.Load<AudioClip>("Frontier/Boom"), .42f);
            if (Vector2.Distance(transform.position, target.transform.position + Vector3.up * .7f) <= radius)
                target.TakeDamage(2);
            Destroy(gameObject, .32f);
        }
    }

}
