using System.Collections;
using UnityEngine;

namespace ChronoShift.Vikings
{
    // Rocks drop at fixed points. Each point has a safe time, then its red marker blinks
    // (warning, at least 1 s as the design document asks), then a rock falls onto it.
    public class FallingRockZone : MonoBehaviour
    {
        public GameObject rockPrefab;
        public Transform[] dropPoints;
        public SpriteRenderer[] warningMarkers;
        public float dropHeight = 7f;
        public float rockGravityScale = 2.2f;
        public float safeTime = 1.6f;
        public float warningTime = 1.2f;
        public float stagger = 0.9f;
        public float activationRange = 16f;

        Transform player;

        void Start()
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
            for (int i = 0; i < dropPoints.Length; i++)
            {
                SetMarker(i, 0f);
                StartCoroutine(DropLoop(i, i * stagger));
            }
        }

        bool PlayerNear()
        {
            return player == null || Mathf.Abs(player.position.x - transform.position.x) <= activationRange;
        }

        IEnumerator DropLoop(int i, float delay)
        {
            yield return new WaitForSeconds(delay);
            float g = Mathf.Abs(Physics2D.gravity.y) * rockGravityScale;
            float fallTime = Mathf.Sqrt(2f * dropHeight / Mathf.Max(0.1f, g));

            while (true)
            {
                yield return new WaitForSeconds(safeTime);
                if (!PlayerNear()) continue;

                // Warning: blinking marker on the ground.
                float t = 0f;
                while (t < warningTime)
                {
                    t += Time.deltaTime;
                    SetMarker(i, 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(t * 10f)));
                    yield return null;
                }

                // Rock falls; marker stays solid until it lands.
                SetMarker(i, 1f);
                if (rockPrefab != null && dropPoints[i] != null)
                {
                    GameObject rock = Instantiate(rockPrefab, dropPoints[i].position + Vector3.up * dropHeight, Quaternion.identity);
                    Rigidbody2D rrb = rock.GetComponent<Rigidbody2D>();
                    if (rrb != null) rrb.gravityScale = rockGravityScale;
                }
                yield return new WaitForSeconds(fallTime);
                SetMarker(i, 0f);
            }
        }

        void SetMarker(int i, float alpha)
        {
            if (warningMarkers == null || i >= warningMarkers.Length || warningMarkers[i] == null) return;
            Color c = warningMarkers[i].color;
            c.a = alpha;
            warningMarkers[i].color = c;
        }
    }
}
