using UnityEngine;

namespace FarmGame.Items
{
    [CreateAssetMenu(
        fileName = "PlantData",
        menuName = "Farm Game/Plant Data")]
    public sealed class PlantData : ScriptableObject
    {
        [Header("Identification")]
        public string plantId;
        public string displayName;
        public Sprite seedIcon;
        public Sprite cropIcon;

        [Header("Cultivation")]
        [Min(1f)] public float growthTime = 30f;
        [Min(1)] public int harvestAmount = 1;

        [Header("Traits")]
        public PlantElement element;
        public PlantRarity rarity;
        public bool isHybrid;
    }
}
