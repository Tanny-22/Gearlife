using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class RepairGarageManager : MonoBehaviour
    {
        [SerializeField] private VehicleServiceBay bay;
        public VehicleServiceBay Bay => bay;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private TaxiInput input;
        [SerializeField] private BoxCollider chassis;
        [SerializeField] private VehicleDamage damage;
        [SerializeField] private Wallet wallet;
        [SerializeField, Min(0)] private int inspectionFee = 5;
        [SerializeField, Min(0)] private int fullDamageRate = 40;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text prompt, inspection;
        [SerializeField] private Button confirm;
        private bool isOpen;
        private string receipt;
        private float expires;

        private void OnEnable() => input.ServiceRequested += TryOpen;

        private void OnDisable()
        {
            input.ServiceRequested -= TryOpen;
            Close();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                Close();
                prompt.gameObject.SetActive(false);
                return;
            }

            if (isOpen || Time.unscaledTime >= expires && !bay.IsNearby(chassis))
            {
                prompt.gameObject.SetActive(false);
                return;
            }

            prompt.gameObject.SetActive(true);
            string message = Time.unscaledTime < expires ? receipt : bay.StopProblem(taxi, chassis) ??
                $"INSPECT TAXI [{SettingsService.KeyLabel(input.FindSettingAction("Service Interaction"))}]";
            if (prompt.text != message) prompt.text = message;
        }

        public void TryOpen()
        {
            if (isOpen || Time.timeScale <= 0f || !bay.IsNearby(chassis)) return;
            string problem = bay.StopProblem(taxi, chassis);
            if (problem != null) { Notify(problem); return; }

            isOpen = true;
            input.SetServiceControlsLocked(true);
            panel.SetActive(true);
            RefreshQuote();
        }

        private int Price() => damage.Condition >= 1f ? 0 :
            Mathf.Max(1, inspectionFee + Mathf.CeilToInt(fullDamageRate * (1f - damage.Condition)));

        private void RefreshQuote()
        {
            int price = Price();
            string status = price == 0 ? "No repairs needed." : price > wallet.Balance ?
                "Insufficient funds." : "Repair All restores full condition and engine output.";
            inspection.text = $"Condition {damage.Condition:P0}   |   Drive torque {damage.DriveTorqueFactor:P0}\n\n" +
                $"REPAIR ALL  {price} THB   |   WALLET  {wallet.Balance} THB\n\n{status}";
            confirm.interactable = price > 0 && price <= wallet.Balance;
        }

        public void Confirm()
        {
            if (!isOpen) return;
            string problem = bay.StopProblem(taxi, chassis);
            if (Time.timeScale <= 0f || problem != null)
            {
                Close();
                if (problem != null) Notify(problem);
                return;
            }

            int price = Price();
            if (price <= 0 || price > wallet.Balance) { RefreshQuote(); return; }

            Close();
            if (wallet.TrySpend(price, "ซ่อมรถที่อู่", "Garage repair"))
            {
                damage.RepairAll();
                Notify($"Taxi restored   |   Paid {price} THB");
            }
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            panel.SetActive(false);
            input.SetServiceControlsLocked(false);
        }

        private void Notify(string message)
        {
            receipt = message;
            expires = Time.unscaledTime + 4f;
        }
    }
}
