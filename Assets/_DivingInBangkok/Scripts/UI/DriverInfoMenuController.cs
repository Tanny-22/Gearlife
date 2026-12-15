using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class DriverInfoMenuController : MonoBehaviour
    {
        [SerializeField] private TaxiInput input;
        [SerializeField] private TaxiCameraController driverCamera;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private VehicleFuel fuel;
        [SerializeField] private MissionManager mission;
        [SerializeField] private Wallet wallet;
        [SerializeField] private GpsNavigator navigation;
        [SerializeField] private CanvasGroup overlay;
        [SerializeField, Tooltip("มือถือ 3D (ถ้าเว้นว่างจะแสดงแบบเดิมทันที)")] private PhoneViewmodel phoneView;
        [SerializeField] private EventSystem events;
        [SerializeField] private Button closeButton, firstApp, backButton;
        [SerializeField] private GameObject homePage, missionPage, walletPage, vehiclePage, clockPage;
        [SerializeField] private TMP_Text pageTitle;
        [SerializeField] private DriverJobsPage jobsPage;
        [SerializeField] private Button jobsApp;
        [SerializeField] private DeliveryOrdersPage ordersPage;
        [SerializeField] private TMP_Text taxiEarnings, deliveryEarnings;
        [SerializeField] private TMP_Text missionTitle, passenger, pickup, dropoff, destination, distance, progress;
        [SerializeField] private TMP_Text balance, fare, earnings, expenses;
        [SerializeField] private TMP_Text engine, gear, fuelLevel, condition;

        private float refreshAt;
        private CursorLockMode priorLock;
        private bool priorVisibility;
        private GameObject priorSelection;

        public bool IsOpen { get; private set; }

        private void OnEnable()
        {
            input.DriverInfoRequested += Toggle;
            overlay.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (input) input.DriverInfoRequested -= Toggle;
            Close();
        }

        private void LateUpdate()
        {
            if (!IsOpen) return;
            if (Time.timeScale <= 0f || !input.isActiveAndEnabled || input.ServiceControlsLocked)
            {
                Close();
                return;
            }

            if (Time.unscaledTime >= refreshAt)
                Refresh();
        }

        public void Toggle()
        {
            if (IsOpen) { Close(); return; }
            if (Time.timeScale <= 0f || !input.isActiveAndEnabled || input.ServiceControlsLocked) return;
            IsOpen = true;
            driverCamera.SetDriverInfoOpen(true);
            priorLock = Cursor.lockState;
            priorVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            priorSelection = events.currentSelectedGameObject;
            overlay.gameObject.SetActive(true);
            if (phoneView) phoneView.Raise();
            OpenHome();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (events && overlay && events.currentSelectedGameObject &&
                events.currentSelectedGameObject.transform.IsChildOf(overlay.transform))
                events.SetSelectedGameObject(priorSelection && priorSelection.activeInHierarchy ? priorSelection : null);
            if (phoneView) phoneView.Lower();
            else if (overlay) overlay.gameObject.SetActive(false);
            Cursor.lockState = priorLock;
            Cursor.visible = priorVisibility;
            if (driverCamera) driverCamera.SetDriverInfoOpen(false);
        }

        public void OpenHome() => ShowPage(homePage, "Driver phone");
        public void OpenMission() => ShowPage(missionPage, "Mission");
        public void OpenWallet() => ShowPage(walletPage, "Wallet");
        public void OpenVehicle() => ShowPage(vehiclePage, "Vehicle");
        public void OpenClock() => ShowPage(clockPage, "Clock");
        public void OpenJobs()
        {
            if (jobsPage && jobsPage.Available) ShowPage(jobsPage.gameObject, "Driver Jobs");
        }

        public void OpenOrders()
        {
            if (jobsPage && jobsPage.IsDelivery && ordersPage && ordersPage.Manager)
                ShowPage(ordersPage.gameObject, "Orders");
        }

        private void ShowPage(GameObject page, string title)
        {
            if (!IsOpen) return;
            homePage.SetActive(page == homePage);
            missionPage.SetActive(page == missionPage);
            walletPage.SetActive(page == walletPage);
            vehiclePage.SetActive(page == vehiclePage);
            clockPage.SetActive(page == clockPage);
            if (jobsPage) jobsPage.gameObject.SetActive(page == jobsPage.gameObject);
            if (ordersPage) ordersPage.gameObject.SetActive(page == ordersPage.gameObject);
            if (jobsApp) jobsApp.gameObject.SetActive(jobsPage && jobsPage.Available);
            bool atHome = page == homePage;
            backButton.gameObject.SetActive(!atHome);
            pageTitle.text = title;
            events.SetSelectedGameObject((atHome ? firstApp : backButton).gameObject);
            Refresh();
        }

        private void Refresh()
        {
            refreshAt = Time.unscaledTime + .15f;
            var stage = mission ? mission.CurrentStage : MissionManager.Stage.ToPickup;
            bool delivery = jobsPage && jobsPage.IsDelivery;
            if (jobsPage && jobsPage.isActiveAndEnabled) jobsPage.Refresh();
            if (ordersPage && ordersPage.isActiveAndEnabled) ordersPage.Refresh();
            var order = delivery && ordersPage ? ordersPage.Manager : null;
            Write(missionTitle, delivery ? "FOOD DELIVERY" : mission ? mission.Objective : "N/A");
            Write(passenger, order ? DeliveryOrdersPage.Status(order.CurrentState) : !mission ? "N/A" : stage switch
            {
                MissionManager.Stage.Boarding => "Boarding",
                MissionManager.Stage.ToDropoff => "On board",
                MissionManager.Stage.Result => "Dropped off",
                MissionManager.Stage.Idle => "No passenger" ,
                _ => "Waiting for pickup"
            });
            Write(pickup, order ? order.Pickup ?? "N/A" : mission && mission.ActivePickup ? mission.ActivePickup.name : "N/A");
            Write(dropoff, order ? order.Customer ?? "N/A" : mission && mission.ActiveDropoff ? mission.ActiveDropoff.name : "N/A");
            string destinationName = navigation && navigation.Destination
                ? (!mission || delivery) && !string.IsNullOrEmpty(navigation.DestinationLabel)
                    ? navigation.DestinationLabel
                    : navigation.Destination.name
                : "N/A";
            Write(destination, destinationName);
            float meters = navigation ? navigation.RemainingMeters : -1f;
            Write(distance, meters < 0f ? "N/A" : meters >= 1000f ? $"{meters / 1000f:0.0} km" : $"{meters:0} m");
            Write(progress, order ? order.Instruction : mission ? mission.Instruction : "N/A");

            Write(balance, wallet ? Money(wallet.Balance) : "N/A");
            Write(fare, mission && mission.TryGetTripFare(out int amount, out bool estimated)
                ? estimated ? $"Est. {Money(amount)}" : Money(amount)
                : "N/A");
            Write(earnings, wallet ? Money(wallet.ShiftEarnings) : "N/A");
            Write(expenses, wallet ? Money(wallet.ShiftExpenses) : "N/A");
            if (taxiEarnings) Write(taxiEarnings, wallet ? Money(wallet.TaxiEarnings) : "N/A");
            if (deliveryEarnings) Write(deliveryEarnings, wallet ? Money(wallet.DeliveryEarnings) : "N/A");

            Write(engine, taxi.EngineRunning ? "On" : "Off");
            Write(gear, taxi.Transmission.GearLabel);
            Write(fuelLevel, fuel ? $"{fuel.CurrentLiters:0.0} / {fuel.CapacityLiters:0.#} L" : "N/A");
            Write(condition, taxi.Damage ? $"{taxi.Damage.Condition:P0}" : "N/A");
        }

        private static string Money(int amount) => $"{amount:N0} THB";

        private static void Write(TMP_Text field, string text)
        {
            if (field.text != text) field.text = text;
        }
    }
}
