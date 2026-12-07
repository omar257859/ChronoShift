namespace ChronoShiftLevels.West
{
    using UnityEngine;

    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(Animator))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 6.6f;
        [SerializeField] float jumpSpeed = 12.1f;
        [SerializeField] LayerMask groundLayers = 1 << 6;
        [SerializeField] Vector2 horizontalLimits = new Vector2(.3f, 65f);
        Rigidbody2D body;
        BoxCollider2D hitbox;
        Animator animator;
        SpriteRenderer art;
        [SerializeField] float walkSpeed = 3.0f;
        bool walking;
        float input, bufferedJump, lastGround = -10;
        public float Facing { get; private set; } = 1;
        public bool Locked { get; set; }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<BoxCollider2D>();
            animator = GetComponent<Animator>();
            art = GetComponent<SpriteRenderer>();
        }

        void Update()
        {
            if (WestInventory.BlocksGameplay) return;
            walking = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            input = Locked ? 0 : Input.GetAxisRaw("Horizontal");
            if (input != 0) Facing = Mathf.Sign(input);
            art.flipX = Facing < 0;
            if (!Locked && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
                bufferedJump = Time.time + .13f;
            animator.SetFloat("Speed", Mathf.Abs(body.velocity.x) / moveSpeed);
        }

        void FixedUpdate()
        {
            Bounds bounds = hitbox.bounds;
            Vector2 foot = new Vector2(bounds.center.x, bounds.min.y);
            bool grounded = Physics2D.OverlapBox(foot, new Vector2(bounds.size.x * .78f, .16f), 0, groundLayers);
            if (grounded && body.velocity.y <= .15f) lastGround = Time.time;
            float vx = input * (walking ? walkSpeed : moveSpeed);
            if ((body.position.x <= horizontalLimits.x && vx < 0) || (body.position.x >= horizontalLimits.y && vx > 0)) vx = 0;
            Vector2 velocity = new Vector2(Locked ? 0 : vx, body.velocity.y);
            if (!Locked && bufferedJump > Time.time && Time.time - lastGround < .11f)
            {
                velocity.y = jumpSpeed;
                bufferedJump = 0;
                lastGround = -10;
            }
            body.velocity = velocity;
            animator.SetBool("Airborne", !grounded || velocity.y > .5f);
        }

        public void DrawRevolver() { animator.SetTrigger("Fire"); }
        public void RespawnAt(Vector2 spawn)
        {
            body.position = spawn;
            transform.position = spawn;
            body.velocity = Vector2.zero;
            bufferedJump = 0;
            lastGround = -10;
        }
    }

}
