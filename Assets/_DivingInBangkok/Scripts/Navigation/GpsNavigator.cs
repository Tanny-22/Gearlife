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
        private RoadGraph.Edge lastEdge;
        private float nextUpdate;

        public Transform Destination => destination;
        public string DestinationLabel => destinationLabel;
        public IReadOnlyList<Vector3> Route => route;
        public float RemainingMeters { get; private set; } = -1f;
        public float NextTurnMeters { get; private set; } = -1f;
        public RoadGraph.Turn NextTurn { get; private set; }

        private void Start()
        {
            if (!graph || !taxi || !display || !display.Map)
            {
                Debug.LogError("GPS references are incomplete.", this);
                enabled = false;
                return;
            }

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

            if (!graph.TryGetDestination(destination, out int goal, out Vector3 target))
            {
                display.Map.SetRoute(route, false, default);
                display.Show(destinationLabel, "STOP NOT MAPPED", "", -1, -1);
                return;
            }

            Vector3 difference = taxi.position - target;
            // Retain height: a flyover above a stop is not an arrival.
            if (difference.sqrMagnitude <= arrivalRadius * arrivalRadius)
            {
                display.Map.SetRoute(route, true, target);
                display.Show(destinationLabel, "STOP IN BAY", "", 0, 0);
                RemainingMeters = 0f;
                return;
            }

            if (!graph.TrySnap(taxi.position, taxi.forward, roadSnapDistance, wrongHeadingCost, out var from, lastEdge, laneHoldBias) ||
                !graph.TryPlan(from, goal, route, out var turn, out float next, out float total))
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
            string instruction = turn == RoadGraph.Turn.Left ? "TURN LEFT" :
                turn == RoadGraph.Turn.Right ? "TURN RIGHT" : "CONTINUE";
            string icon = turn == RoadGraph.Turn.Left ? "←" : turn == RoadGraph.Turn.Right ? "→" : "↑";
            display.Map.SetRoute(route, true, target);
            display.Show(destinationLabel, instruction, icon, Mathf.CeilToInt(turn == RoadGraph.Turn.None ? total : next),
                Mathf.CeilToInt(total), total / (etaCruiseKph / 3.6f), (from.Edge.RoadName ?? string.Empty).Replace("V5 Reviewed Legacy Junction", "Northbank Junction").Replace("V5 ", string.Empty));
        }
    }
}
