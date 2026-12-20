using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class PoliceManager : MonoBehaviour
    {
        [SerializeField] private WantedStateController wanted;
        [SerializeField] private RoadGraph graph;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private VehicleFuel fuel;
        [SerializeField] private Wallet wallet;
        [SerializeField] private PursuitAI patrolPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Text status;
        [SerializeField, Min(0)] private int fineBaht;
        [SerializeField, Min(1f)] private float minimumSpawnDistance = 15f;
        [SerializeField, Min(1f)] private float reliefDistance = 90f;
        [SerializeField, Min(.1f)] private float surrenderSeconds = 2f;
        [SerializeField, Min(.1f)] private float fallbackSurrenderSeconds = 12f;
        private PursuitAI patrol;
        private float dispatch, stoppedSeconds, resultSeconds;
        private Transform lastPost;
        private readonly System.Collections.Generic.List<Vector3> dispatchPath = new System.Collections.Generic.List<Vector3>();

        public PursuitAI ActivePatrol => patrol;
        public int LastFine { get; private set; }

        private void FixedUpdate() => Advance(Time.fixedDeltaTime);

        public void Advance(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            if (!WantedStateController.Active)
            {
                resultSeconds = Mathf.Max(0f, resultSeconds - deltaTime);
                if (resultSeconds == 0f) Show("");
                return;
            }

            resultSeconds = 0f;
            float distance = patrol ? Vector3.Distance(taxi.transform.position, patrol.transform.position) : float.PositiveInfinity;
            if (patrol && (distance > reliefDistance || patrol.BlockedSeconds > 7f))
            {
                RetirePatrol();
                dispatch = 1.5f;
            }

            dispatch -= deltaTime;
            if (!patrol && dispatch <= 0f)
            {
                TryDispatch();
                dispatch = 1.3f;
            }

            bool disabled = taxi.Damage.IsSeverelyDamaged || (fuel && !fuel.HasFuel);
            bool surrendering = taxi.SpeedMetersPerSecond < .35f && (taxi.ParkingBrake || disabled);
            stoppedSeconds = surrendering ? stoppedSeconds + deltaTime : 0f;
            if (stoppedSeconds >= fallbackSurrenderSeconds || (stoppedSeconds >= surrenderSeconds && (distance < 12f || disabled)))
            {
                LastFine = Mathf.Min(wallet.Balance, fineBaht);
                if (LastFine > 0) wallet.TrySpend(LastFine, "ค่าปรับจราจร", "Traffic fine");
                wanted.Resolve();
                RetirePatrol();
                stoppedSeconds = dispatch = 0f;
                resultSeconds = 5f;
                Show($"INCIDENT RESOLVED | FINE {LastFine} BAHT | RESOLVED {WantedStateController.ResolvedCount}");
                return;
            }

            Show(surrendering ? "WANTED | STAY STOPPED TO RESOLVE" : "WANTED | STOP AND APPLY THE PARKING BRAKE");
        }

        private void TryDispatch()
        {
            if (!graph.TrySnap(taxi.transform.position, taxi.transform.forward, 16f, 2f, out var target)) return;
            Transform best = null;
            float nearest = float.PositiveInfinity;
            foreach (Transform post in spawnPoints)
            {
                float distance = Vector3.Distance(post.position, taxi.transform.position);
                float rank = distance + (post == lastPost ? 28f : 0f);
                if (distance < minimumSpawnDistance || distance >= reliefDistance || rank >= nearest ||
                    Physics.CheckBox(post.position + Vector3.up * .15f, new Vector3(1.15f, .38f, 2.25f), post.rotation,
                        ~0, QueryTriggerInteraction.Ignore)) continue;
                if (!graph.TrySnap(post.position, post.forward, 3f, 5f, out var from) ||
                    !graph.TryPlanBetween(from, target, dispatchPath)) continue;
                float routeMeters = 0f;
                for (int i = 1; i < dispatchPath.Count; i++)
                    routeMeters += Vector3.Distance(dispatchPath[i - 1], dispatchPath[i]);
                rank = routeMeters + (post == lastPost ? 28f : 0f);
                if (rank >= nearest) continue;
                nearest = rank;
                best = post;
            }

            if (!best) return;
            patrol = Instantiate(patrolPrefab, best.position, best.rotation, transform);
            patrol.Initialize(graph, taxi);
            lastPost = best;
        }

        private void RetirePatrol()
        {
            if (!patrol) return;
            patrol.gameObject.SetActive(false);
            Destroy(patrol.gameObject);
            patrol = null;
        }

        private void Show(string message)
        {
            if (status.text != message) status.text = message;
            if (status.gameObject.activeSelf != (message.Length > 0)) status.gameObject.SetActive(message.Length > 0);
        }
    }
}
