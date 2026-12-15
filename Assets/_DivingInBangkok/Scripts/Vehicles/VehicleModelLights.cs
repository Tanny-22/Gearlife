using UnityEngine;

namespace DivingInBangkok
{
    public sealed class VehicleModelLights : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private int rearLampMaterialIndex;
        [SerializeField] private Light[] brakeLights, reverseLights;
        [SerializeField] private Renderer[] reverseLenses;
        [SerializeField] private Color rearLampColor = new Color(1, .015f, .005f);
        private MaterialPropertyBlock block;
        private void Awake() => block = new MaterialPropertyBlock();
        private void LateUpdate()
        {
            if (!taxi) return;
            bool brake = taxi.BrakeDemand > .05f || taxi.ParkingBrake;
            bool reverse = taxi.Transmission && taxi.Transmission.DriveDirection < 0;
            foreach (var lamp in brakeLights) if (lamp) lamp.enabled = brake;
            foreach (var lamp in reverseLights) if (lamp) lamp.enabled = reverse;
            foreach (var lens in reverseLenses) if (lens) lens.enabled = reverse;
            if (!bodyRenderer || rearLampMaterialIndex < 0) return;
            bodyRenderer.GetPropertyBlock(block, rearLampMaterialIndex);
            block.SetColor("_EmissionColor", rearLampColor * (brake ? 3f : taxi.Headlights ? .6f : 0));
            bodyRenderer.SetPropertyBlock(block, rearLampMaterialIndex);
        }
    }
}
