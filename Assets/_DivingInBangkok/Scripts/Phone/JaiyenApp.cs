using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Job = DivingInBangkok.DriverJobManager.Job;
using Stage = DivingInBangkok.MissionManager.Stage;
using OrderState = DivingInBangkok.DeliveryOrderManager.State;

namespace DivingInBangkok
{
    /// <summary>
    /// แอป Jaiyen (แอปไรเดอร์รวม): รับงานแท็กซี่/ส่งอาหาร, แจ้งเตือนงานเข้า, เวลาตัดสินใจ, แผนที่เมือง, ดาวลูกค้า
    /// </summary>
    public sealed class JaiyenApp : PhoneApp
    {
        private enum Tab { Jobs, Map, Rating }

        [Header("กติกางาน")]
        [SerializeField, Min(5f), Tooltip("เวลาตัดสินใจรับงาน (วินาทีในเกม) หมดเวลา = งานหลุด")] private float decisionSeconds = 30f;
        [SerializeField, Min(1f), Tooltip("ไม่รับงานแท็กซี่แล้ว งานใหม่จะเด้งมาใน (วินาที)")] private float nextTaxiOfferSeconds = 20f;
        [SerializeField, Tooltip("แจ้งเตือนเมื่อลูกค้าให้ดาว")] private bool notifyRatings = true;
        [SerializeField, Tooltip("ปิดได้ในฉากฝึก: ไม่มีเวลาตัดสินใจ งานไม่หลุด")] private bool useDecisionTimer = true;
        [SerializeField, Tooltip("ปิดได้ในฉากฝึก: ไม่ส่งงานแท็กซี่ใหม่ให้อัตโนมัติ")] private bool autoTaxiOffers = true;

        [Header("อ้างอิงเกม (เว้นว่าง = หาเอง)")]
        [SerializeField] private DriverJobManager jobs;
        [SerializeField] private MissionManager missions;
        [SerializeField] private DeliveryOrderManager delivery;
        [SerializeField] private GpsNavigator gps;
        [SerializeField] private DriverRating rating;
        [SerializeField, Tooltip("ระบบงานรับส่งผู้โดยสารใหม่ (มี = ใช้ตัวนี้แทนระบบแท็กซี่เก่า)")] private PassengerJobManager passengerJobs;

        [Header("แท็บ")]
        [SerializeField] private Button tabJobs;
        [SerializeField] private Button tabMap;
        [SerializeField] private Button tabRating;
        [SerializeField] private GameObject jobsPanel, mapPanel, ratingPanel;

        [Header("หน้างาน")]
        [SerializeField] private Button modeTaxi;
        [SerializeField] private Button modeDelivery;
        [SerializeField] private TMP_Text statusLine;
        [SerializeField] private GameObject offerCard;
        [SerializeField] private TMP_Text offerTitle, offerDetails, offerTimer;
        [SerializeField] private Image offerTimerFill;
        [SerializeField] private Button acceptButton, declineButton;
        [SerializeField] private GameObject activeCard;
        [SerializeField] private TMP_Text activeTitle, activeDetails;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text cancelLabel;
        [SerializeField] private GameObject idleCard;
        [SerializeField] private TMP_Text idleText;
        [SerializeField] private Button findJobButton;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text todaySummary;

        [Header("หน้าแผนที่")]
        [SerializeField] private PhoneCityMap map;
        [SerializeField] private TMP_Text mapInfo;
        [SerializeField] private Button zoomIn, zoomOut;

        [Header("หน้าดาว")]
        [SerializeField] private TMP_Text ratingValue;
        [SerializeField] private Image[] ratingStars = new Image[5];
        [SerializeField] private TMP_Text ratingCount;
        [SerializeField] private PhoneList reviews;

        private Tab tab;
        private int pendingTaxiTrip = -1, acceptedTaxiTrip = -1;
        private int pendingOrder = -1;
        private float offerRemaining;
        private float taxiRetry;
        private bool confirmCancel;
        private string message;

