using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class TerrainSandboxPlayer : MonoBehaviour
    {
        private float moveSpeed = 7f;
        private float jumpSpeed = 11f;
        private float creativeSpeed = 14f;
        private float creativeBoostMultiplier = 3f;
        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private float horizontal;
        private bool jumpQueued;
        private float vertical;
        private float normalGravityScale;
        private bool creativeMode;

        public bool IsCreativeMode => creativeMode;
        public float CurrentCreativeSpeed => creativeSpeed * (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? creativeBoostMultiplier : 1f);

        public void Configure(float speed, float jump) { EnsureComponents(); moveSpeed = speed; jumpSpeed = jump; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<BoxCollider2D>();
            normalGravityScale = body.gravityScale;
        }

        public void ConfigureCreative(float speed, float boostMultiplier)
        {
            EnsureComponents();
            creativeSpeed = Mathf.Max(1f, speed);
            creativeBoostMultiplier = Mathf.Max(1f, boostMultiplier);
        }

        public void SetCreativeMode(bool enabled, Vector2 safeFallback)
        {
            EnsureComponents();
            if (creativeMode == enabled) return;
            creativeMode = enabled;
            jumpQueued = false;
            body.linearVelocity = Vector2.zero;
            if (enabled)
            {
                normalGravityScale = body.gravityScale;
                body.gravityScale = 0f;
                body.bodyType = RigidbodyType2D.Kinematic;
                bodyCollider.enabled = false;
                return;
            }

            transform.position = FindClearPosition(transform.position, safeFallback);
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = normalGravityScale;
            bodyCollider.enabled = true;
            body.WakeUp();
        }

        public void Teleport(Vector2 position)
        {
            EnsureComponents();
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;
        }

        private void Update()
        {
            if (SimpleControlsMenu.BlocksGameplayInput)
            {
                horizontal = 0f;
                vertical = 0f;
                jumpQueued = false;
                return;
            }
            horizontal = Input.GetAxisRaw("Horizontal");
            if (creativeMode)
            {
                vertical = Input.GetAxisRaw("Vertical");
                return;
            }
            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) && IsGrounded()) jumpQueued = true;
        }

        private void FixedUpdate()
        {
            if (creativeMode)
            {
                Vector2 direction = new(horizontal, vertical);
                if (direction.sqrMagnitude > 1f) direction.Normalize();
                body.linearVelocity = direction * CurrentCreativeSpeed;
                return;
            }
            body.linearVelocity = new Vector2(horizontal * moveSpeed, body.linearVelocity.y);
            if (!jumpQueued) return;
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpSpeed);
            jumpQueued = false;
        }

        private bool IsGrounded()
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 center = new(bounds.center.x, bounds.min.y - 0.04f);
            Vector2 size = new(bounds.size.x * 0.78f, 0.06f);
            RaycastHit2D hit = Physics2D.BoxCast(center, size, 0f, Vector2.down, 0.12f);
            return hit.collider != null && hit.collider != bodyCollider;
        }

        private Vector2 FindClearPosition(Vector2 current, Vector2 fallback)
        {
            if (IsClear(current)) return current;
            for (int distance = 1; distance <= 24; distance++)
            {
                Vector2 above = current + Vector2.up * distance;
                if (IsClear(above)) return above;
                Vector2 below = current + Vector2.down * distance;
                if (IsClear(below)) return below;
            }
            for (int distance = 0; distance <= 12; distance++)
            {
                Vector2 candidate = fallback + Vector2.up * distance;
                if (IsClear(candidate)) return candidate;
            }
            return fallback;
        }

        private bool IsClear(Vector2 position)
        {
            Vector2 scale = transform.lossyScale;
            Vector2 size = new(Mathf.Abs(bodyCollider.size.x * scale.x) * 0.9f, Mathf.Abs(bodyCollider.size.y * scale.y) * 0.9f);
            Vector2 center = position + Vector2.Scale(bodyCollider.offset, scale);
            Collider2D[] overlaps = Physics2D.OverlapBoxAll(center, size, 0f);
            for (int i = 0; i < overlaps.Length; i++)
                if (overlaps[i] != null && overlaps[i] != bodyCollider && !overlaps[i].isTrigger) return false;
            return true;
        }

        private void EnsureComponents()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (bodyCollider == null) bodyCollider = GetComponent<BoxCollider2D>();
            if (body != null && normalGravityScale <= 0f && !creativeMode) normalGravityScale = body.gravityScale;
        }
    }
}
