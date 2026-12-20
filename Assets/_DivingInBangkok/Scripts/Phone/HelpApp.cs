using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// แอปขอความช่วยเหลือ: เรียกน้ำมันฉุกเฉิน/ช่างซ่อมมาที่รถ เสียเงินและต้องรอ
    /// กันติดตายตอนน้ำมันหมดแล้วไม่มีเงิน (ตั้ง "ฟรีถ้าเงินไม่พอ" ได้ต่อบริการ)
    /// </summary>
    public sealed class HelpApp : PhoneApp
    {
        public enum Kind { Fuel, Repair }

        [System.Serializable]
        public sealed class Service
        {
            public string thai = "น้ำมันฉุกเฉิน 5 ลิตร";
            public string english = "Emergency fuel 5 L";
            public Kind kind = Kind.Fuel;
            [Min(0), Tooltip("ราคา (บาท)")] public int price = 250;
            [Min(0f), Tooltip("น้ำมัน: จำนวนลิตร / ซ่อม: ไม่ใช้ (ซ่อมเต็ม)")] public float amount = 5f;
            [Min(0f), Tooltip("รอกี่วินาทีในเกมกว่าจะมาถึง")] public float arriveSeconds = 45f;
            [Tooltip("ถ้าเงินไม่พอ ให้ฟรี (กันติดตาย)")] public bool freeIfCannotPay;
        }

        [Header("บริการ")]
        [SerializeField] private List<Service> services = new List<Service>
        {
            new Service { thai = "น้ำมันฉุกเฉิน 5 ลิตร", english = "Emergency fuel 5 L", kind = Kind.Fuel, price = 250, amount = 5f, arriveSeconds = 45f, freeIfCannotPay = true },
            new Service { thai = "เรียกช่างซ่อมมาที่รถ", english = "Mobile mechanic", kind = Kind.Repair, price = 900, arriveSeconds = 90f }
        };

        [Header("อ้างอิงเกม (เว้นว่าง = หาเอง)")]
        [SerializeField] private VehicleFuel fuel;
        [SerializeField] private VehicleDamage damage;

        [Header("ชิ้นส่วน UI")]
        [SerializeField] private TMP_Text carStatus;
        [SerializeField] private TMP_Text waiting;
        [SerializeField] private PhoneList list;

        private Service coming;
        private float remaining;
        private string message;

        protected override void OnBound()
        {
            if (!fuel) fuel = FindFirstObjectByType<VehicleFuel>();
            if (!damage) damage = FindFirstObjectByType<VehicleDamage>();
        }

        private void Update()
        {
            if (coming == null) return;
            remaining -= Time.deltaTime;
            if (remaining > 0f) return;
            var service = coming;
            coming = null;
            if (service.kind == Kind.Fuel && fuel) fuel.AddFuel(service.amount);
            if (service.kind == Kind.Repair && damage) damage.RepairAll();
            message = null;
            Notify(L("ความช่วยเหลือมาถึงแล้ว", "Help has arrived"), Name(service));
        }

        private void Request(Service service)
        {
            if (coming != null)
            {
                message = L("รอบริการที่เรียกไว้ก่อน", "Wait for the current service first.");
                Refresh();
                return;
            }
            // ไม่ให้เสียเงินฟรี ๆ ถ้ารถไม่ต้องการบริการนี้
            if (service.kind == Kind.Fuel && fuel && fuel.CurrentLiters >= fuel.CapacityLiters - .5f)
            {
                message = L("น้ำมันยังเต็มถัง", "The tank is already full.");
                Refresh();
                return;
            }
            if (service.kind == Kind.Repair && damage && damage.Condition >= .999f)
            {
                message = L("รถยังไม่เสียหาย", "The car is not damaged.");
                Refresh();
                return;
            }
            var wallet = Phone.Wallet;
            bool paid = service.price <= 0 || (wallet && wallet.TrySpend(service.price, Name(service, true), Name(service, false)));
            if (!paid && !service.freeIfCannotPay)
            {
                message = L("เงินไม่พอ", "Not enough money.");
                Refresh();
                return;
            }
            coming = service;
            remaining = service.arriveSeconds;
            message = paid ? null : L("เงินไม่พอ ครั้งนี้ช่วยฟรี", "Not enough money, this one is free.");
            Refresh();
        }

        private static string Name(Service s) => Loc.IsThai || string.IsNullOrEmpty(s.english) ? s.thai : s.english;
        private static string Name(Service s, bool thai) => thai ? s.thai : s.english;

        public override void Refresh()
        {
            string status = Join(fuel ? L($"น้ำมัน {fuel.CurrentLiters:0.0}/{fuel.CapacityLiters:0} ลิตร", $"Fuel {fuel.CurrentLiters:0.0}/{fuel.CapacityLiters:0} L") : null,
                damage ? L($"สภาพรถ {damage.Condition:P0}", $"Condition {damage.Condition:P0}") : null);
            if (carStatus && carStatus.text != status) carStatus.text = status;
            string wait = coming != null
                ? L($"{Name(coming)} กำลังมา อีก {Mathf.CeilToInt(remaining)} วิ (ปิดมือถือเพื่อให้เวลาเดิน)",
                    $"{Name(coming)} arriving in {Mathf.CeilToInt(remaining)}s (close the phone to let time pass)")
                : message ?? "";
            if (waiting && waiting.text != wait) waiting.text = wait;
            if (!list) return;
            list.Begin();
            foreach (var service in services)
            {
                if (service == null) continue;
                var s = service;
                list.Next()?.Set(Name(s), L($"รอประมาณ {s.arriveSeconds:0} วิ", $"About {s.arriveSeconds:0}s"), Money(s.price))
                    .OnClick(coming == null ? () => Request(s) : null);
            }
            list.End();
        }

        private static string Join(string a, string b) =>
            string.IsNullOrEmpty(a) ? b ?? "" : string.IsNullOrEmpty(b) ? a : a + "\n" + b;
    }
}