        protected override void OnBound()
        {
            if (!jobs) jobs = FindFirstObjectByType<DriverJobManager>(FindObjectsInactive.Include);
            if (!missions) missions = FindFirstObjectByType<MissionManager>(FindObjectsInactive.Include);
            if (!delivery) delivery = FindFirstObjectByType<DeliveryOrderManager>(FindObjectsInactive.Include);
            if (!gps) gps = FindFirstObjectByType<GpsNavigator>();
            if (!rating) rating = FindFirstObjectByType<DriverRating>();
            if (!passengerJobs) passengerJobs = FindFirstObjectByType<PassengerJobManager>();
            if (passengerJobs)
            {
                passengerJobs.OfferCreated += OnPassengerOffer;
                passengerJobs.StateChanged += OnPassengerState;
                if (passengerJobs.Score) passengerJobs.Score.Raised += OnDrivingIssue;
            }

            Hook(tabJobs, () => Show(Tab.Jobs));
            Hook(tabMap, () => Show(Tab.Map));
            Hook(tabRating, () => Show(Tab.Rating));
            Hook(modeTaxi, () => SelectJob(Job.Taxi));
            Hook(modeDelivery, () => SelectJob(Job.FoodDelivery));
            Hook(acceptButton, Accept);
            Hook(declineButton, Decline);
            Hook(cancelButton, CancelActive);
            Hook(findJobButton, FindJob);
            Hook(zoomIn, () => { map.Zoom(1); Refresh(); });
            Hook(zoomOut, () => { map.Zoom(-1); Refresh(); });
            if (map) map.Setup(Phone.Skin);
            if (rating) rating.Rated += OnRated;
            Show(Tab.Jobs);
        }

        private void OnDestroy()
        {
            if (rating) rating.Rated -= OnRated;
            if (passengerJobs)
            {
                passengerJobs.OfferCreated -= OnPassengerOffer;
                passengerJobs.StateChanged -= OnPassengerState;
                if (passengerJobs.Score) passengerJobs.Score.Raised -= OnDrivingIssue;
            }
        }

        // ---------------- ระบบงานรับส่งผู้โดยสารใหม่ ----------------

        private bool NewSystem => passengerJobs && passengerJobs.isActiveAndEnabled;
        private PassengerJobManager.State lastPassengerState;

        private void OnPassengerOffer(PassengerJobManager.Offer offer)
        {
            message = null;
            Notify(L("งานใหม่! ผู้โดยสารเรียกรถ", "New ride request!"), PassengerOfferText(offer), true);
            if (IsVisible) Refresh();
        }

        private void OnPassengerState(PassengerJobManager.State state)
        {
            // งานที่เสนออยู่หายไปเองเพราะหมดเวลาตัดสินใจ
            if (lastPassengerState == PassengerJobManager.State.Offered && state == PassengerJobManager.State.Searching &&
                passengerJobs.DecisionSeconds > 0f && passengerJobs.DecisionRemaining <= 0f)
            {
                message = L("งานหลุด: ไม่ได้รับภายในเวลา", "Request expired.");
                Notify(L("งานหลุด", "Request expired"), L("ไม่ได้กดรับภายในเวลา งานถูกส่งให้คนอื่น", "You did not accept in time."), false);
            }
            lastPassengerState = state;
            if (IsVisible) Refresh();
        }

        private void OnDrivingIssue(DrivingScore.Event e)
        {
            Notify(L($"ผู้โดยสาร (-{e.stars:0.#} ดาว เหลือ {e.starsNow:0.#})", $"Passenger (-{e.stars:0.#} star, now {e.starsNow:0.#})"), e.line, false);
        }

        private string PassengerOfferText(PassengerJobManager.Offer o)
        {
            return Join(L("รับที่: ", "Pickup: ") + o.pickup.DisplayName + $" ({Km(o.pickupMeters)})",
                L("ส่งที่: ", "Drop-off: ") + o.dropoff.DisplayName,
                L($"ระยะเที่ยว {Km(o.tripMeters)} · ใช้เวลาราว {Minutes(o.etaSeconds)}",
                  $"Trip {Km(o.tripMeters)} · ETA {Minutes(o.etaSeconds)}"),
                L("ค่าโดยสาร ", "Fare ") + Money(o.fare));
        }

        private static string Km(float meters) => meters >= 1000f ? $"{meters / 1000f:0.0} km" : $"{meters:0} m";

