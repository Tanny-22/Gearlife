using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TrafficLight : MonoBehaviour
    {
        public enum Aspect { Red, Yellow, Green }

        [SerializeField] private IntersectionController.Axis axis;
        [SerializeField] private Renderer red;
        [SerializeField] private Renderer yellow;
        [SerializeField] private Renderer green;

        public IntersectionController.Axis Approach => axis;
        public Aspect Current { get; private set; }

        public void Show(Aspect aspect)
        {
            Current = aspect;
            if (red) red.enabled = aspect == Aspect.Red;
            if (yellow) yellow.enabled = aspect == Aspect.Yellow;
            if (green) green.enabled = aspect == Aspect.Green;
        }
    }
}
