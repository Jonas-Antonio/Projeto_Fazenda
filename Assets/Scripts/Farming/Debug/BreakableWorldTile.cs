using UnityEngine;

namespace FarmGame.Farming.Debugging
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class BreakableWorldTile : MonoBehaviour
    {
        [SerializeField] private bool isBroken;
        [SerializeField] private bool isPlanted;
        [SerializeField, Min(0.1f)] private float tileSize = 0.4f;

        private SpriteRenderer spriteRenderer;
        private BoxCollider2D boxCollider;
        private GameObject plantedVisual;

        public bool IsBroken => isBroken;
        public bool IsPlanted => isPlanted;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            boxCollider = GetComponent<BoxCollider2D>();
            ApplyState();
        }

        public void Configure(float size)
        {
            tileSize = Mathf.Max(0.1f, size);
        }

        public void Break()
        {
            if (isBroken)
            {
                return;
            }

            isBroken = true;
            isPlanted = false;

            if (plantedVisual != null)
            {
                Destroy(plantedVisual);
                plantedVisual = null;
            }

            ApplyState();
        }

        public void Plant(Sprite plantSprite)
        {
            if (isBroken || isPlanted || plantSprite == null)
            {
                return;
            }

            isPlanted = true;
            plantedVisual = new GameObject("Debug Sprout");
            plantedVisual.transform.SetParent(transform);
            plantedVisual.transform.localPosition = new Vector3(0f, 0.78f, 0f);
            plantedVisual.transform.localScale = new Vector3(0.35f, 0.55f, 1f);

            SpriteRenderer plantRenderer = plantedVisual.AddComponent<SpriteRenderer>();
            plantRenderer.sprite = plantSprite;
            plantRenderer.color = new Color(0.2f, 0.8f, 0.28f);
            plantRenderer.sortingOrder = 5;
        }

        private void ApplyState()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>();
            }

            spriteRenderer.enabled = !isBroken;
            boxCollider.enabled = !isBroken;
        }
    }
}