        private static string Minutes(float seconds)
        {
            int m = Mathf.Max(1, Mathf.CeilToInt(seconds / 60f));
            return Loc.IsThai ? $"{m} นาที" : $"{m} min";
        }

        private void RefreshPassengerJobs()
        {
            var state = passengerJobs.CurrentState;
            SetActive(modeTaxi ? modeTaxi.gameObject : null, false);
            SetActive(modeDelivery ? modeDelivery.gameObject : null, false);
            Write(statusLine, L("รับส่งผู้โดยสาร", "Passenger rides"));

            bool offer = state == PassengerJobManager.State.Offered;
            bool active = passengerJobs.Busy || state == PassengerJobManager.State.Finished;
            SetActive(offerCard, offer);
            SetActive(activeCard, active);
            SetActive(idleCard, !offer && !active);

            var o = passengerJobs.CurrentOffer;
            if (offer)
            {
                bool timed = passengerJobs.DecisionSeconds > 0f;
                float left = Mathf.Max(0f, passengerJobs.DecisionRemaining);
                Write(offerTitle, L("มีผู้โดยสารเรียกรถ", "Ride request"));
                Write(offerDetails, PassengerOfferText(o));
                Write(offerTimer, L($"เหลือเวลาตัดสินใจ {Mathf.CeilToInt(left)} วิ", $"{Mathf.CeilToInt(left)}s to decide"));
                if (offerTimerFill && timed) offerTimerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(left / passengerJobs.DecisionSeconds), 1f);
                if (offerTimer) offerTimer.gameObject.SetActive(timed);
                if (offerTimerFill && offerTimerFill.transform.parent) offerTimerFill.transform.parent.gameObject.SetActive(timed);
            }
            else if (active)
            {
                Write(activeTitle, passengerJobs.StageTitle);
                string live = state == PassengerJobManager.State.ToDropoff && passengerJobs.Score
                    ? L($"ดาวตอนนี้ {passengerJobs.Score.LiveStars:0.#}/5", $"Rating now {passengerJobs.Score.LiveStars:0.#}/5") : "";
                string fare = state == PassengerJobManager.State.Finished ? "" : L("ค่าโดยสาร ", "Fare ") + Money(o.fare);
                string route = o.pickup && o.dropoff ? o.pickup.DisplayName + " → " + o.dropoff.DisplayName : "";
                Write(activeDetails, Join(route, passengerJobs.Instruction, Distance(), fare, live));
                SetActive(cancelButton ? cancelButton.gameObject : null, passengerJobs.CanCancel);
                Write(cancelLabel, confirmCancel ? L("ยืนยันยกเลิก", "Confirm cancel") : L("ยกเลิกงาน", "Cancel job"));
            }
            else
            {
                bool offline = state == PassengerJobManager.State.Offline;
                Write(idleText, offline ? L("ปิดรับงานอยู่ กดหางานเพื่อเริ่ม", "Off duty. Tap Find ride to start.")
                                        : L("กำลังหาผู้โดยสาร... รอสักครู่ หรือกดหางาน", "Looking for a ride... wait or tap Find ride."));
                SetActive(findJobButton ? findJobButton.gameObject : null, true);
            }

            Write(feedback, message ?? "");
            var wallet = Phone.Wallet;
            int earned = wallet ? wallet.ShiftEarnings : 0;
            Write(todaySummary, L($"วันนี้: รับส่ง {passengerJobs.CompletedTrips} เที่ยว\nรายได้ {Money(earned)}",
                $"Today: {passengerJobs.CompletedTrips} rides\nEarned {Money(earned)}"));
        }

