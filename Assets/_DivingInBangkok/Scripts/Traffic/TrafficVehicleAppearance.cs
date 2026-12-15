using System;
using UnityEngine;

namespace DivingInBangkok
{
    // Visuals only. TrafficVehicle remains responsible for movement, spacing and junctions.
    public sealed class TrafficVehicleAppearance : MonoBehaviour
    {
        [Serializable] public sealed class Finish
        {
            public string name;
            public Material paint;
            public Material wheels;
        }
        [Serializable] public sealed class Surface
        {
            public Renderer renderer;
            public int materialSlot;
        }

        [SerializeField] private Finish[] finishes = Array.Empty<Finish>();
        [SerializeField] private Surface[] paintedSurfaces = Array.Empty<Surface>();
        [SerializeField] private Surface[] wheelSurfaces = Array.Empty<Surface>();
        [SerializeField] private bool randomizeFinish = true;
        [SerializeField, Min(0)] private int finishIndex;
        [Tooltip("Front left, front right, rear left, rear right. These are mesh transforms, not colliders.")]
        [SerializeField] private Transform[] wheels = new Transform[4];
        [SerializeField, Min(.01f)] private float wheelRadius = .2986975f;
        [SerializeField, Min(.1f)] private float wheelbase = 2.61f;
        [SerializeField, Range(0, 45)] private float maximumSteering = 29;

        private Quaternion[] wheelRest;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private float roll;
        private float steering;
        public string SelectedFinish => finishes.Length == 0 ? "" : finishes[finishIndex].name;

        private void Awake()
        {
            if (wheels.Length != 4 || Array.Exists(wheels, wheel => !wheel))
            {
                Debug.LogError("Traffic vehicle wheel references are incomplete.", this);
                enabled = false;
                return;
            }
            if (finishes.Length > 0)
            {
                finishIndex = randomizeFinish ? UnityEngine.Random.Range(0, finishes.Length) : Mathf.Clamp(finishIndex, 0, finishes.Length - 1);
                Apply(paintedSurfaces, finishes[finishIndex].paint);
                Apply(wheelSurfaces, finishes[finishIndex].wheels);
            }
            wheelRest = Array.ConvertAll(wheels, wheel => wheel.localRotation);
            previousPosition = transform.position;
            previousRotation = transform.rotation;
        }

        private static void Apply(Surface[] surfaces, Material material)
        {
            if (!material) return;
            foreach (var surface in surfaces)
            {
                if (!surface.renderer) continue;
                var materials = surface.renderer.sharedMaterials;
                if (surface.materialSlot < 0 || surface.materialSlot >= materials.Length) continue;
                materials[surface.materialSlot] = material;
                surface.renderer.sharedMaterials = materials;
            }
        }

        private void LateUpdate()
        {
            Vector3 displacement = transform.position - previousPosition;
            Vector3 heading = previousRotation * Vector3.forward + transform.forward;
            float travel = Vector3.Dot(displacement, heading.normalized);
            float yaw = Mathf.DeltaAngle(previousRotation.eulerAngles.y, transform.eulerAngles.y);
            previousPosition = transform.position;
            previousRotation = transform.rotation;
            if (Time.deltaTime <= 0 || displacement.sqrMagnitude > 9) return; // Ignore spawn/teleport jumps.
            roll = Mathf.Repeat(roll + travel / wheelRadius * Mathf.Rad2Deg, 360);
            float targetSteering = Mathf.Abs(travel) > .001f
                ? Mathf.Clamp(Mathf.Atan(wheelbase * yaw * Mathf.Deg2Rad / travel) * Mathf.Rad2Deg, -maximumSteering, maximumSteering)
                : 0;
            steering = Mathf.Lerp(steering, targetSteering, 1 - Mathf.Exp(-12 * Time.deltaTime));
            for (int i = 0; i < wheels.Length; i++)
                wheels[i].localRotation = Quaternion.AngleAxis(i < 2 ? steering : 0, Vector3.up) * wheelRest[i] * Quaternion.AngleAxis(roll, Vector3.right);
        }
    }
}
