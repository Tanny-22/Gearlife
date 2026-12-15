using System;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TrafficRoute : MonoBehaviour
    {
        [Serializable]
        public sealed class SignalStop
        {
            public IntersectionController intersection;
            public IntersectionController.Axis approach;
            public Transform stopPoint;
            public Transform exitPoint;
            internal float Distance { get; set; }
            internal float CrossingLength { get; set; }
        }

        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private SignalStop[] signalStops;

        [SerializeField] private bool loop = true;
        private Vector3[] points;
        private float[] distances;
        public float Length { get; private set; }
        public int SpawnCount => spawnPoints.Length;
        public bool ReachedEnd(float distance) => !loop && distance >= Length;
        public float AdvanceDistance(float distance) => loop ? Mathf.Repeat(distance, Length) : Mathf.Clamp(distance, 0f, Length);

        private void Awake()
        {
            if (waypoints.Length < 3 || Array.Exists(waypoints, waypoint => !waypoint))
            {
                Debug.LogError("Traffic route needs at least three assigned waypoints.", this);
                return;
            }

            points = new Vector3[waypoints.Length];
            distances = new float[points.Length + (loop ? 1 : 0)];
            for (int i = 0; i < points.Length; i++)
                points[i] = waypoints[i].position;

            for (int i = 0; i < distances.Length - 1; i++)
                distances[i + 1] = distances[i] + Vector3.Distance(points[i], points[(i + 1) % points.Length]);
            Length = distances[distances.Length - 1];

            foreach (SignalStop gate in signalStops)
            {
                int entry = Array.IndexOf(waypoints, gate.stopPoint);
                int exit = Array.IndexOf(waypoints, gate.exitPoint);
                if (!gate.intersection || entry < 0 || exit < 0 || entry == exit)
                {
                    Debug.LogError("Traffic route has an invalid signal stop.", this);
                    Length = 0f;
                    return;
                }

                gate.Distance = distances[entry];
                gate.CrossingLength = loop ? Mathf.Repeat(distances[exit] - gate.Distance, Length) : distances[exit] - gate.Distance;
            }
        }

        public float SpawnDistance(int index)
        {
            int point = Array.IndexOf(waypoints, spawnPoints[index]);
            return point < 0 ? -1f : distances[point];
        }

        public void GetPose(float distance, out Vector3 position, out Quaternion rotation)
        {
            position = GetPosition(distance);
            Vector3 heading = GetPosition(distance + .65f) - GetPosition(distance - .65f);
            rotation = Quaternion.LookRotation(heading, Vector3.up);
        }

        private Vector3 GetPosition(float distance)
        {
            if (ReachedEnd(distance)) return points[points.Length - 1];
            float wrapped = AdvanceDistance(distance);
            int index = Array.BinarySearch(distances, wrapped);
            if (index < 0) index = ~index - 1;
            int next = (index + 1) % points.Length;
            float fraction = Mathf.InverseLerp(distances[index], distances[index + 1], wrapped);
            return Vector3.Lerp(points[index], points[next], fraction);
        }

        public SignalStop NextStop(float distance, out float ahead)
        {
            SignalStop closest = null;
            ahead = float.PositiveInfinity;
            foreach (SignalStop gate in signalStops)
            {
                float difference = gate.Distance - distance;
                if (!loop && difference < -.005f) continue;
                float candidate = Mathf.Abs(difference) < .005f ? 0f : loop ? Mathf.Repeat(difference, Length) : difference;
                if (candidate >= ahead) continue;
                ahead = candidate;
                closest = gate;
            }
            return closest;
        }
    }
}
