using UnityEngine;

namespace DivingInBangkok
{
    public sealed class VehicleFuel : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float capacityLiters = 42f;
        [SerializeField, Min(0f)] private float startingLiters = 3f;
        [SerializeField] private string fuelType = "Gasoline";
        [SerializeField, Min(0f)] private float idleLitersPerHour = .75f;
        [SerializeField, Min(0f)] private float litersPer100Km = 8.6f;
        [SerializeField, Min(0f)] private float loadConsumptionMultiplier = .35f;

        public float CapacityLiters => capacityLiters;
        public float CurrentLiters { get; private set; }
        public string FuelType => fuelType;
        public bool HasFuel => CurrentLiters > 0f;

        private void Awake() => CurrentLiters = Mathf.Clamp(startingLiters, 0f, capacityLiters);

        public void Consume(float seconds, float traveledMeters, float load)
        {
            float idle = idleLitersPerHour * seconds / 3600f;
            float moving = litersPer100Km * traveledMeters * (1f + loadConsumptionMultiplier * Mathf.Clamp01(load)) / 100000f;
            CurrentLiters = Mathf.Max(0f, CurrentLiters - idle - moving);
        }

        public float AddFuel(float liters)
        {
            float accepted = Mathf.Clamp(liters, 0f, Mathf.Max(0f, capacityLiters - CurrentLiters));
            CurrentLiters += accepted;
            return accepted;
        }
    }
}
