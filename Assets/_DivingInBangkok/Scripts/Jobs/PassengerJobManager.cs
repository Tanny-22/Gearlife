using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// งานรับส่งผู้โดยสาร (ระบบใหม่): มีงานเข้า → รับ/ไม่รับ → ไปรับ → ผู้โดยสารขึ้นรถ → ไปส่ง → จ่ายเงิน + ดาวตามการขับ
    /// ปรับตัวเลขทั้งหมดได้ใน Inspector
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PassengerJobManager : MonoBehaviour
    {
        public enum State { Offline, Searching, Offered, ToPickup, Boarding, ToDropoff, Alighting, Finished }

        public struct Offer
        {
            public int id;
            public JobStop pickup, dropoff;
            public float pickupMeters, tripMeters, etaSeconds;
            public int fare;
        }

        public struct Report
        {
            public int id, fare, tip, stars;
            public float seconds, etaSeconds, meters;
            public string pickup, dropoff, comment;
        }

        [Header("เริ่มงาน")]
        [SerializeField, Tooltip("เข้าฉากแล้วเปิดรับงานเลย")] private bool onDutyAtStart = true;
        [SerializeField, Min(0f), Tooltip("เข้าฉากแล้วงานแรกเข้าในกี่วินาที")] private float firstOfferDelay = 5f;
        [SerializeField, Min(1f), Tooltip("จบ/ปฏิเสธงานแล้ว งานถัดไปเข้าในกี่วินาที")] private float offerInterval = 12f;
        [SerializeField, Min(0f), Tooltip("เวลาตัดสินใจรับงาน (วินาที) 0 = ไม่จำกัด")] private float decisionSeconds = 30f;

        [Header("สุ่มงาน (ระยะตามถนน หน่วยเมตร)")]
        [SerializeField, Min(50f), Tooltip("จุดรับอยู่ห่างรถไม่เกิน")] private float maxPickupMeters = 900f;
        [SerializeField, Min(50f), Tooltip("ระยะเที่ยวสั้นสุด")] private float minTripMeters = 400f;
        [SerializeField, Min(100f), Tooltip("ระยะเที่ยวยาวสุด")] private float maxTripMeters = 3000f;

        [Header("ค่าโดยสาร (คิดตอนเสนองาน ได้เท่านี้แน่นอน)")]
        [SerializeField, Min(0), Tooltip("ค่าเริ่มต้น (บาท)")] private int baseFare = 35;
        [SerializeField, Min(0f), Tooltip("บาทต่อกิโลเมตร")] private float bahtPerKm = 10f;
        [SerializeField, Min(0), Tooltip("ค่าโดยสารขั้นต่ำ (บาท)")] private int minimumFare = 45;
        [SerializeField, Min(0), Tooltip("ทิปเมื่อได้ 5 ดาว (บาท)")] private int fiveStarTip = 10;

        [Header("ETA (เวลาที่บอกผู้โดยสาร)")]
        [SerializeField, Min(5f), Tooltip("ความเร็วเฉลี่ยที่ใช้คิด ETA (กม./ชม.)")] private float etaKph = 30f;
        [SerializeField, Min(0f), Tooltip("เวลาเผื่อ (วินาที)")] private float etaBufferSeconds = 20f;

        [Header("การจอดรับส่ง")]
        [SerializeField, Min(.05f), Tooltip("ถือว่ารถหยุดเมื่อช้ากว่า (เมตร/วินาที)")] private float stoppedSpeed = .5f;
        [SerializeField, Min(0f), Tooltip("ต้องหยุดนิ่งกี่วินาที")] private float holdSeconds = .7f;
        [SerializeField, Tooltip("ต้องดึงเบรกมือหรือเข้าเกียร์ P ด้วย")] private bool requireParked;
        [SerializeField, Min(.5f), Tooltip("แสดงผลเที่ยวกี่วินาทีก่อนหางานต่อ")] private float resultSeconds = 4f;

        [Header("อ้างอิง (เว้นว่าง = หาเอง)")]
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private RoadGraph graph;
        [SerializeField] private GpsNavigator gps;
        [SerializeField] private Wallet wallet;
        [SerializeField] private DrivingScore score;
        [SerializeField] private DriverRating rating;
        [SerializeField] private PassengerNPC passenger;
        [SerializeField] private VehicleDoorController doors;
        [SerializeField, Tooltip("จุดประตูผู้โดยสารที่ตัวรถ")] private Transform passengerDoor;
        [SerializeField, Tooltip("ตัวผู้โดยสารที่นั่งเบาะหลัง (ขึ้นตอนกำลังไปส่ง)")] private GameObject seatedPassenger;
        [SerializeField, Tooltip("จุดรับส่งทั้งหมด (เว้นว่าง = หาทุกจุดในฉาก)")] private List<JobStop> stops = new List<JobStop>();

        private float timer, holdTimer, tripSeconds, tripMeters;
        private int nextId = 1;
        private bool walkStarted, closing;
        private Vector3 lastPosition;

        public event System.Action<State> StateChanged;
        public event System.Action<Offer> OfferCreated;
        public event System.Action<Report> TripFinished;

        public State CurrentState { get; private set; }
        public Offer CurrentOffer { get; private set; }
        public Report LastReport { get; private set; }
        public float DecisionRemaining { get; private set; }
        public float DecisionSeconds => decisionSeconds;
        public float TripSeconds => tripSeconds;
        public int CompletedTrips { get; private set; }
        public bool OnDuty => CurrentState != State.Offline;
        public bool HasOffer => CurrentState == State.Offered;
        public bool Busy => CurrentState is State.ToPickup or State.Boarding or State.ToDropoff or State.Alighting;
        public bool CanCancel => CurrentState == State.ToPickup;
        public DrivingScore Score => score;
        public IReadOnlyList<JobStop> Stops => stops;

        private static string L(string th, string en) => Loc.IsThai ? th : en;

        public string StageTitle => CurrentState switch
        {
            State.Offline => L("ปิดรับงาน", "Off duty"),
            State.Searching => L("กำลังหางาน", "Looking for rides"),
            State.Offered => L("มีผู้โดยสารเรียกรถ", "Ride request"),
            State.ToPickup => L("ไปรับผู้โดยสาร", "Pick up passenger"),
            State.Boarding => L("ผู้โดยสารกำลังขึ้นรถ", "Passenger boarding"),
            State.ToDropoff => L("ไปส่งผู้โดยสาร", "Drop off passenger"),
            State.Alighting => L("ผู้โดยสารกำลังลง", "Passenger leaving"),
            _ => L("ส่งผู้โดยสารแล้ว", "Trip complete")
        };

        public string Instruction
        {
            get
            {
                switch (CurrentState)
                {
                    case State.ToPickup:
                    case State.ToDropoff:
                        var stop = CurrentState == State.ToPickup ? CurrentOffer.pickup : CurrentOffer.dropoff;
                        if (!stop) return "";
                        if (!stop.Contains(taxi.transform.position)) return L("ขับตาม GPS ไปที่ ", "Follow the GPS to ") + stop.DisplayName;
                        return StopProblem() ?? L("หยุดรถนิ่ง ๆ สักครู่", "Hold still for a moment.");
                    case State.Boarding: return L("รอผู้โดยสารขึ้นรถ อย่าขยับรถ", "Wait for the passenger to get in.");
                    case State.Alighting: return L("รอผู้โดยสารลงจากรถ", "Wait for the passenger to get out.");
                    case State.Finished:
                        return L($"ได้ {LastReport.fare + LastReport.tip} บาท · {LastReport.stars} ดาว",
                                 $"Earned {LastReport.fare + LastReport.tip} THB · {LastReport.stars} stars");
                    default: return "";
                }
            }
        }

        private void Awake()
        {
            if (!taxi) taxi = FindFirstObjectByType<TaxiPowertrain>();
            if (!graph) graph = FindFirstObjectByType<RoadGraph>();
            if (!gps) gps = FindFirstObjectByType<GpsNavigator>();
            if (!wallet) wallet = FindFirstObjectByType<Wallet>();
            if (!score) score = GetComponent<DrivingScore>();
            if (seatedPassenger) seatedPassenger.SetActive(false);
            if (!rating) rating = FindFirstObjectByType<DriverRating>();
            if (stops.Count == 0) stops.AddRange(FindObjectsByType<JobStop>(FindObjectsSortMode.InstanceID));
            stops.RemoveAll(s => !s);
        }

        private void Start()
        {
            if (passenger) passenger.Hide();
            if (onDutyAtStart) GoOnDuty(firstOfferDelay);
        }

        // ---------------- คำสั่งจากแอป ----------------

        public void GoOnDuty(float delay = 0f)
        {
            if (OnDuty) return;
            timer = delay;
            SetState(State.Searching);
        }

        public bool GoOffDuty()
        {
            if (Busy) return false;
            SetState(State.Offline);
            return true;
        }

        /// <summary>ขอให้หางานเดี๋ยวนี้</summary>
        public void FindNow()
        {
            if (CurrentState == State.Offline) GoOnDuty();
            if (CurrentState == State.Searching) timer = 0f;
        }

        public bool Accept()
        {
            if (CurrentState != State.Offered) return false;
            if (passenger) passenger.WaitAt(CurrentOffer.pickup.PassengerAnchor.position);
            holdTimer = 0f;
            gps.SetDestination(CurrentOffer.pickup.transform, CurrentOffer.pickup.DisplayName);
            SetState(State.ToPickup);
            return true;
        }

        public bool Decline()
        {
            if (CurrentState != State.Offered) return false;
            timer = offerInterval;
            SetState(State.Searching);
            return true;
        }

        public bool Cancel()
        {
            if (!CanCancel) return false;
            ClearTrip();
            timer = offerInterval;
            SetState(State.Searching);
            return true;
        }

        // ---------------- ทำงานทุกเฟรม ----------------

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || !taxi) return;
            switch (CurrentState)
            {
                case State.Searching:
                    timer -= dt;
                    if (timer <= 0f) { if (!TryCreateOffer()) timer = 3f; }
                    break;
                case State.Offered:
                    if (decisionSeconds <= 0f) break;
                    DecisionRemaining -= dt;
                    if (DecisionRemaining <= 0f) Decline();
                    break;
                case State.ToPickup:
                    if (Arrived(CurrentOffer.pickup, dt)) StartBoarding();
                    break;
                case State.Boarding:
                    AdvanceBoarding(dt);
                    break;
                case State.ToDropoff:
                    tripSeconds += dt;
                    Vector3 p = taxi.transform.position;
                    tripMeters += Vector3.ProjectOnPlane(p - lastPosition, Vector3.up).magnitude;
                    lastPosition = p;
                    if (Arrived(CurrentOffer.dropoff, dt)) StartAlighting();
                    break;
                case State.Alighting:
                    AdvanceAlighting(dt);
                    break;
                case State.Finished:
                    timer -= dt;
                    if (timer <= 0f) { timer = offerInterval; SetState(State.Searching); }
                    break;
            }
        }

        private bool TryCreateOffer()
        {
            if (stops.Count < 2 || !graph) return false;
            Vector3 here = taxi.transform.position;
            var pool = new List<JobStop>();
            foreach (var s in stops) if (s && s.Usable) pool.Add(s);
            Shuffle(pool);

            foreach (var pickup in pool)
            {
                if (pickup.Contains(here)) continue;
                if (!graph.TryMeasure(here, taxi ? taxi.transform.forward : (Vector3?)null, pickup.transform.position, pickup.transform.forward, out float toPickup) || toPickup > maxPickupMeters) continue;
                foreach (var dropoff in pool)
                {
                    if (dropoff == pickup) continue;
                    if (!graph.TryMeasure(pickup.transform.position, pickup.transform.forward, dropoff.transform.position, dropoff.transform.forward, out float trip)) continue;
                    if (trip < minTripMeters || trip > maxTripMeters) continue;
                    CurrentOffer = new Offer
                    {
                        id = nextId++,
                        pickup = pickup,
                        dropoff = dropoff,
                        pickupMeters = toPickup,
                        tripMeters = trip,
                        fare = FareFor(trip),
                        etaSeconds = EtaFor(trip)
                    };
                    DecisionRemaining = decisionSeconds;
                    SetState(State.Offered);
                    OfferCreated?.Invoke(CurrentOffer);
                    return true;
                }
            }
            return false;
        }

        public int FareFor(float meters) => Mathf.Max(minimumFare, baseFare + Mathf.RoundToInt(meters / 1000f * bahtPerKm));
        public float EtaFor(float meters) => meters / (etaKph / 3.6f) + etaBufferSeconds;

        private string StopProblem()
        {
            if (!taxi.IsSeated) return L("กลับไปนั่งที่คนขับก่อน", "Return to the driver seat.");
            if (taxi.SpeedMetersPerSecond > stoppedSpeed) return L("หยุดรถให้สนิท", "Stop the car completely.");
            if (requireParked && !taxi.ParkingBrake && !taxi.Transmission.LocksWheels)
                return L("เข้าเกียร์ P หรือดึงเบรกมือ", "Select P or apply the parking brake.");
            return null;
        }

        private bool Arrived(JobStop stop, float dt)
        {
            if (!stop || !stop.Contains(taxi.transform.position) || StopProblem() != null) { holdTimer = 0f; return false; }
            holdTimer += dt;
            return holdTimer >= holdSeconds;
        }

        private void StartBoarding()
        {
            walkStarted = closing = false;
            SetState(State.Boarding);
        }

        private void AdvanceBoarding(float dt)
        {
            // รถขยับระหว่างขึ้น = ผู้โดยสารกลับไปยืนรอ
            if (StopProblem() != null)
            {
                if (passenger) passenger.WaitAt(CurrentOffer.pickup.PassengerAnchor.position);
                if (doors) doors.SetPassengerOpen(false);
                holdTimer = 0f;
                SetState(State.ToPickup);
                return;
            }
            if (!walkStarted)
            {
                if (doors) { doors.SetPassengerOpen(true); if (!doors.PassengerOpen) return; }
                if (passenger) passenger.WalkTo(DoorPosition(), true);
                walkStarted = true;
            }
            if (passenger) passenger.Advance(dt);
            if (passenger && passenger.IsWalking) return;
            if (!closing) { if (doors) doors.SetPassengerOpen(false); closing = true; }
            if (doors && !doors.PassengerClosed) return;

            tripSeconds = tripMeters = 0f;
            lastPosition = taxi.transform.position;
            holdTimer = 0f;
            if (score) score.Begin();
            gps.SetDestination(CurrentOffer.dropoff.transform, CurrentOffer.dropoff.DisplayName);
            SetState(State.ToDropoff);
        }

        private void StartAlighting()
        {
            walkStarted = false;
            closing = false;
            gps.SetDestination(null);

            string comment = null;
            int stars = score ? score.Finish(tripSeconds, CurrentOffer.etaSeconds, out comment) : 5;
            int tip = stars >= 5 ? fiveStarTip : 0;
            int fare = CurrentOffer.fare;
            if (wallet)
            {
                wallet.CreditFare(CurrentOffer.id, fare);
                if (tip > 0) wallet.Credit(tip, $"ทิปผู้โดยสาร #{CurrentOffer.id}", $"Passenger tip #{CurrentOffer.id}");
            }
            CompletedTrips++;
            if (rating) rating.Add(stars, true, CurrentOffer.dropoff.DisplayName, comment);
            LastReport = new Report
            {
                id = CurrentOffer.id, fare = fare, tip = tip, stars = stars, comment = comment,
                seconds = tripSeconds, etaSeconds = CurrentOffer.etaSeconds, meters = tripMeters,
                pickup = CurrentOffer.pickup.DisplayName, dropoff = CurrentOffer.dropoff.DisplayName
            };
            SetState(State.Alighting);
            TripFinished?.Invoke(LastReport);
        }

        private void AdvanceAlighting(float dt)
        {
            if (!walkStarted)
            {
                if (taxi.SpeedMetersPerSecond > stoppedSpeed) return;
                if (doors) { doors.SetPassengerOpen(true); if (!doors.PassengerOpen) return; }
                if (passenger)
                {
                    passenger.WaitAt(DoorPosition());
                    passenger.WalkTo(CurrentOffer.dropoff.PassengerAnchor.position, true);
                }
                walkStarted = true;
            }
            if (passenger) passenger.Advance(dt);
            if (passenger && passenger.IsWalking) return;
            if (!closing) { if (doors) doors.SetPassengerOpen(false); closing = true; }
            if (doors && !doors.PassengerClosed) return;
            timer = resultSeconds;
            SetState(State.Finished);
        }

        private Vector3 DoorPosition() => passengerDoor ? passengerDoor.position : taxi.transform.position + taxi.transform.right * 1.2f;

        private void ClearTrip()
        {
            if (doors) doors.CloseAll();
            if (passenger) passenger.Hide();
            if (score) score.Cancel();
            gps.SetDestination(null);
        }

        private void SetState(State next)
        {
            if (next == State.Offline || next == State.Searching) { if (Busy) ClearTrip(); }
            CurrentState = next;
            if (seatedPassenger) seatedPassenger.SetActive(next == State.ToDropoff);
            StateChanged?.Invoke(next);
        }

        private static void Shuffle(List<JobStop> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
