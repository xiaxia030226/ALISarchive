using UnityEngine;

namespace Aris
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ArisMotor : MonoBehaviour
    {
        public Animator rig;
        public Transform shadow;
        public LayerMask ground = 1;
        public float speed = 5.6f, jumpVelocity = 11.2f;
        public int Facing { get; private set; } = 1;
        public bool Dashing => dashTime > 0;

        Rigidbody2D body;
        float movement, jumpBuffer, grace, dashTime, dashCooldown, landing;
        bool grounded, airDashUsed, jumpCut;
        string pose;

        void Awake() => body = GetComponent<Rigidbody2D>();

        void Update()
        {
            movement = Input.GetAxisRaw("Horizontal");
            if (Input.GetButtonDown("Jump")) jumpBuffer = .12f;
            if (Input.GetButtonUp("Jump")) jumpCut = true;
            if (!Dashing && movement != 0)
            {
                Facing = movement > 0 ? 1 : -1;
                rig.transform.localScale = new Vector3(Facing, 1, 1);
            }
            if (Input.GetKeyDown(KeyCode.LeftShift) && dashCooldown <= 0 && !airDashUsed)
            {
                dashTime = .145f;
                dashCooldown = .48f;
                airDashUsed = !grounded;
            }

            string next = Dashing ? "Dash" : !grounded ? (body.velocity.y > .2f ? "Jump" : "Fall")
                : landing > 0 ? "Land" : Mathf.Abs(movement) > .1f ? "Run" : "Idle";
            if (next != pose)
            {
                rig.CrossFadeInFixedTime(next, next == "Land" ? .025f : .06f, 0, 0);
                pose = next;
            }
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            dashCooldown -= dt;
            landing -= dt;
            bool onFloor = body.velocity.y <= .05f &&
                Physics2D.OverlapBox(body.position + Vector2.down * .025f, new Vector2(.6f, .10f), 0, ground);
            if (onFloor)
            {
                if (!grounded) landing = .13f;
                grace = .1f;
                airDashUsed = false;
            }
            else grace -= dt;
            grounded = onFloor;

            body.gravityScale = Dashing ? 0 : body.velocity.y < 0 ? 4 : 3.1f;
            if (Dashing)
            {
                body.velocity = new Vector2(Facing * 15, 0);
                dashTime -= dt;
            }
            else
            {
                float y = Mathf.Max(body.velocity.y, -16);
                if (jumpBuffer > 0 && grace > 0)
                {
                    grace = jumpBuffer = 0;
                    grounded = false;
                    y = jumpVelocity;
                }
                if (jumpCut && y > 0) y *= .53f;
                body.velocity = new Vector2(Mathf.MoveTowards(body.velocity.x, movement * speed, dt * 95), y);
            }
            jumpBuffer -= dt;
            jumpCut = false;
        }

        void LateUpdate()
        {
            var floor = Physics2D.Raycast(transform.position + Vector3.up * .12f, Vector2.down, 6, ground);
            shadow.gameObject.SetActive(floor.collider != null);
            if (floor.collider)
            {
                shadow.position = floor.point;
                float width = Mathf.Clamp(1.55f - floor.distance * .32f, .38f, 1.5f);
                shadow.localScale = new Vector3(width, width * .14f, 1);
            }
        }
    }
}