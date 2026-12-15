using UnityEngine;

namespace DivingInBangkok
{
    public sealed class VehiclePedalVisual : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private Transform pedal;
        [SerializeField] private Vector3 rotationAxis = Vector3.right;
        [SerializeField] private float pressedDegrees = 8;
        private Quaternion rest;
        private float amount;
        private void Awake() { if (pedal) rest = pedal.localRotation; }
        private void LateUpdate()
        {
            if (!taxi || !pedal) return;
            amount = Mathf.MoveTowards(amount, taxi.ThrottleDemand, Time.deltaTime / .4f);
            pedal.localRotation = rest * Quaternion.AngleAxis(amount * pressedDegrees, rotationAxis.normalized);
        }
    }
}
