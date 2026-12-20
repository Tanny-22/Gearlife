using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class GpsNavigator : MonoBehaviour
    {
        [SerializeField] private RoadGraph graph;
        [SerializeField] private Transform taxi;
        [SerializeField] private GpsDisplay display;
        [SerializeField, Min(.05f)] private float refreshSeconds = .3f;
        [SerializeField, Min(0f)] private float roadSnapDistance = 7f;
        [SerializeField, Min(0f)] private float wrongHeadingCost = 4f;
        [SerializeField, Min(0f)] private float arrivalRadius = 1.8f;
        [SerializeField, Min(.1f)] private float headingResponse = 10f;

        [SerializeField] private Transform initialDestination;
        [SerializeField] private string initialDestinationLabel;

        private readonly List<Vector3> route = new List<Vector3>();
        private Transform destination;
        private string destinationLabel;
        private float heading;
        [SerializeField, Min(0f)] private float laneHoldBias = .85f;
        [SerializeField, Min(1f)] private float etaCruiseKph = 24f;
        [SerializeField, Min(1f), Tooltip("จุดหมายที่ไม่ได้ลงทะเบียนในแผนที่: เข้าใกล้กี่เมตรถือว่าถึง")] private float pointArrivalRadius = 8f;
        public float EtaCruiseKph => etaCruiseKph;
        private RoadGraph.Edge lastEdge;
        private float nextUpdate;
        private bool started;

        public Transform Destination => destination;
        public string DestinationLabel => destinationLabel;
        public IReadOnlyList<Vector3> Route => route;
        public float RemainingMeters { get; private set; } = -1f;
        public float NextTurnMeters { get; private set; } = -1f;
        public RoadGraph.Turn NextTurn { get; private set; }
        [SerializeField, Min(20f), Tooltip("บอกให้เลี้ยวเมื่อเหลือระยะถึงจุดเลี้ยวไม่เกินกี่เมตร (ไกลกว่านี้บอก \"ตรงไป\")")] private float turnAnnounceMeters = 150f;
        /// <summary>ทิศที่ควรบอกผู้เล่นตอนนี้ (None = ตรงไป เพราะจุดเลี้ยวยังไกล)</summary>
        public RoadGraph.Turn AnnouncedTurn => NextTurn != RoadGraph.Turn.None && NextTurnMeters <= turnAnnounceMeters ? NextTurn : RoadGraph.Turn.None;

        private void Start()
        {
            if (!graph || !taxi || !display || !display.Map)
            {
                Debug.LogError("GPS references are incomplete.", this);
                enabled = false;
                return;
            }

            started = true;
            display.Map.SetRoads(graph.Edges);
            heading = taxi.eulerAngles.y;
            display.Map.SetVehicle(taxi.position, heading);
            if (initialDestination) SetDestination(initialDestination, initialDestinationLabel);
            RefreshRoute();
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            heading = Mathf.LerpAngle(heading, taxi.eulerAngles.y, 1f - Mathf.Exp(-headingResponse * Time.deltaTime));
            display.Map.SetVehicle(taxi.position, heading);
            nextUpdate -= Time.deltaTime;
            if (nextUpdate <= 0f) RefreshRoute();
        }

        public void SetDestination(Transform target, string label = "")
        {
            destination = target;
            destinationLabel = label;
            nextUpdate = 0f;
            // คำนวณทันที เผื่อเวลาหยุดอยู่ (เช่น กดรับงานจากมือถือ) จะได้เห็นเส้นทางและระยะเลย
            if (started) RefreshRoute();
        }

        /// <summary>จุดรับส่ง: รถต้องวิ่งตามทิศของจุด (จุดอยู่ฝั่งซ้ายรถ) เพื่อไม่ต้องกลับรถ</summary>
        private static Vector3? Approach(Transform target)
        {
            if (target && target.GetComponent<JobStop>()) return target.forward;
            return null;
        }

        public void RefreshRoute()
        {
            nextUpdate = refreshSeconds;
            route.Clear();
            RemainingMeters = NextTurnMeters = -1f;
            NextTurn = RoadGraph.Turn.None;
            if (!destination)
            {
                display.Map.SetRoute(route, false, default);
                display.Show("NAVIGATION", "READY", "", -1, -1);
                return;
            }

            // จุดที่ลงทะเบียนในแผนที่แบบเดิม หรือจุดใดก็ได้ใกล้ถนน (แผนที่ที่สร้างจาก CityKit)
            bool mapped = graph.TryGetDestination(destination, out int goal, out Vector3 target);
            if (!mapped) target = destination.position;
            float arrival = mapped ? arrivalRadius : pointArrivalRadius;

            Vector3 difference = taxi.position - target;
            // Retain height: a flyover above a stop is not an arrival.
            if (difference.sqrMagnitude <= arrival * arrival)
            {
                display.Map.SetRoute(route, true, target);
                display.Show(destinationLabel, "STOP IN BAY", "", 0, 0);
                RemainingMeters = 0f;
                return;
            }

            if (!graph.TrySnap(taxi.position, taxi.forward, roadSnapDistance, wrongHeadingCost, out var from, lastEdge, laneHoldBias) ||
                !(mapped ? graph.TryPlan(from, goal, route, out var turn, out float next, out float total)
                         : graph.TryPlanToPoint(from, target, route, out turn, out next, out total, Approach(destination))))
            {
                lastEdge = null;
                display.Map.SetRoute(route, true, target);
                display.Show(destinationLabel, "RETURN TO ROAD", "", -1, -1);
                return;
            }

            lastEdge = from.Edge;
            NextTurn = turn;
            NextTurnMeters = turn == RoadGraph.Turn.None ? -1f : next;
            RemainingMeters = total;
            // จุดเลี้ยวยังไกล: บอก "ตรงไป" ก่อน ใกล้แล้วค่อยบอกเลี้ยว
            var shown = AnnouncedTurn;
            string instruction = shown == RoadGraph.Turn.Left ? "TURN LEFT" :
                shown == RoadGraph.Turn.Right ? "TURN RIGHT" : "CONTINUE";
            string icon = shown == RoadGraph.Turn.Left ? "←" : shown == RoadGraph.Turn.Right ? "→" : "↑";
            display.Map.SetRoute(route, true, target);
            display.Map.SetLookAhead(turn == RoadGraph.Turn.None ? total : next);
            display.Show(destinationLabel, instruction, icon, Mathf.CeilToInt(turn == RoadGraph.Turn.None ? total : next),
                Mathf.CeilToInt(total), total / (etaCruiseKph / 3.6f), (from.Edge.RoadName ?? string.Empty).Replace("V5 Reviewed Legacy Junction", "Northbank Junction").Replace("V5 ", string.Empty));
        }
    }
}
