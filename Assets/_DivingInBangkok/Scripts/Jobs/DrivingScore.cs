using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// ดาวตามการขับ: เริ่มที่ 5 ดาว
    /// หลอดแรงกระชาก (Meter 0-1) ขึ้นตอนเบรก/เร่ง/เลี้ยวแรง ลงเองเมื่อขับนุ่ม หลอดเต็ม = หักดาว 1 ครั้ง
    /// ชน ชนคน ดริฟต์ ขับเร็วเกินนาน มาช้า = หักทันที
    /// ทุกค่าแก้ได้ใน Inspector
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrivingScore : MonoBehaviour
    {
        public enum Issue { Crash, HardBrake, HardAcceleration, SharpTurn, Speeding, Drift, HitPedestrian, Late }

        [System.Serializable]
        public sealed class Rule
        {
            public Issue issue;
            [Tooltip("เปิด/ปิดกติกานี้")] public bool enabled = true;
            [Min(0f), Tooltip("หักกี่ดาวต่อครั้ง (เบรก/เร่ง/เลี้ยว = ต่อหลอดเต็ม 1 ครั้ง)")] public float stars = .5f;
            [Tooltip("ผู้โดยสารพูด (ไทย)")] public string thai;
            [Tooltip("ผู้โดยสารพูด (อังกฤษ)")] public string english;
        }

        public struct Event
        {
            public Issue issue;
            public float stars;
            public float starsNow;
            public string line;
        }

        [Header("อ้างอิง (เว้นว่าง = หาเอง)")]
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private IncidentManager incidents;

        [Header("หลอดแรงกระชาก: แรงที่ยังไม่ทำให้หลอดขึ้น (m/s²)")]
        [SerializeField, Min(1f), Tooltip("เบรกไม่เกินนี้หลอดไม่ขึ้น (กด S เต็มที่ ≈ 6)")] private float softBrake = 3.5f;
        [SerializeField, Min(1f), Tooltip("เร่งไม่เกินนี้หลอดไม่ขึ้น")] private float softAcceleration = 3.5f;
        [SerializeField, Min(1f), Tooltip("แรงเหวี่ยงข้างไม่เกินนี้หลอดไม่ขึ้น")] private float softTurn = 4.5f;
        [SerializeField, Min(0f), Tooltip("เบรกที่ความเร็วต่ำกว่านี้ (กม./ชม.) ไม่นับ เช่น ชะลอเข้าจอด")] private float brakeIgnoreBelowKph = 10f;
        [SerializeField, Min(1f), Tooltip("เบรกที่ความเร็วตั้งแต่นี้ (กม./ชม.) นับเต็ม")] private float brakeFullAtKph = 25f;

        [Header("หลอดแรงกระชาก: ความเร็วหลอด")]
        [SerializeField, Min(.1f), Tooltip("หลอดขึ้นเร็วแค่ไหน (มากขึ้น = เต็มไวขึ้น)")] private float fillSpeed = 1.6f;
        [SerializeField, Min(.05f), Tooltip("หลอดลงต่อวินาทีเมื่อขับนุ่ม (1 = ทั้งหลอด)")] private float drainSpeed = .5f;
        [SerializeField, Range(0f, .95f), Tooltip("หลอดเต็มแล้ว ต้องลดต่ำกว่าเท่านี้ก่อน ถึงโดนหักครั้งใหม่ได้")] private float resetLevel = .5f;

        [Header("อื่น ๆ")]
        [SerializeField, Min(10f), Tooltip("ขับเร็วเกิน (กม./ชม.)")] private float speedLimitKph = 60f;
        [SerializeField, Min(1f), Tooltip("ขับเร็วเกินติดกันกี่วินาทีถึงนับ 1 ครั้ง")] private float speedingSeconds = 4f;
        [SerializeField, Min(.2f), Tooltip("ดริฟต์ติดกันกี่วินาทีถึงนับ 1 ครั้ง")] private float driftSeconds = .8f;
        [SerializeField, Range(.001f, .2f), Tooltip("รถเสียหายเกินเท่านี้ในครั้งเดียว = ชน (1 = พังหมด)")] private float crashDamage = .005f;
        [SerializeField, Min(1f), Tooltip("ถึงช้ากว่า ETA กี่เท่าถึงนับว่าช้า")] private float lateRatio = 1.25f;
        [SerializeField, Range(.02f, .5f), Tooltip("ความนุ่มของการวัดแรง (วินาที)")] private float smoothing = .15f;

        [Header("ดาวที่หัก และคำบ่น")]
        [SerializeField] private List<Rule> rules = new List<Rule>
        {
            new Rule { issue = Issue.Crash, stars = 1f, thai = "โอ๊ย! ชนอีกแล้ว", english = "Ouch! You hit something." },
            new Rule { issue = Issue.HardBrake, stars = .5f, thai = "เบรกแรงจัง หัวแทบทิ่ม", english = "Easy on the brakes!" },
            new Rule { issue = Issue.HardAcceleration, stars = .5f, thai = "ออกตัวแรงไปนะ", english = "Whoa, smooth start please." },
            new Rule { issue = Issue.SharpTurn, stars = .5f, thai = "เลี้ยวเหวี่ยงมาก", english = "That turn was too sharp." },
            new Rule { issue = Issue.Speeding, enabled = false, stars = .5f, thai = "ขับเร็วไปแล้ว ช้าลงหน่อย", english = "You're going too fast." },
            new Rule { issue = Issue.Drift, stars = 1f, thai = "นี่แท็กซี่หรือรถแข่ง!?", english = "Is this a taxi or a race car!?" },
            new Rule { issue = Issue.HitPedestrian, stars = 3f, thai = "ชนคนแล้ว! จอดเดี๋ยวนี้!", english = "You hit someone! Stop now!" },
            new Rule { issue = Issue.Late, stars = 1f, thai = "มาช้ากว่าที่บอกเยอะเลย", english = "Much later than promised." },
        };

        private readonly List<Event> events = new List<Event>();
        private Rigidbody body;
        private Vector3 lastVelocity, smoothAccel;
        private float lastCondition, speedingTimer, driftTimer, lost;
        private int lastIncidents;
        private bool tracking, settled, locked;
        private Issue strongest = Issue.HardBrake;

        /// <summary>โดนหักดาว (ให้หน้าจอแจ้งเตือน)</summary>
        public event System.Action<Event> Raised;

        public bool Tracking => tracking;
        public IReadOnlyList<Event> Events => events;
        /// <summary>หลอดแรงกระชาก 0-1 (1 = เต็ม โดนหัก)</summary>
        public float Meter { get; private set; }
        /// <summary>หลอดเพิ่งเต็ม รอลดลงก่อนนับใหม่</summary>
        public bool MeterLocked => locked;
        /// <summary>ดาวตอนนี้ (ทีละครึ่งดาว)</summary>
        public float LiveStars => Mathf.Clamp(5f - lost, 1f, 5f);

        private void Awake()
        {
            if (!taxi) taxi = FindFirstObjectByType<TaxiPowertrain>();
            if (!incidents) incidents = FindFirstObjectByType<IncidentManager>();
            if (taxi) body = taxi.GetComponent<Rigidbody>();
        }

        public void Begin()
        {
            events.Clear();
            tracking = true;
            settled = locked = false;
            lost = Meter = 0f;
            speedingTimer = driftTimer = 0f;
            lastCondition = taxi && taxi.Damage ? taxi.Damage.Condition : 1f;
            lastIncidents = incidents ? incidents.IncidentCount : 0;
        }

        /// <summary>จบเที่ยว: คืนจำนวนดาว 1-5 และคำบ่นที่หนักสุด</summary>
        public int Finish(float secondsTaken, float etaSeconds, out string worstLine)
        {
            if (etaSeconds > 0f && secondsTaken > etaSeconds * lateRatio) Hit(Issue.Late);
            tracking = false;
            Meter = 0f;
            worstLine = null;
            float worst = 0f;
            foreach (var e in events)
                if (e.stars > worst) { worst = e.stars; worstLine = e.line; }
            // รีวิวเก็บเป็นดาวเต็ม: ปัดลง (4.5 = 4 ดาว) ได้ 5 ดาวต้องไม่โดนหักเลย
            int stars = Mathf.Clamp(Mathf.FloorToInt(LiveStars + .001f), 1, 5);
            if (stars >= 5) worstLine = null; // ได้ 5 ดาว ให้ใช้คำชมแทนคำบ่น
            return stars;
        }

        public void Cancel() { tracking = false; Meter = 0f; }

        private void FixedUpdate()
        {
            if (!tracking || !body) return;
            float dt = Time.fixedDeltaTime;
            if (dt <= 0f) return;

            Vector3 velocity = body.linearVelocity;
            if (!settled) { lastVelocity = velocity; smoothAccel = Vector3.zero; settled = true; return; }
            Vector3 accel = (velocity - lastVelocity) / dt;
            lastVelocity = velocity;
            smoothAccel = Vector3.Lerp(smoothAccel, accel, 1f - Mathf.Exp(-dt / smoothing));

            // หักทันที
            bool crashed = false;
            if (taxi.Damage)
            {
                float condition = taxi.Damage.Condition;
                if (lastCondition - condition >= crashDamage) { Hit(Issue.Crash); crashed = true; }
                if (condition > lastCondition || crashed) lastCondition = condition;
            }
            if (incidents && incidents.IncidentCount > lastIncidents)
            {
                lastIncidents = incidents.IncidentCount;
                Hit(Issue.HitPedestrian);
                crashed = true;
            }
            driftTimer = taxi.IsDrifting ? driftTimer + dt : 0f;
            if (driftTimer >= driftSeconds) { Hit(Issue.Drift); driftTimer = -5f; }

            speedingTimer = taxi.SpeedKph > speedLimitKph ? speedingTimer + dt : 0f;
            if (speedingTimer >= speedingSeconds) { Hit(Issue.Speeding); speedingTimer = 0f; }

            if (crashed) { smoothAccel = Vector3.zero; return; } // แรงกระแทกตอนชนไม่นับเป็นเบรก

            // หลอดแรงกระชาก
            Vector3 forward = Vector3.ProjectOnPlane(taxi.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            float along = Vector3.Dot(smoothAccel, forward);
            float side = Mathf.Abs(Vector3.Dot(smoothAccel, right));
            bool reversing = Vector3.Dot(velocity, forward) < -.5f;

            float brakeWeight = Mathf.InverseLerp(brakeIgnoreBelowKph, Mathf.Max(brakeIgnoreBelowKph + 1f, brakeFullAtKph), taxi.SpeedKph);
            float brake = reversing ? 0f : -along * brakeWeight / softBrake;
            float push = reversing ? 0f : along / softAcceleration;
            float turn = taxi.SpeedMetersPerSecond > 3f ? side / softTurn : 0f;

            float intensity = brake;
            Issue cause = Issue.HardBrake;
            if (push > intensity) { intensity = push; cause = Issue.HardAcceleration; }
            if (turn > intensity) { intensity = turn; cause = Issue.SharpTurn; }

            if (intensity > 1f)
            {
                Meter = Mathf.Min(1f, Meter + fillSpeed * (intensity - 1f) * dt);
                strongest = cause;
            }
            else Meter = Mathf.Max(0f, Meter - drainSpeed * dt);

            if (locked && Meter < resetLevel) locked = false;
            if (!locked && Meter >= 1f)
            {
                locked = true;
                Hit(strongest);
            }
        }

        private void Hit(Issue issue)
        {
            Rule rule = rules.Find(r => r != null && r.issue == issue);
            if (rule == null || !rule.enabled) return;
            lost += rule.stars;
            var e = new Event
            {
                issue = issue,
                stars = rule.stars,
                starsNow = LiveStars,
                line = Loc.IsThai || string.IsNullOrEmpty(rule.english) ? rule.thai : rule.english
            };
            events.Add(e);
            Raised?.Invoke(e);
        }
    }
}
