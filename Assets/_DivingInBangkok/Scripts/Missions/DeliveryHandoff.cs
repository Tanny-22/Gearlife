using UnityEngine;

namespace DivingInBangkok
{
    public sealed class DeliveryHandoff : MonoBehaviour
    {
        [SerializeField] private Transform driverView;
        [SerializeField] private Transform bagAndHand;
        [SerializeField, Min(.25f)] private float seconds = 1.6f;
        [SerializeField] private Vector3 bagRest = new(.34f, -.58f, .87f);
        [SerializeField] private Vector3 bagAtWindow = new(-.27f, -.20f, .70f);
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private float elapsed;
        private bool collecting;

        public bool Playing { get; private set; }

        public void Begin(bool collectingBag)
        {
            originalPosition = driverView.localPosition;
            originalRotation = driverView.localRotation;
            collecting = collectingBag;
            elapsed = 0f;
            Playing = true;
            bagAndHand.localPosition = collecting ? bagAtWindow : bagRest;
            bagAndHand.gameObject.SetActive(true);
        }

        public bool Advance(float deltaTime)
        {
            elapsed += deltaTime;
            float progress = Mathf.Clamp01(elapsed / seconds);
            float sway = Mathf.Sin(Mathf.PI * progress);
            driverView.localPosition = originalPosition + Vector3.left * (.08f * sway);
            driverView.localRotation = originalRotation * Quaternion.Euler(5f * sway, -23f * sway, 0);
            float transfer = Mathf.SmoothStep(0, 1, progress);
            bagAndHand.localPosition = Vector3.Lerp(collecting ? bagAtWindow : bagRest,
                collecting ? bagRest : bagAtWindow, transfer);
            return progress >= 1f;
        }

        public void End()
        {
            if (!Playing) return;
            Playing = false;
            if (driverView)
            {
                driverView.localPosition = originalPosition;
                driverView.localRotation = originalRotation;
            }
            if (bagAndHand) bagAndHand.gameObject.SetActive(false);
        }
    }
}
