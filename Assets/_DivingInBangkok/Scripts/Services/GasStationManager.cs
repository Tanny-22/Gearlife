using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class GasStationManager : MonoBehaviour
    {
        [SerializeField] private VehicleServiceBay bay;
        public VehicleServiceBay Bay => bay;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private TaxiInput input;
        [SerializeField] private BoxCollider chassis;
        [SerializeField] private VehicleFuel fuel;
        [SerializeField] private Wallet wallet;
        [SerializeField, Min(1f)] private float bahtPerLiter = 34f;
        [SerializeField] private string fuelType = "Gasoline";
        [SerializeField] private GameObject panel;
        [SerializeField] private Text prompt, details, quote;
        [SerializeField] private InputField amount;
        [SerializeField] private Button confirm;
        private bool byBudget;
        private bool isOpen;
        private string receipt;
        private float receiptExpires;

        private void OnEnable()
        {
            input.ServiceRequested += TryOpen;
            amount.onValueChanged.AddListener(OnAmountChanged);
        }

        private void OnAmountChanged(string _) => RefreshQuote();

        private void OnDisable()
        {
            input.ServiceRequested -= TryOpen;
            amount.onValueChanged.RemoveListener(OnAmountChanged);
            if (isOpen) Close();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                if (isOpen) Close();
                prompt.gameObject.SetActive(false);
                return;
            }
            bool nearby = bay.IsNearby(chassis);
            bool showReceipt = Time.unscaledTime < receiptExpires;
            bool showPrompt = !isOpen && (nearby || showReceipt);
            if (prompt.gameObject.activeSelf != showPrompt) prompt.gameObject.SetActive(showPrompt);
            if (showPrompt)
            {
                string status = showReceipt ? receipt : bay.StopProblem(taxi, chassis) ??
                    $"REFUEL [{SettingsService.KeyLabel(input.FindSettingAction("Service Interaction"))}]";
                if (prompt.text != status) prompt.text = status;
            }
        }

        public void TryOpen()
        {
            if (isOpen || Time.timeScale <= 0f || !bay.IsNearby(chassis)) return;
            string problem = bay.StopProblem(taxi, chassis);
            if (problem != null) { Notify(problem); return; }
            if (fuel.FuelType != fuelType) { Notify("Fuel type does not match the taxi."); return; }

            isOpen = true;
            input.SetServiceControlsLocked(true);
            panel.SetActive(true);
            SelectLiters();
        }

        public void SelectLiters() => SetMode(false);
        public void SelectBudget() => SetMode(true);
        private void SetMode(bool budget)
        {
            if (!isOpen) return;
            byBudget = budget;
            amount.SetTextWithoutNotify(budget ? "30" : "1");
            RefreshQuote();
        }

        public void RefreshQuote()
        {
            if (!isOpen) return;
            details.text = $"{fuelType}  |  {bahtPerLiter:0.00} THB/L\nTank {fuel.CurrentLiters:0.00}/{fuel.CapacityLiters:0.00} L   |   Wallet {wallet.Balance} THB";
            bool valid = TryQuote(out float liters, out int cost, out string reason);
            confirm.interactable = valid;
            string mode = byBudget ? "BUDGET (THB)" : "LITERS";
            quote.text = valid ? $"{mode}   |   Fill {liters:0.##} L for {cost} THB" : $"{mode}   |   {reason}";
        }

        private bool TryQuote(out float liters, out int cost, out string reason)
        {
            liters = 0f; cost = 0;
            float room = fuel.CapacityLiters - fuel.CurrentLiters;
            if (room < .01f) { reason = "Tank is full."; return false; }
            if (wallet.Balance <= 0) { reason = "Insufficient funds."; return false; }

            if (!float.TryParse(amount.text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float requested) ||
                !(requested > 0f) || float.IsInfinity(requested))
            {
                reason = "Enter a positive amount.";
                return false;
            }

            float price = Mathf.Max(1f, bahtPerLiter);
            float requestedLiters = byBudget ? requested / price : requested;
            liters = Mathf.Floor(Mathf.Min(requestedLiters, room, wallet.Balance / price) * 100f) / 100f;
            cost = Mathf.CeilToInt(liters * price - .0001f);
            reason = "Amount is below 0.01 L.";
            return liters >= .01f && cost > 0;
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

            if (fuel.FuelType != fuelType || !TryQuote(out float liters, out int cost, out _) || cost > wallet.Balance)
            {
                RefreshQuote();
                return;
            }

            Close();
            if (wallet.TrySpend(cost, "เติมน้ำมัน", "Fuel"))
                Notify($"Added {fuel.AddFuel(liters):0.##} L   |   Paid {cost} THB");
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
            receiptExpires = Time.unscaledTime + 4f;
        }
    }
}
