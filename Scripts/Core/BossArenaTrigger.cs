using UnityEngine;

namespace ChronoShift.Vikings
{
    // Walking into the fortress closes the gate behind the player and wakes the Warlord.
    public class BossArenaTrigger : MonoBehaviour
    {
        public VikingWarlord boss;
        public GameObject gate;

        bool triggered;

        void Start()
        {
            gate.SetActive(false);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (triggered || !other.CompareTag("Player") || boss.IsDead) return;
            triggered = true;
            gate.SetActive(true);
            boss.Activate();
        }

        public void ResetArena()
        {
            triggered = false;
            gate.SetActive(false);
        }

        public void OpenGate()
        {
            gate.SetActive(false);
        }
    }
}
