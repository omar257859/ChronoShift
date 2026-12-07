namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    public class ArenaGate : MonoBehaviour
    {
        public RomanEnemy swordGuard, spearGuard;
        public Transform grille;
        public BoxCollider2D barrier;
        float lift;
        void Update()
        {
            bool clear = swordGuard.health <= 0 && spearGuard.health <= 0;
            lift = Mathf.MoveTowards(lift, clear ? 1 : 0, Time.deltaTime * 1.8f);
            grille.localPosition = Vector3.up * (lift * 3.9f);
            barrier.enabled = lift < .8f;
        }
    }

}
