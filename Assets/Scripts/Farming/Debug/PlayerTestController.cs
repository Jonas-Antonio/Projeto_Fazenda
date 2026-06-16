using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    public sealed class PlayerTestController : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float moveSpeed = 4f;

        public void Configure(float speed)
        {
            moveSpeed = Mathf.Max(0.1f, speed);
        }

        private void Update()
        {
            Vector2 input = new(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));

            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            transform.position += (Vector3)(input * moveSpeed * Time.deltaTime);
        }
    }
}
