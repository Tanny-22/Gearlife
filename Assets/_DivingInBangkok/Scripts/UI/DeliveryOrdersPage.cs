using TMPro;
using UnityEngine;
using UnityEngine.UI;
using State = DivingInBangkok.DeliveryOrderManager.State;

namespace DivingInBangkok
{
    public sealed class DeliveryOrdersPage : MonoBehaviour
    {
        [SerializeField] private DeliveryOrderManager manager;
        [SerializeField] private TMP_Text header, details, history;
        [SerializeField] private Button accept, decline, cancel;
        private bool confirmCancel;
        private string feedback;

        public DeliveryOrderManager Manager => manager;

        private void OnEnable()
        {
            confirmCancel = false;
            feedback = null;
            if (manager) Refresh();
        }

        public void Refresh()
        {
            if (!manager) return;
            var state = manager.CurrentState;
            bool available = state == State.Available;
            header.text = available ? "AVAILABLE ORDER" : manager.Busy ? "ACTIVE ORDER" : "DELIVERY STATUS";
            if (available || manager.Busy)
            {
                details.text = $"#{manager.OrderId:000} · {Status(state)}\n{manager.Restaurant}\nPickup: {manager.Pickup}\nDrop-off: {manager.Customer}\n{manager.RouteMeters:0} m · ETA {manager.TargetSeconds / 60f:0.0} min\nEstimated reward: {manager.EstimatedReward} THB\n{feedback ?? manager.Instruction}";
            }
            else details.text = feedback ?? manager.Instruction;

            history.text = manager.History;
            accept.gameObject.SetActive(available);
            decline.gameObject.SetActive(available && !confirmCancel);
            cancel.gameObject.SetActive(manager.CanCancel);
            cancel.GetComponentInChildren<TMP_Text>().text = confirmCancel ? "Confirm cancellation" : "Cancel active order";
        }

        public void Accept()
        {
            feedback = manager.Accept() ? null : "Stop safely before accepting an order.";
            confirmCancel = false;
            Refresh();
        }

        public void Decline()
        {
            feedback = null;
            manager.Decline();
            Refresh();
        }

        public void Cancel()
        {
            if (!confirmCancel)
            {
                confirmCancel = true;
                feedback = "Press Confirm cancellation to end the order without payment.";
            }
            else
            {
                feedback = manager.Cancel() ? null : "Stop safely before cancelling.";
                confirmCancel = false;
            }
            Refresh();
        }

        public static string Status(State state) => state switch
        {
            State.ToPickup => "To restaurant",
            State.Collecting => "Collecting",
            State.ToDropoff => "Picked up",
            State.HandingOff => "Handing off",
            _ => state.ToString()
        };
    }
}
