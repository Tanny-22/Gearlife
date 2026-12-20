using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// ดาวลูกค้า: ทุกเที่ยว/ออเดอร์ที่จบ ลูกค้าให้ดาว 1-5 เริ่มที่ 5 แล้วหักตามกติกาด้านล่าง
    /// คะแนนเฉลี่ยคิดจากเที่ยวล่าสุดตามจำนวนที่ตั้งไว้
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DriverRating : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Comment
        {
            [Range(1, 5)] public int stars = 5;
            public string thai;
            public string english;
        }

        public struct Review
        {
            public int stars;
            public bool taxi;
            public string customer;
            public string comment;
            public int minuteOfDay;
        }

        [Header("อ้างอิง (เว้นว่าง = หาเอง)")]
        [SerializeField] private MissionManager missions;
        [SerializeField] private DeliveryOrderManager delivery;
        [SerializeField] private WorldTimeManager clock;

        [Header("คะแนน")]
        [SerializeField, Range(1f, 5f), Tooltip("ดาวเริ่มต้นตอนยังไม่มีรีวิว")] private float startingRating = 5f;
        [SerializeField, Min(1), Tooltip("เฉลี่ยจากกี่เที่ยวล่าสุด")] private int averageOverLast = 20;

        [Header("กติกาหักดาว")]
        [SerializeField, Range(0, 4), Tooltip("ส่งช้า")] private int lateStars = 1;
        [SerializeField, Min(1f), Tooltip("ออเดอร์อาหาร: ช้ากว่าเวลาเป้าหมายกี่เท่าถึงนับว่าช้า")] private float deliveryLateRatio = 1.1f;
        [SerializeField, Range(0, 4), Tooltip("ขับหวาดเสียว (ดริฟต์ตอนมีผู้โดยสาร)")] private int unsafeStars = 1;
        [SerializeField, Range(0f, 1f), Tooltip("รถเสียหายระหว่างเที่ยวเกินเท่านี้ = ชน")] private float crashDamage = .03f;
        [SerializeField, Range(0, 4), Tooltip("ชนระหว่างเที่ยว")] private int crashStars = 1;
        [SerializeField, Range(0f, 1f), Tooltip("เสียหายเกินเท่านี้ = ชนหนัก หักเพิ่มอีก")] private float heavyCrashDamage = .12f;
        [SerializeField, Range(0, 4)] private int heavyCrashStars = 1;
        [SerializeField, Tooltip("ออเดอร์หมดเวลา ได้ 1 ดาว")] private bool expiredOrderIsOneStar = true;

        [Header("คำรีวิวตามจำนวนดาว (สุ่มจากที่ตรงดาว)")]
        [SerializeField] private List<Comment> comments = new List<Comment>
        {
            new Comment { stars = 5, thai = "ขับดีมาก ถึงไว ขอบคุณค่ะ", english = "Great ride, fast and smooth!" },
            new Comment { stars = 5, thai = "พี่ใจเย็นสมชื่อเลย", english = "So calm, true to the name." },
            new Comment { stars = 4, thai = "โอเคครับ ช้าไปนิด", english = "Good, a little slow." },
            new Comment { stars = 3, thai = "พอใช้ได้", english = "It was okay." },
            new Comment { stars = 2, thai = "ขับน่ากลัวไปหน่อย", english = "A bit scary." },
            new Comment { stars = 1, thai = "แย่มาก ไม่เรียกอีกแล้ว", english = "Terrible, never again." }
        };

        private readonly List<Review> reviews = new List<Review>();

        public event System.Action<Review> Rated;

        public float Average
        {
            get
            {
                if (reviews.Count == 0) return startingRating;
                int count = Mathf.Min(averageOverLast, reviews.Count);
                float sum = 0f;
                for (int i = reviews.Count - count; i < reviews.Count; i++) sum += reviews[i].stars;
                return sum / count;
            }
        }

        public int Count => reviews.Count;
        /// <summary>รีวิวทั้งหมด ล่าสุดอยู่ท้าย</summary>
        public IReadOnlyList<Review> Reviews => reviews;

        private void Awake()
        {
            if (!missions) missions = FindFirstObjectByType<MissionManager>();
            if (!delivery) delivery = FindFirstObjectByType<DeliveryOrderManager>();
            if (!clock) clock = FindFirstObjectByType<WorldTimeManager>();
        }

        private void OnEnable()
        {
            if (missions) missions.TripCompleted += OnTrip;
            if (delivery) delivery.OrderFinished += OnOrder;
        }

        private void OnDisable()
        {
            if (missions) missions.TripCompleted -= OnTrip;
            if (delivery) delivery.OrderFinished -= OnOrder;
        }

        private void OnTrip(MissionManager.TripReport trip)
        {
            int stars = 5;
            if (trip.latePenalty > 0) stars -= lateStars;
            if (trip.unsafeCost > 0) stars -= unsafeStars;
            stars -= CrashStars(trip.damageTaken);
            Add(stars, true, trip.dropoff);
        }

        private void OnOrder(DeliveryOrderManager.DeliveryReport order)
        {
            if (order.result == DeliveryOrderManager.State.Cancelled) return;
            int stars = 5;
            if (order.result == DeliveryOrderManager.State.Failed)
                stars = expiredOrderIsOneStar ? 1 : 5 - lateStars;
            else
            {
                if (order.lateRatio > deliveryLateRatio) stars -= lateStars;
                stars -= CrashStars(order.damageTaken);
            }
            Add(stars, false, order.customer);
        }

        private int CrashStars(float damage)
        {
            int lost = 0;
            if (damage >= crashDamage) lost += crashStars;
            if (damage >= heavyCrashDamage) lost += heavyCrashStars;
            return lost;
        }

        /// <summary>เพิ่มรีวิวเอง (เช่น จากระบบอื่นในอนาคต)</summary>
        public void Add(int stars, bool taxi, string customer) => Add(stars, taxi, customer, null);

        /// <summary>เพิ่มรีวิวพร้อมคำพูดของลูกค้า (ว่าง = สุ่มจากรายการตามจำนวนดาว)</summary>
        public void Add(int stars, bool taxi, string customer, string comment)
        {
            stars = Mathf.Clamp(stars, 1, 5);
            var review = new Review
            {
                stars = stars,
                taxi = taxi,
                customer = string.IsNullOrEmpty(customer) ? (taxi ? "Passenger" : "Customer") : customer,
                comment = string.IsNullOrEmpty(comment) ? PickComment(stars) : comment,
                minuteOfDay = clock ? clock.MinuteOfDay : -1
            };
            reviews.Add(review);
            if (reviews.Count > 200) reviews.RemoveAt(0);
            Rated?.Invoke(review);
        }

        private string PickComment(int stars)
        {
            var matches = comments.FindAll(c => c != null && c.stars == stars);
            if (matches.Count == 0) return "";
            var pick = matches[Random.Range(0, matches.Count)];
            return Loc.IsThai || string.IsNullOrEmpty(pick.english) ? pick.thai : pick.english;
        }
    }
}
