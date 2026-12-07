namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    public class PlayerStats : MonoBehaviour
    {
        [Min(1)] public int maxHealth = 5;
        [Min(0)] public float damageGrace = 1.15f;
        public int Health { get; private set; }
        public float ProtectedUntil { get; private set; }
        public event System.Action KnockedOut;
        void Awake() { Restore(); }
        public void Restore(float grace = 0) { Health = maxHealth; ProtectedUntil = Time.time + grace; }
        public void TakeDamage(int amount)
        {
            if (Time.time < ProtectedUntil || Health <= 0) return;
            Health = Mathf.Max(0, Health - amount);
            ProtectedUntil = Time.time + damageGrace;
            if (Health == 0) KnockedOut?.Invoke();
        }
    }

}
