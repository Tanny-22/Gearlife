using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TrafficManager : MonoBehaviour
    {
        [SerializeField] private TrafficVehicle vehiclePrefab;
        [SerializeField] private TrafficRoute[] routes;
        [SerializeField] private Transform trafficRoot;
        [SerializeField] private Transform player;
        [SerializeField, Min(0)] private int targetVehicles = 5;
        [SerializeField, Min(0f)] private float minimumSpawnDistance = 16f;
        [SerializeField, Min(0f)] private float maximumSpawnDistance = 115f;
        [SerializeField, Min(0f)] private float despawnDistance = 145f;
        [SerializeField, Min(.1f)] private float averageSpeed = 6.5f;
        [SerializeField, Min(.1f)] private float spawnInterval = .65f;
        [SerializeField] private Vector3 spawnClearance = new Vector3(1.05f, .55f, 3f);

        private readonly List<TrafficVehicle> vehicles = new List<TrafficVehicle>();
        private float countdown;
        private int nextRoute;
        private int[] nextSpawn;

        public IReadOnlyList<TrafficVehicle> Vehicles => vehicles;

        private void Awake()
        {
            if (!vehiclePrefab || !trafficRoot || !player || routes.Length == 0)
            {
                Debug.LogError("Traffic manager references are incomplete.", this);
                enabled = false;
                return;
            }

            nextSpawn = new int[routes.Length];
        }

        private void FixedUpdate() => Advance(Time.fixedDeltaTime);

        public void Advance(float deltaTime)
        {
            for (int i = vehicles.Count - 1; i >= 0; i--)
            {
                TrafficVehicle vehicle = vehicles[i];
                if (vehicle && !vehicle.Route.ReachedEnd(vehicle.Progress) &&
                    (vehicle.transform.position - player.position).sqrMagnitude <= despawnDistance * despawnDistance)
                    continue;

                if (vehicle)
                {
                    vehicle.gameObject.SetActive(false);
                    Destroy(vehicle.gameObject);
                }
                vehicles.RemoveAt(i);
            }

            countdown -= deltaTime;
            if (vehicles.Count >= targetVehicles || countdown > 0f)
                return;

            countdown = spawnInterval;
            for (int i = 0; i < routes.Length; i++)
            {
                int index = nextRoute;
                nextRoute = (nextRoute + 1) % routes.Length;
                if (TrySpawn(index)) return;
            }
        }

        private bool TrySpawn(int index)
        {
            TrafficRoute route = routes[index];
            if (!route || route.Length <= 0f) return false;
            for (int attempt = 0; attempt < route.SpawnCount; attempt++)
            {
                int slot = nextSpawn[index];
                nextSpawn[index] = (slot + 1) % route.SpawnCount;
                float progress = route.SpawnDistance(slot);
                if (progress < 0f) continue;
                route.GetPose(progress, out Vector3 position, out Quaternion rotation);
                float distance = (position - player.position).sqrMagnitude;
                if (distance < minimumSpawnDistance * minimumSpawnDistance ||
                    distance > maximumSpawnDistance * maximumSpawnDistance ||
                    Physics.CheckBox(position, spawnClearance, rotation, ~0, QueryTriggerInteraction.Ignore))
                    continue;

                TrafficVehicle vehicle = Instantiate(vehiclePrefab, position, rotation, trafficRoot);
                vehicle.Initialize(route, progress, averageSpeed * Random.Range(.86f, 1.12f));
                vehicles.Add(vehicle);
                return true;
            }
            return false;
        }
    }
}
