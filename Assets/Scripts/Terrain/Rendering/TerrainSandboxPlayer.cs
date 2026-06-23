using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class TerrainSandboxPlayer : MonoBehaviour
    {
        private float moveSpeed = 7f;
        private float jumpSpeed = 11f;
        private Rigidbody2D body;
        private BoxCollider2D bodyCollider;
        private float horizontal;
        private bool jumpQueued;

        public void Configure(float speed, float jump) { moveSpeed = speed; jumpSpeed = jump; }

        private void Awake() { body = GetComponent<Rigidbody2D>(); bodyCollider = GetComponent<BoxCollider2D>(); }

        private void Update()
        {
            horizontal = Input.GetAxisRaw("Horizontal");
            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) && IsGrounded()) jumpQueued = true;
        }

        private void FixedUpdate()
        {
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
    }
}
