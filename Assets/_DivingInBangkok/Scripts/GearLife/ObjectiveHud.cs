using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>Top-center objective card (turn arrow + stage + destination) and top-left clock/money strip.</summary>
    public sealed class ObjectiveHud : MonoBehaviour
    {
        [SerializeField] private GpsNavigator gps;
        [SerializeField] private MissionManager missions;
        [SerializeField] private DeliveryOrderManager delivery;
        [SerializeField] private DriverJobManager jobs;
        [SerializeField, Tooltip("ระบบงานรับส่งผู้โดยสารใหม่ (เว้นว่าง = หาเอง)")] private PassengerJobManager passengerJobs;
        [SerializeField] private WorldTimeManager clock;
        [SerializeField] private Wallet wallet;
        [SerializeField] private GameObject card;
        [SerializeField] private Image turnIcon;
        [SerializeField] private Text turnDistance, stageLabel, title, detail, clockLabel, moneyLabel;
        [SerializeField] private Sprite left, right, straight;

        private float next;

        private void Awake()
        {
            if (!passengerJobs) passengerJobs = FindFirstObjectByType<PassengerJobManager>();
        }

        private void Update()
        {
            next -= Time.unscaledDeltaTime;
            if (next > 0f) return;
            next = .2f;
            if (clock && clockLabel) { int m = clock.MinuteOfDay; clockLabel.text = $"{m / 60:00}:{m % 60:00}"; }
            if (wallet && moneyLabel) moneyLabel.text = "฿ " + wallet.Balance.ToString("N0");

            bool show = gps && gps.Destination;
            if (card && card.activeSelf != show) card.SetActive(show);
            if (!show) return;

            bool th = Loc.IsThai;
            var turn = gps.AnnouncedTurn; // จุดเลี้ยวยังไกล = ตรงไป
            turnIcon.sprite = turn == RoadGraph.Turn.Left ? left : turn == RoadGraph.Turn.Right ? right : straight;
            float meters = gps.NextTurn == RoadGraph.Turn.None ? gps.RemainingMeters : gps.NextTurnMeters;
            turnDistance.text = meters < 0 ? "—" : meters < 1000 ? $"{Mathf.CeilToInt(meters)} {(th ? "ม." : "m")}" : $"{meters / 1000f:0.0} {(th ? "กม." : "km")}";

            bool deliveryJob = jobs && delivery && delivery.Busy;
            stageLabel.text = passengerJobs && passengerJobs.isActiveAndEnabled ? passengerJobs.StageTitle : deliveryJob ? Loc.T(delivery.CurrentState == DeliveryOrderManager.State.ToPickup ? "To restaurant" : "FOOD DELIVERY")
                                          : Loc.T(missions ? missions.Objective : "");
            string turnText = turn == RoadGraph.Turn.Left ? Loc.T("TURN LEFT") : turn == RoadGraph.Turn.Right ? Loc.T("TURN RIGHT") : Loc.T("CONTINUE");
            title.text = gps.RemainingMeters == 0f ? Loc.T("STOP IN BAY") : turnText;
            float remaining = gps.RemainingMeters;
            string dist = remaining < 0 ? "" : remaining < 1000 ? $"{Mathf.CeilToInt(remaining)} {(th ? "ม." : "m")}" : $"{remaining / 1000f:0.0} {(th ? "กม." : "km")}";
            detail.text = $"{Loc.T(gps.DestinationLabel)}  ·  {(th ? "เหลือ " : "")}{dist}{(th ? "" : " left")}";
            if (turn == RoadGraph.Turn.None && gps.NextTurn != RoadGraph.Turn.None)
            {
                string next = gps.NextTurn == RoadGraph.Turn.Left ? (th ? "เลี้ยวซ้าย" : "turn left") : (th ? "เลี้ยวขวา" : "turn right");
                detail.text += th ? $"  ·  แล้ว{next}" : $"  ·  then {next}";
            }
            foreach (var t in new[] { turnDistance, stageLabel, title, detail }) t.text = ThaiShaper.Shape(t.text);
        }
    }
}
