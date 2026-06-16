using UnityEngine;
using UnityEngine.Events;

namespace FarmGame.Farming.Debugging
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BreakableTileDebug : MonoBehaviour
    {
        [SerializeField] private bool isBroken;
        [SerializeField] private Color intactColor = Color.white;
        [SerializeField] private Color brokenColor = new(0.12f, 0.12f, 0.12f, 0.45f);

        public UnityEvent<bool> brokenStateChanged;

        private SpriteRenderer spriteRenderer;

        public bool IsBroken => isBroken;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyVisual();
        }

        private void OnValidate()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyVisual();
        }

        public void Break()
        {
            SetBroken(true);
        }

        public void Restore()
        {
            SetBroken(false);
        }

        public void ToggleBroken()
        {
            SetBroken(!isBroken);
        }

        private void SetBroken(bool broken)
        {
            if (isBroken == broken)
            {
                return;
            }

            isBroken = broken;
            ApplyVisual();
            brokenStateChanged?.Invoke(isBroken);
        }

        private void ApplyVisual()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = isBroken ? brokenColor : intactColor;
        }
    }
}
