using UnityEngine;
namespace FarmGame.Terrain
{
    [CreateAssetMenu(fileName = "Tile Definition", menuName = "Farm Game/Terrain/Tile Definition")]
    public sealed class TileDefinition : ScriptableObject
    {
        [SerializeField] private ushort id;
        [SerializeField] private string displayName;
        [SerializeField] private bool solid = true;
        [SerializeField, Min(0f)] private float hardness = 1f;
        [SerializeField] private Sprite sprite;
        public ushort Id => id;
        public string DisplayName => displayName;
        public bool IsSolid => solid;
        public float Hardness => hardness;
        public Sprite Sprite => sprite;
    }
}
