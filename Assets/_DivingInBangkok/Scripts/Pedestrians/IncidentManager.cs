using UnityEngine;

namespace DivingInBangkok
{
    public sealed class IncidentManager : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain player;
        [SerializeField] private WantedStateController wanted;
        [SerializeField, Min(0f)] private float minimumImpactSpeed = 1.2f;
        public int IncidentCount { get; private set; }

        public bool ReportPedestrianImpact(TaxiPowertrain taxi, float impactSpeed)
        {
            if (taxi != player || impactSpeed < minimumImpactSpeed) return false;
            if (!WantedStateController.Active)
            {
                IncidentCount++;
                wanted.RaiseAlert();
            }
            return true;
        }
    }
}
