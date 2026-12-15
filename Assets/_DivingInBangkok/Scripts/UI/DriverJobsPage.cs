using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Job = DivingInBangkok.DriverJobManager.Job;

namespace DivingInBangkok
{
    public sealed class DriverJobsPage : MonoBehaviour
    {
        [SerializeField] private DriverJobManager manager;
        [SerializeField] private TMP_Text taxiStatus, deliveryStatus, notice;
        [SerializeField] private Button taxiSelect, deliverySelect, declineTaxi, requestTaxi, ordersButton;
        private string feedback;

        public bool Available => manager && manager.isActiveAndEnabled;
        public bool IsDelivery => manager && manager.ActiveJob == Job.FoodDelivery;

        private void OnEnable()
        {
            feedback = null;
            if (manager) Refresh();
        }

        public void Refresh()
        {
            bool taxi = !IsDelivery;
            taxiStatus.text = taxi ? "Active job" : "Available";
            deliveryStatus.text = taxi ? "Available" : "Active job";
            taxiSelect.interactable = !taxi;
            deliverySelect.interactable = taxi;
            declineTaxi.gameObject.SetActive(manager.HasTaxiOffer);
            requestTaxi.gameObject.SetActive(manager.CanRequestTaxi);
            if (ordersButton) ordersButton.gameObject.SetActive(IsDelivery);
            notice.text = feedback ?? (taxi ? manager.SwitchProblem(Job.FoodDelivery) ??
                "Choose a job to continue." : "Open Orders to choose a delivery.");
        }

        public void SelectTaxi()
        {
            manager.TrySelect(Job.Taxi, out feedback);
            Refresh();
        }

        public void SelectDelivery()
        {
            manager.TrySelect(Job.FoodDelivery, out feedback);
            if (IsDelivery) feedback = null;
            Refresh();
        }

        public void DeclinePickup()
        {
            manager.TryDeclineTaxi(out feedback);
            Refresh();
        }

        public void RequestPickup()
        {
            manager.TryRequestTaxi(out feedback);
            Refresh();
        }
    }
}
