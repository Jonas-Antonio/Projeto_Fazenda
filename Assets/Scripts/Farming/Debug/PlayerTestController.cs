using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerTestController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float moveSpeed = 5f;
        [SerializeField, Min(0.1f)] private float jumpForce = 8f;
        [SerializeField, Min(0.01f)] private float groundCheckDistance = 0.08f;

        private Rigidbody2D body;
        private BoxCollider2D boxCollider;
        private float horizontalInput;
        private bool jumpQueued;

        public void Configure(float speed, float jump)
        {
            moveSpeed = Mathf.Max(0.1f, speed);
            jumpForce = Mathf.Max(0.1f, jump);
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            boxCollider = GetComponent<BoxCollider2D>();
        }

        private void Update()
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");

            if (Input.GetKeyDown(KeyCode.Space) && IsGrounded())
            {
                jumpQueued = true;
            }
        }

        private void FixedUpdate()
        {
            body.linearVelocity = new Vector2(horizontalInput * moveSpeed, body.linearVelocity.y);

            if (jumpQueued)
            {
                body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
                jumpQueued = false;
            }
        }

        private bool IsGrounded()
        {
            if (boxCollider == null)
            {
                return false;
            }

            Bounds bounds = boxCollider.bounds;
            Vector2 origin = new(bounds.center.x, bounds.min.y - 0.01f);
            Vector2 size = new(bounds.size.x * 0.8f, 0.04f);
            RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundCheckDistance);
            return hit.collider != null && hit.collider.gameObject != gameObject;
        }
    }
}