        private static void Hook(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button) button.onClick.AddListener(action);
        }

        public override void OnOpened()
        {
            confirmCancel = false;
            base.OnOpened();
        }

        // ---------------- งานเบื้องหลัง (เวลาในเกม) ----------------

        private void Update()
        {
            if (NewSystem) { if (IsVisible && tab == Tab.Jobs) RefreshPassengerJobs(); return; }
            if (!jobs || !jobs.isActiveAndEnabled) return;
            float dt = Time.deltaTime;
            if (jobs.ActiveJob == Job.Taxi && missions) TrackTaxi(dt);
            if (jobs.ActiveJob == Job.FoodDelivery && delivery) TrackDelivery(dt);
        }

        private bool TaxiOfferPending => missions && jobs.ActiveJob == Job.Taxi &&
            missions.CurrentStage == Stage.ToPickup && missions.TripId != acceptedTaxiTrip;

        private bool OrderOfferPending => delivery && jobs.ActiveJob == Job.FoodDelivery &&
            delivery.CurrentState == OrderState.Available;

        private void TrackTaxi(float dt)
        {
            var stage = missions.CurrentStage;
            if (stage is Stage.Boarding or Stage.ToDropoff) acceptedTaxiTrip = missions.TripId;
            if (TaxiOfferPending)
            {
                if (pendingTaxiTrip != missions.TripId)
                {
                    pendingTaxiTrip = missions.TripId;
                    offerRemaining = decisionSeconds;
                    message = null;
                    Notify(L("งานใหม่! ผู้โดยสารรออยู่", "New ride request!"), TaxiOfferText(), true);
                }
                if (useDecisionTimer) offerRemaining -= dt;
                if (useDecisionTimer && offerRemaining <= 0f && missions.DeclineTaxiOffer())
                {
                    message = L("งานหลุด: ไม่ได้รับภายในเวลา", "Request expired.");
                    Notify(L("งานหลุด", "Request expired"), L("ไม่ได้กดรับภายในเวลา งานถูกส่งให้คนอื่น", "You did not accept in time."), false);
                    taxiRetry = nextTaxiOfferSeconds;
                }
            }
            else if (stage == Stage.Idle && autoTaxiOffers)
            {
                taxiRetry -= dt;
                if (taxiRetry <= 0f)
                {
                    taxiRetry = nextTaxiOfferSeconds;
                    missions.RequestTaxiOffer();
                }
            }
        }

        private void TrackDelivery(float dt)
        {
            if (!OrderOfferPending) return;
            if (pendingOrder != delivery.OrderId)
            {
                pendingOrder = delivery.OrderId;
                offerRemaining = decisionSeconds;
                message = null;
                Notify(L("ออเดอร์ใหม่! ", "New order! ") + delivery.Restaurant, OrderOfferText(), true);
            }
            if (!useDecisionTimer) return;
            offerRemaining -= dt;
            if (offerRemaining <= 0f)
            {
                delivery.Decline();
                message = L("ออเดอร์หลุด: ไม่ได้รับภายในเวลา", "Order expired.");
                Notify(L("ออเดอร์หลุด", "Order expired"), L("ไม่ได้กดรับภายในเวลา ออเดอร์ถูกส่งให้คนอื่น", "You did not accept in time."), false);
            }
        }

        private void OnRated(DriverRating.Review review)
        {
            if (!notifyRatings) return;
            string who = review.taxi ? L("ผู้โดยสาร", "Passenger") : L("ลูกค้า", "Customer");
            Notify(L($"{who}ให้ {review.stars} ดาว", $"{who} rated you {review.stars}/5"), review.comment, false);
        }

        // ---------------- ปุ่ม ----------------

        private void SelectJob(Job job)
        {
            confirmCancel = false;
            jobs.TrySelect(job, out string result);
            message = Loc.T(result);
            if (job == Job.Taxi) taxiRetry = 0f;
            Refresh();
        }

        private void Accept()
        {
            if (NewSystem)
            {
                message = passengerJobs.Accept() ? L("รับงานแล้ว ขับไปรับผู้โดยสารตาม GPS", "Accepted. Follow the GPS to the pickup.")
                                                 : L("งานนี้หมดแล้ว", "This request is no longer available.");
                Refresh();
                return;
            }
            string problem = jobs.SafeStopProblem();
            if (problem != null)
            {
                message = L("จอดรถให้นิ่งก่อน (เกียร์ P หรือเบรกมือ) ถึงจะรับงานได้", "Stop safely (P or parking brake) to accept.");
            }
            else if (TaxiOfferPending)
            {
                acceptedTaxiTrip = missions.TripId;
                message = L("รับงานแล้ว ขับไปรับผู้โดยสารตาม GPS", "Accepted. Follow the GPS to the pickup.");
            }
            else if (OrderOfferPending)
            {
                message = delivery.Accept() ? L("รับออเดอร์แล้ว ไปรับอาหารที่ร้าน", "Accepted. Head to the restaurant.")
                    : L("รับออเดอร์ไม่ได้", "Could not accept this order.");
            }
            Refresh();
        }

        private void Decline()
        {
            if (NewSystem)
            {
                if (passengerJobs.Decline()) message = L("ปฏิเสธงานแล้ว", "Request declined.");
                Refresh();
                return;
            }
            if (TaxiOfferPending && missions.DeclineTaxiOffer())
            {
                taxiRetry = nextTaxiOfferSeconds;
                message = L("ปฏิเสธงานแล้ว", "Request declined.");
            }
            else if (OrderOfferPending)
            {
                delivery.Decline();
                message = L("ปฏิเสธออเดอร์แล้ว", "Order declined.");
            }
            Refresh();
        }

        private void CancelActive()
        {
            if (!confirmCancel)
            {
                confirmCancel = true;
                message = L("กดอีกครั้งเพื่อยืนยันยกเลิก (ไม่ได้เงิน)", "Tap again to confirm (no pay).");
                Refresh();
                return;
            }
            confirmCancel = false;
            if (NewSystem)
            {
                message = passengerJobs.Cancel() ? L("ยกเลิกงานแล้ว", "Ride cancelled.")
                                                 : L("ผู้โดยสารขึ้นรถแล้ว ยกเลิกไม่ได้", "Passenger on board, cannot cancel.");
                Refresh();
                return;
            }
            if (jobs.ActiveJob == Job.Taxi)
            {
                if (missions.CurrentStage == Stage.ToPickup && missions.DeclineTaxiOffer())
                {
                    taxiRetry = nextTaxiOfferSeconds;
                    message = L("ยกเลิกงานแล้ว", "Ride cancelled.");
                }
                else message = L("ผู้โดยสารขึ้นรถแล้ว ยกเลิกไม่ได้", "Passenger on board, cannot cancel.");
            }
            else if (delivery)
            {
                message = delivery.Cancel() ? L("ยกเลิกออเดอร์แล้ว", "Order cancelled.")
                    : L("จอดรถให้นิ่งก่อนยกเลิก", "Stop safely before cancelling.");
            }
            Refresh();
        }

        private void FindJob()
        {
            if (NewSystem)
            {
                passengerJobs.FindNow();
                message = null;
                Refresh();
                return;
            }
            if (jobs.ActiveJob == Job.Taxi && missions.RequestTaxiOffer())
                message = null;
            Refresh();
        }

        // ---------------- หน้าจอ ----------------

        private void Show(Tab next)
        {
            tab = next;
            if (jobsPanel) jobsPanel.SetActive(tab == Tab.Jobs);
            if (mapPanel) mapPanel.SetActive(tab == Tab.Map);
            if (ratingPanel) ratingPanel.SetActive(tab == Tab.Rating);
            SetActiveStyle(tabJobs, tab == Tab.Jobs, PhoneSkin.Slot.TabActive, PhoneSkin.Slot.Tab);
            SetActiveStyle(tabMap, tab == Tab.Map, PhoneSkin.Slot.TabActive, PhoneSkin.Slot.Tab);
            SetActiveStyle(tabRating, tab == Tab.Rating, PhoneSkin.Slot.TabActive, PhoneSkin.Slot.Tab);
            Refresh();
        }

        private void SetActiveStyle(Button button, bool active, PhoneSkin.Slot on, PhoneSkin.Slot off)
        {
            if (!button || !Phone) return;
            var part = button.GetComponent<PhoneSkinImage>();
            if (part && part.Slot != (active ? on : off)) part.SetSlot(active ? on : off, Phone.Skin);
            var label = button.GetComponentInChildren<PhoneSkinText>(true);
            var slot = active ? PhoneSkin.TextSlot.OnAccent : PhoneSkin.TextSlot.Body;
            if (label && label.Slot != slot) label.SetSlot(slot, Phone.Skin);
        }

        public override void Refresh()
        {
            if (!Phone || (!jobs && !NewSystem)) return;
            switch (tab)
            {
                case Tab.Jobs: RefreshJobs(); break;
                case Tab.Map: RefreshMap(); break;
                case Tab.Rating: RefreshRating(); break;
            }
        }

        private void RefreshJobs()
        {
            if (NewSystem) { RefreshPassengerJobs(); return; }
            if (!jobs.isActiveAndEnabled)
            {
                // ระบบงานยังปิดอยู่ (เช่น ช่วงต้นของ Tutorial)
                SetActive(offerCard, false);
                SetActive(activeCard, false);
                SetActive(idleCard, true);
                SetActive(findJobButton ? findJobButton.gameObject : null, false);
                Write(statusLine, "");
                Write(idleText, L("ยังรับงานไม่ได้ตอนนี้", "Jobs are not available right now."));
                Write(todaySummary, "");
                return;
            }
            SetActive(findJobButton ? findJobButton.gameObject : null, true);
            bool taxi = jobs.ActiveJob == Job.Taxi;
            SetActiveStyle(modeTaxi, taxi, PhoneSkin.Slot.ButtonAccent, PhoneSkin.Slot.Button);
            SetActiveStyle(modeDelivery, !taxi, PhoneSkin.Slot.ButtonAccent, PhoneSkin.Slot.Button);
            Write(statusLine, taxi ? L("โหมด: แท็กซี่", "Mode: Taxi") : L("โหมด: ส่งอาหาร", "Mode: Food delivery"));

            bool offer = TaxiOfferPending || OrderOfferPending;
            bool active = !offer && (taxi ? missions.CurrentStage is Stage.ToPickup or Stage.Boarding or Stage.ToDropoff or Stage.Result
                                          : delivery && delivery.Busy);
            SetActive(offerCard, offer);
            SetActive(activeCard, active);
            SetActive(idleCard, !offer && !active);

            if (offer)
            {
                Write(offerTitle, TaxiOfferPending ? L("มีผู้โดยสารเรียกรถ", "Ride request") : delivery.Restaurant);
                Write(offerDetails, TaxiOfferPending ? TaxiOfferText() : OrderOfferText());
                Write(offerTimer, L($"เหลือเวลาตัดสินใจ {Mathf.CeilToInt(Mathf.Max(0f, offerRemaining))} วิ",
                    $"{Mathf.CeilToInt(Mathf.Max(0f, offerRemaining))}s to decide"));
                if (offerTimerFill) offerTimerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(offerRemaining / decisionSeconds), 1f);
                // ปิดเวลาตัดสินใจ (ฉากฝึก) = ซ่อนแถบเวลา
                if (offerTimer) offerTimer.gameObject.SetActive(useDecisionTimer);
                if (offerTimerFill && offerTimerFill.transform.parent) offerTimerFill.transform.parent.gameObject.SetActive(useDecisionTimer);
            }
            else if (active)
            {
                if (taxi)
                {
                    Write(activeTitle, missions.CurrentStage switch
                    {
                        Stage.ToPickup => L("กำลังไปรับผู้โดยสาร", "Heading to pickup"),
                        Stage.Boarding => L("ผู้โดยสารกำลังขึ้นรถ", "Passenger boarding"),
                        Stage.ToDropoff => L("กำลังไปส่งผู้โดยสาร", "Driving to drop-off"),
                        _ => L("ส่งผู้โดยสารแล้ว", "Trip complete")
                    });
                    string fare = missions.TryGetTripFare(out int amount, out bool estimated)
                        ? (estimated ? L("ค่าโดยสารประมาณ ", "Est. fare ") : L("ค่าโดยสาร ", "Fare ")) + Money(amount) : "";
                    Write(activeDetails, Join(Loc.T(missions.Instruction), Distance(), fare));
                    SetActive(cancelButton ? cancelButton.gameObject : null, missions.CurrentStage == Stage.ToPickup);
                }
                else
                {
                    Write(activeTitle, $"#{delivery.OrderId:000} · {DeliveryOrdersPage.Status(delivery.CurrentState)}");
                    Write(activeDetails, Join(delivery.Restaurant + " → " + delivery.Customer, Loc.T(delivery.Instruction), Distance(),
                        L("ค่าส่งประมาณ ", "Est. reward ") + Money(delivery.EstimatedReward)));
                    SetActive(cancelButton ? cancelButton.gameObject : null, delivery.CanCancel);
                }
                Write(cancelLabel, confirmCancel ? L("ยืนยันยกเลิก", "Confirm cancel") : L("ยกเลิกงาน", "Cancel job"));
            }
            else
            {
                Write(idleText, taxi ? L("ยังไม่มีงาน รอระบบส่งงานให้ หรือกดหางาน", "No ride yet. Wait or tap Find ride.")
                                     : L("รอออเดอร์ใหม่...", "Waiting for orders..."));
                SetActive(findJobButton ? findJobButton.gameObject : null, taxi && jobs.CanRequestTaxi);
            }

            Write(feedback, message ?? "");
            var wallet = Phone.Wallet;
            int trips = wallet ? wallet.TaxiTripsCompleted : 0;
            int orders = delivery ? delivery.CompletedCount : 0;
            Write(todaySummary, L($"วันนี้: แท็กซี่ {trips} เที่ยว · ส่งอาหาร {orders} ออเดอร์\nรายได้ {Money(wallet ? wallet.ShiftEarnings : 0)}",
                $"Today: {trips} rides · {orders} orders\nEarned {Money(wallet ? wallet.ShiftEarnings : 0)}"));
        }

        private void RefreshMap()
        {
            if (map) map.Refresh(Phone.Player);
            string target = gps && gps.Destination
                ? (string.IsNullOrEmpty(gps.DestinationLabel) ? gps.Destination.name : Loc.T(gps.DestinationLabel)) : null;
            Write(mapInfo, target != null ? Join(L("ไป: ", "To: ") + target, Distance()) : L("ยังไม่มีจุดหมาย", "No destination"));
        }

        private void RefreshRating()
        {
            float value = rating ? rating.Average : 5f;
            Write(ratingValue, value.ToString("0.0"));
            for (int i = 0; i < ratingStars.Length; i++)
            {
                var star = ratingStars[i];
                if (!star) continue;
                var part = star.GetComponent<PhoneSkinImage>();
                var slot = value >= i + .5f ? PhoneSkin.Slot.StarFull : PhoneSkin.Slot.StarEmpty;
                if (part && part.Slot != slot) part.SetSlot(slot, Phone.Skin);
            }
            Write(ratingCount, L($"จาก {(rating ? rating.Count : 0)} รีวิว", $"{(rating ? rating.Count : 0)} reviews"));
            if (!reviews) return;
            reviews.Begin();
            if (rating)
            {
                for (int i = rating.Reviews.Count - 1, shown = 0; i >= 0 && shown < 30; i--, shown++)
                {
                    var r = rating.Reviews[i];
                    string who = (r.taxi ? L("แท็กซี่", "Taxi") : L("อาหาร", "Food")) + " · " + r.customer;
                    reviews.Next()?.Set(who, r.comment, new string('*', r.stars) + $" {r.stars}/5");
                }
            }
            reviews.End();
        }

        private string TaxiOfferText()
        {
            string pickup = missions.ActivePickup ? missions.ActivePickup.name : "-";
            string dropoff = missions.ActiveDropoff ? missions.ActiveDropoff.name : "-";
            return Join(L("รับที่: ", "Pickup: ") + pickup, L("ส่งที่: ", "Drop-off: ") + dropoff, Distance());
        }

        private string OrderOfferText()
        {
            return Join(L("รับที่: ", "Pickup: ") + delivery.Pickup, L("ส่งให้: ", "Deliver to: ") + delivery.Customer,
                $"{delivery.RouteMeters / 1000f:0.0} km · ETA {delivery.TargetSeconds / 60f:0} min",
                L("ค่าส่งประมาณ ", "Est. reward ") + Money(delivery.EstimatedReward));
        }

        private string Distance()
        {
            float meters = gps ? gps.RemainingMeters : -1f;
            if (meters < 0f) return "";
            string d = meters >= 1000f ? $"{meters / 1000f:0.0} km" : $"{meters:0} m";
            return L("ระยะทาง ", "Distance ") + d;
        }

        private static string Join(params string[] lines)
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var line in lines) if (!string.IsNullOrEmpty(line)) list.Add(line);
            return string.Join("\n", list);
        }

        private static void Write(TMP_Text field, string text)
        {
            if (field && field.text != text) field.text = text;
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target && target.activeSelf != active) target.SetActive(active);
        }
    }
}
