using UnityEngine;

namespace DivingInBangkok
{
    public sealed class ExaminationContact : MonoBehaviour
    {
        [SerializeField] private TutorialManager tutorial;
        private void OnCollisionEnter(Collision collision)
        {
            if (tutorial) tutorial.RecordContact(collision.collider, collision.relativeVelocity.magnitude);
        }
    }
}
