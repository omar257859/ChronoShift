namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    public class SpearLauncher : MonoBehaviour
    {
        public SpearProjectile projectile;
        public Vector2 muzzleOffset = new Vector2(-.3f, .28f);
        public float interval = 1.38f;
        void OnEnable() { InvokeRepeating(nameof(Fire), .05f, interval); }
        void OnDisable() { CancelInvoke(); }
        void Fire() { Instantiate(projectile, (Vector2)transform.position + muzzleOffset, Quaternion.identity); }
    }

}
