using System.Collections;
using UnityEngine;

namespace ChronoShift.Vikings
{
    // A falling rock: hurts the player if it lands on them, breaks when it hits the ground.
    public class FallingRock : MonoBehaviour
    {
        public int damage = 15;
        public LayerMask groundMask;
        public float lifeTime = 5f;
        public AudioClip crashSound;

        bool broken;

        void Start()
        {
            Destroy(gameObject, lifeTime);
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (broken) return;
            if (other.CompareTag("Player"))
            {
                VikingPlayerStats stats = other.GetComponent<VikingPlayerStats>();
                if (stats != null) stats.TakeDamage(damage, transform.position);
                Break();
            }
            else if (!other.isTrigger && ((1 << other.gameObject.layer) & groundMask.value) != 0)
            {
                Break();
            }
        }

        void Break()
        {
            broken = true;
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(crashSound);
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
            StartCoroutine(Shatter());
        }

        IEnumerator Shatter()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            Vector3 start = transform.localScale;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.25f;
                transform.localScale = new Vector3(start.x * (1f + t * 0.4f), start.y * (1f - t * 0.6f), 1f);
                if (sr != null) { Color c = sr.color; c.a = 1f - t; sr.color = c; }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
