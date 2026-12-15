using UnityEngine;

namespace DivingInBangkok
{
    public sealed class PassengerNPC : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField, Min(.1f)] private float walkingSpeed = 2.2f;

        private Vector3 destination;
        private bool walking;
        private bool hideAtDestination;

        public bool IsWalking => walking;

        public void Hide()
        {
            walking = false;
            visual.SetActive(false);
        }

        public void WaitAt(Vector3 position)
        {
            walking = false;
            transform.position = position;
            visual.SetActive(true);
        }

        public void WalkTo(Vector3 position, bool hideAfter)
        {
            destination = position;
            hideAtDestination = hideAfter;
            walking = true;
        }

        public void Advance(float deltaTime)
        {
            if (!walking)
                return;

            transform.position = Vector3.MoveTowards(transform.position, destination, walkingSpeed * deltaTime);
            if ((transform.position - destination).sqrMagnitude > .0001f)
                return;

            walking = false;
            visual.SetActive(!hideAtDestination);
        }
    }
}
