using UnityEngine;

namespace DivingInBangkok
{
    public sealed class ExaminationObstacle : MonoBehaviour
    {
        [SerializeField] private bool parkingBoundary;
        public bool ParkingBoundary => parkingBoundary;
    }
}
