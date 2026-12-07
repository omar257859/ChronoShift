namespace ChronoShiftLevels.West
{
    using UnityEngine;

    public class ArenaGate : MonoBehaviour
    {
        public WestEnemy swordGuard, spearGuard;
        public Transform grille;
        public BoxCollider2D barrier;
        float lift;
        public bool IsLockedNear(float x) =>
            (swordGuard.health > 0 || spearGuard.health > 0) && Mathf.Abs(x - transform.position.x) < 5f;
        public string Hint => swordGuard.health <= 0 ? "Kill the snake to open the gate." :
            spearGuard.health <= 0 ? "Kill the outlaw to open the gate." :
            "Kill the outlaw and the snake to open the gate.";

        void Update()
        {
            bool clear = swordGuard.health <= 0 && spearGuard.health <= 0;
            if (clear && lift == 0 && Time.deltaTime > 0)
                swordGuard.level.ShowMessage("Gate open!");
            lift = Mathf.MoveTowards(lift, clear ? 1 : 0, Time.deltaTime * 1.8f);
            grille.localPosition = Vector3.up * (lift * 3.9f);
            barrier.enabled = lift < .8f;
        }
    }

}
