namespace ChronoShiftLevels.Rome
{
    using UnityEngine;

    [RequireComponent(typeof(Animator))]
    public class RomanEnemy : MonoBehaviour
    {
        public string sheet = "Legionary";
        public bool boss;
        public Vector2 patrolLimits;
        [Min(1)] public int maxHealth = 3;
        public float reach = 1.45f;
        public RomanTimeline level;
        [System.NonSerialized] public float home, direction, patrolDirection, floor, left, right, elapsed, duration, origin, target, walkSpeed;
        [System.NonSerialized] public int health, turn;
        [System.NonSerialized] public RomanTimeline.CombatState state;
        [System.NonSerialized] public RomanTimeline.Technique technique;
        [System.NonSerialized] public SpriteRenderer art, marker;
        [System.NonSerialized] public bool hit;
        Animator animator;
        static readonly int Motion = Animator.StringToHash("Motion");
        static readonly int Playback = Animator.StringToHash("Playback");

        public bool DefeatClipFinished
        {
            get
            {
                var clip = animator.GetCurrentAnimatorStateInfo(0);
                return clip.IsName("Base Layer.Defeat") && clip.normalizedTime >= 1f;
            }
        }

        void Awake() { animator = GetComponent<Animator>(); }

        void Update()
        {
            if (level.Finished && state != RomanTimeline.CombatState.Falling) { animator.speed = 0; return; }
            level.EnemyStep(this);
            if (!gameObject.activeSelf) return;
            art.flipX = direction < 0;
            int motion = (int)state;
            if (state == RomanTimeline.CombatState.Attack && technique == RomanTimeline.Technique.Slam)
                motion = 5;
            animator.SetInteger(Motion, motion);
            // Combat clips span one second of artwork and follow the current attack timing.
            float playback = state == RomanTimeline.CombatState.Approach
                ? walkSpeed * 3.3f / 8f : 1f / Mathf.Max(.01f, duration);
            animator.SetFloat(Playback, playback);
        }
    }


}
