using UnityEngine;

namespace FarmGame.Terrain.Rendering
{
    [RequireComponent(typeof(Camera))]
    public sealed class TerrainSandboxCamera : MonoBehaviour
    {
        private Transform target;
        private Vector3 offset;
        private Vector3 velocity;

        public void Configure(Transform followTarget, Vector3 cameraOffset)
        {
            target = followTarget; offset = cameraOffset; transform.position = target.position + offset;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, 0.18f);
        }
    }
}
