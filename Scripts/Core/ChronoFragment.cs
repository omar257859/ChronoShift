using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 7 item pickup: the last (sixth) Chrono Device fragment (dropped by the Viking Warlord).
    public class ChronoFragment : MonoBehaviour
    {
        public AudioClip pickupSound;
        public float bobHeight = 0.15f;
        public float bobSpeed = 2.5f;

        Vector3 startPosition;

        void Start()
        {
            startPosition = transform.position;
        }

        void Update()
        {
            transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            // Each fragment can only be collected once (design document).
            // The team's GameProgress saves it: index 5 = Vikings, the 6th and last fragment.
            VikingPlayerStats.vikingFragmentCollected = true;
            GameProgress.CollectFragment(VikingLevelManager.FragmentIndex);
            VikingPlayerStats.fragments = GameProgress.FragmentCount();
            if (VikingAudioManager.instance != null) VikingAudioManager.instance.PlaySFX(pickupSound);
            FindObjectOfType<VikingLevelManager>().FragmentCollected();
            Destroy(gameObject);
        }
    }
}
