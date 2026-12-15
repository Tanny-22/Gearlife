using UnityEngine;

namespace DivingInBangkok
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CurbSegment : MonoBehaviour
    {
        public enum Marking { WhiteBlack, WhiteYellow, WhiteRed }
        public enum PostedRule { Unspecified, NoStopping, PickupDropoffOnly, ParkingAllowed }

        [SerializeField] private Marking marking;
        [SerializeField] private PostedRule postedRule;
        [SerializeField] private bool requiresAreaAccess;
        [SerializeField] private bool hasRestrictedHours;
        [SerializeField, Range(0, 1439)] private int restrictedFromMinute;
        [SerializeField, Range(0, 1439)] private int restrictedUntilMinute;
        [SerializeField] private BoxCollider zone;

        public BoxCollider Zone => zone;

        public bool Contains(Vector3 worldPoint)
        {
            if (!zone || !zone.enabled || !zone.gameObject.activeInHierarchy)
                return false;

            Vector3 offset = zone.transform.InverseTransformPoint(worldPoint) - zone.center;
            Vector3 halfSize = zone.size * 0.5f;
            return Mathf.Abs(offset.x) <= halfSize.x &&
                   Mathf.Abs(offset.y) <= halfSize.y &&
                   Mathf.Abs(offset.z) <= halfSize.z;
        }

        public bool AllowsPickupDropoff(int minuteOfDay, bool hasAreaAccess)
        {
            return CanStop(minuteOfDay, hasAreaAccess) &&
                   (marking == Marking.WhiteYellow || postedRule == PostedRule.PickupDropoffOnly ||
                    postedRule == PostedRule.ParkingAllowed);
        }

        public bool AllowsParking(int minuteOfDay, bool hasAreaAccess)
        {
            return CanStop(minuteOfDay, hasAreaAccess) &&
                   marking == Marking.WhiteBlack && postedRule == PostedRule.ParkingAllowed;
        }

        private bool CanStop(int minuteOfDay, bool hasAreaAccess)
        {
            if (minuteOfDay < 0 || minuteOfDay >= 1440 || (requiresAreaAccess && !hasAreaAccess) ||
                marking == Marking.WhiteRed || postedRule == PostedRule.NoStopping)
                return false;

            if (!hasRestrictedHours)
                return true;

            // Equal start and end represent a full-day restriction.
            bool duringRestriction = restrictedFromMinute < restrictedUntilMinute
                ? minuteOfDay >= restrictedFromMinute && minuteOfDay < restrictedUntilMinute
                : minuteOfDay >= restrictedFromMinute || minuteOfDay < restrictedUntilMinute;
            return !duringRestriction;
        }
    }
}
