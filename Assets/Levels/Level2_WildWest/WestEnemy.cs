namespace ChronoShiftLevels.West
{
    using UnityEngine;

    [RequireComponent(typeof(Animator))]
    public class WestEnemy : MonoBehaviour
    {
        public string sheet = "Outlaw";
        public bool boss;
        public Vector2 patrolLimits;
        [Min(1)] public int maxHealth = 3;
        public float reach = 1.45f;
        public WestTimeline level;
        [System.NonSerialized] public float home, direction, patrolDirection, floor, left, right, elapsed, duration, origin, target, walkSpeed;
        [System.NonSerialized] public int health, turn;
        [System.NonSerialized] public WestTimeline.CombatState state;
        [System.NonSerialized] public WestTimeline.Technique technique;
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

        public float AimHeight => boss ? 1.05f : sheet == "Snake" ? .42f : .9f;

        void Awake()
        {
            animator = GetComponent<Animator>();
            var targetBox = gameObject.AddComponent<BoxCollider2D>();
            targetBox.isTrigger = true;
            float scale = transform.lossyScale.y;
            targetBox.offset = Vector2.up * (AimHeight / scale);
            targetBox.size = new Vector2(boss ? 1.72f : .82f, AimHeight * 2f) / scale;
        }

        void Update()
        {
            if (level.Finished && state != WestTimeline.CombatState.Falling) { animator.speed = 0; return; }
            level.EnemyStep(this);
            if (!gameObject.activeSelf) return;
            art.flipX = direction < 0;
            int motion = (int)state;
            if (boss && state == WestTimeline.CombatState.Attack && elapsed > .18f) motion = 0;
            if (boss && state == WestTimeline.CombatState.Recover) motion = 0;
            animator.SetInteger(Motion, motion);
            // Combat clips span one second of artwork and follow the current attack timing.
            float playback = state == WestTimeline.CombatState.Approach
                ? walkSpeed * 3.3f / 8f : 1f / Mathf.Max(.01f, duration);
            animator.SetFloat(Playback, boss && motion == 0 ? Mathf.Clamp(walkSpeed * .18f, 0f, 1.75f) : playback);
        }
    }


}
