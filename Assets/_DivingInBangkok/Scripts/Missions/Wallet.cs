using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class Wallet : MonoBehaviour
    {
        /// <summary>รายการเงินเข้า/ออก 1 รายการ (amount บวก = เงินเข้า, ลบ = เงินออก)</summary>
        [System.Serializable]
        public struct Transaction
        {
            public int amount;
            public string thai;
            public string english;
            public int minuteOfDay;
            public int balanceAfter;
            public string Label => Loc.IsThai || string.IsNullOrEmpty(english) ? thai : english;
        }

        [SerializeField, Min(0)] private int startingBalance;
        [SerializeField, Tooltip("ใช้ประทับเวลาในรายการเงิน (เว้นว่าง = หาเอง)")] private WorldTimeManager clock;
        [SerializeField, Min(10), Tooltip("เก็บประวัติล่าสุดกี่รายการ")] private int historySize = 100;
        private readonly HashSet<int> paidTrips = new HashSet<int>();
        private readonly HashSet<int> paidOrders = new HashSet<int>();
        private readonly List<Transaction> history = new List<Transaction>();

        public event System.Action<int> BalanceChanged;
        public event System.Action<Transaction> TransactionAdded;

        public int Balance { get; private set; }
        public int ShiftEarnings { get; private set; }
        public int ShiftExpenses { get; private set; }
        public int TaxiEarnings { get; private set; }
        public int TaxiTripsCompleted { get; private set; }
        public int DeliveryEarnings { get; private set; }
        /// <summary>ประวัติ ล่าสุดอยู่ท้ายรายการ</summary>
        public IReadOnlyList<Transaction> History => history;

        private void Awake()
        {
            Balance = startingBalance;
            if (!clock) clock = FindFirstObjectByType<WorldTimeManager>();
        }

        public bool TrySpend(int amount) => TrySpend(amount, "ค่าใช้จ่าย", "Expense");

        public bool TrySpend(int amount, string thai, string english)
        {
            if (amount <= 0 || amount > Balance) return false;
            Balance -= amount;
            ShiftExpenses += amount;
            Record(-amount, thai, english);
            BalanceChanged?.Invoke(Balance);
            return true;
        }

        public bool CreditFare(int tripId, int amount)
        {
            if (tripId <= 0 || amount < 0 || !paidTrips.Add(tripId))
                return false;

            TaxiEarnings += amount;
            TaxiTripsCompleted++;
            CreditEarnings(amount, $"ค่าโดยสาร #{tripId}", $"Taxi fare #{tripId}");
            return true;
        }

        public bool CreditDelivery(int orderId, int amount)
        {
            if (orderId <= 0 || amount < 0 || !paidOrders.Add(orderId)) return false;
            DeliveryEarnings += amount;
            CreditEarnings(amount, $"ค่าส่งอาหาร #{orderId:000}", $"Food delivery #{orderId:000}");
            return true;
        }

        /// <summary>เงินเข้าอื่น ๆ (เช่น โบนัส เงินจากครอบครัว)</summary>
        public void Credit(int amount, string thai, string english)
        {
            if (amount > 0) CreditEarnings(amount, thai, english);
        }

        private void CreditEarnings(int amount, string thai, string english)
        {
            Balance += amount;
            ShiftEarnings += amount;
            Record(amount, thai, english);
            BalanceChanged?.Invoke(Balance);
        }

        private void Record(int amount, string thai, string english)
        {
            var item = new Transaction
            {
                amount = amount,
                thai = thai,
                english = english,
                minuteOfDay = clock ? clock.MinuteOfDay : -1,
                balanceAfter = Balance
            };
            history.Add(item);
            if (history.Count > historySize) history.RemoveAt(0);
            TransactionAdded?.Invoke(item);
        }
    }
}
