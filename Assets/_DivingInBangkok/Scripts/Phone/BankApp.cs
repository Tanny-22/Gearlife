using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>แอปธนาคาร: ยอดเงิน, เงินเข้า/ออกวันนี้, รายการเงินเข้าออกล่าสุด</summary>
    public sealed class BankApp : PhoneApp
    {
        [Header("ตั้งค่า")]
        [SerializeField, Min(5), Tooltip("แสดงกี่รายการล่าสุด")] private int maxRows = 40;
        [SerializeField, Tooltip("แจ้งเตือนเมื่อมีเงินเข้า")] private bool notifyIncome = true;
        [SerializeField, Tooltip("แจ้งเตือนเมื่อมีเงินออก")] private bool notifyExpense = true;

        [Header("ชิ้นส่วน UI")]
        [SerializeField] private TMP_Text balance;
        [SerializeField] private TMP_Text incomeToday;
        [SerializeField] private TMP_Text expenseToday;
        [SerializeField] private PhoneList history;

        private Wallet wallet;

        protected override void OnBound()
        {
            wallet = Phone.Wallet;
            if (wallet) wallet.TransactionAdded += OnTransaction;
        }

        private void OnDestroy()
        {
            if (wallet) wallet.TransactionAdded -= OnTransaction;
        }

        private void OnTransaction(Wallet.Transaction item)
        {
            if (item.amount > 0 && notifyIncome)
                Notify(L($"เงินเข้า +{item.amount:N0} บาท", $"Received +{item.amount:N0} THB"), item.Label);
            else if (item.amount < 0 && notifyExpense)
                Notify(L($"เงินออก -{-item.amount:N0} บาท", $"Paid -{-item.amount:N0} THB"), item.Label);
            if (IsVisible) Refresh();
        }

        public override void Refresh()
        {
            if (!wallet) return;
            Write(balance, Money(wallet.Balance));
            Write(incomeToday, "+" + Money(wallet.ShiftEarnings));
            Write(expenseToday, "-" + Money(wallet.ShiftExpenses));
            if (!history) return;
            history.Begin();
            var items = wallet.History;
            for (int i = items.Count - 1, shown = 0; i >= 0 && shown < maxRows; i--, shown++)
            {
                var item = items[i];
                string time = item.minuteOfDay >= 0 ? Clock(item.minuteOfDay) : "";
                string sub = Join(time, L("คงเหลือ ", "Balance ") + Money(item.balanceAfter));
                var row = history.Next();
                if (!row) break;
                row.Set(item.Label, sub, (item.amount > 0 ? "+" : "-") + $"{Mathf.Abs(item.amount):N0}")
                   .ValueStyle(item.amount > 0 ? PhoneSkin.TextSlot.Positive : PhoneSkin.TextSlot.Negative, Phone.Skin);
            }
            history.End();
        }

        private static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : a + " · " + b;

        private static void Write(TMP_Text field, string text)
        {
            if (field && field.text != text) field.text = text;
        }
    }
}
