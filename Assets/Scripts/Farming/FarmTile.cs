using FarmGame.Items;
using UnityEngine;
using UnityEngine.Events;

namespace FarmGame.Farming
{
    public sealed class FarmTile : MonoBehaviour
    {
        [Header("State")]
        [SerializeField] private FarmTileState state = FarmTileState.Empty;
        [SerializeField] private PlantData plantedPlant;
        [SerializeField, Min(0f)] private float growthElapsed;

        [Header("Events")]
        public UnityEvent<FarmTileState> stateChanged;
        public UnityEvent<PlantData> plantPlanted;
        public UnityEvent<PlantData> plantReady;
        public UnityEvent<PlantData> plantHarvested;

        public FarmTileState State => state;
        public PlantData PlantedPlant => plantedPlant;
        public float GrowthElapsed => growthElapsed;
        public bool HasPlant => plantedPlant != null;
        public bool CanPrepare => state == FarmTileState.Empty;
        public bool CanPlant => state == FarmTileState.Prepared;
        public bool CanHarvest => state == FarmTileState.Ready && plantedPlant != null;

        public float GrowthProgress
        {
            get
            {
                if (plantedPlant == null)
                {
                    return 0f;
                }

                return Mathf.Clamp01(growthElapsed / plantedPlant.growthTime);
            }
        }

        private void Update()
        {
            if (state != FarmTileState.Growing || plantedPlant == null)
            {
                return;
            }

            growthElapsed += Time.deltaTime;

            if (growthElapsed >= plantedPlant.growthTime)
            {
                growthElapsed = plantedPlant.growthTime;
                ChangeState(FarmTileState.Ready);
                plantReady?.Invoke(plantedPlant);
            }
        }

        public bool PrepareSoil()
        {
            if (!CanPrepare)
            {
                return false;
            }

            ChangeState(FarmTileState.Prepared);
            return true;
        }

        public bool Plant(PlantData plantData)
        {
            if (!CanPlant || plantData == null)
            {
                return false;
            }

            plantedPlant = plantData;
            growthElapsed = 0f;
            ChangeState(FarmTileState.Planted);
            plantPlanted?.Invoke(plantedPlant);
            ChangeState(FarmTileState.Growing);
            return true;
        }

        public PlantData Harvest()
        {
            if (!CanHarvest)
            {
                return null;
            }

            PlantData harvestedPlant = plantedPlant;
            plantHarvested?.Invoke(harvestedPlant);
            ClearPlant();
            ChangeState(FarmTileState.Empty);
            return harvestedPlant;
        }

        public void ClearPlant()
        {
            plantedPlant = null;
            growthElapsed = 0f;
        }

        private void ChangeState(FarmTileState nextState)
        {
            if (state == nextState)
            {
                return;
            }

            state = nextState;
            stateChanged?.Invoke(state);
        }
    }
}
