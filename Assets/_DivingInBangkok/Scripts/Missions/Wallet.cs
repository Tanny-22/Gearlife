using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class Wallet : MonoBehaviour
    {
        [SerializeField, Min(0)] private int startingBalance;
        private readonly HashSet<int> paidTrips = new HashSet<int>();
        private readonly HashSet<int> paidOrders = new HashSet<int>();

        public event System.Action<int> BalanceChanged;

        public int Balance { get; private set; }
        public int ShiftEarnings { get; private set; }
        public int ShiftExpenses { get; private set; }
        public int TaxiEarnings { get; private set; }
        public int TaxiTripsCompleted { get; private set; }
        public int DeliveryEarnings { get; private set; }

        private void Awake() => Balance = startingBalance;

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > Balance) return false;
            Balance -= amount;
            ShiftExpenses += amount;
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public bool CreditFare(int tripId, int amount)
        {
            if (tripId <= 0 || amount < 0 || !paidTrips.Add(tripId))
                return false;

            TaxiEarnings += amount;
            TaxiTripsCompleted++;
            CreditEarnings(amount);
            return true;
        }

        public bool CreditDelivery(int orderId, int amount)
        {
            if (orderId <= 0 || amount < 0 || !paidOrders.Add(orderId)) return false;
            DeliveryEarnings += amount;
            CreditEarnings(amount);
            return true;
        }

        private void CreditEarnings(int amount)
        {
            Balance += amount;
            ShiftEarnings += amount;
            BalanceChanged?.Invoke(Balance);
        }
    }
}
