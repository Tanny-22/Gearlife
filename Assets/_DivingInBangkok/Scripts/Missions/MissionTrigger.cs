using UnityEngine;

namespace DivingInBangkok
{
    public abstract class MissionTrigger : MonoBehaviour
    {
        [SerializeField] private CurbSegment curb;
        [SerializeField] private Transform passengerAnchor;
        [SerializeField, Min(0f)] private float maximumReach = 4.5f;
        [SerializeField] private LayerMask accessObstacles = ~0;

        public Transform PassengerAnchor => passengerAnchor;
        public CurbSegment Curb => curb;

        public bool ContainsTaxi(BoxCollider chassis)
        {
            if (!curb || !chassis || !curb.Contains(chassis.transform.TransformPoint(chassis.center)))
                return false;

            Vector3 size = chassis.size * 0.5f;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = chassis.center + new Vector3(x * size.x, 0f, z * size.z);
                if (!curb.Contains(chassis.transform.TransformPoint(corner)))
                    return false;
            }
            return true;
        }

        public bool AllowsService(int minuteOfDay, bool hasAreaAccess) =>
            curb && curb.AllowsPickupDropoff(minuteOfDay, hasAreaAccess);

        public bool CanReachDoor(Vector3 doorPosition)
        {
            if (!passengerAnchor || Vector3.Distance(doorPosition, passengerAnchor.position) > maximumReach)
                return false;

            return !Physics.Linecast(passengerAnchor.position + Vector3.up * 0.85f,
                doorPosition + Vector3.up * 0.85f, accessObstacles, QueryTriggerInteraction.Ignore);
        }
    }
}
