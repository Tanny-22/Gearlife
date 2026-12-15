using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>Slow, subtle camera sway for the 3D main menu backdrop.</summary>
    public sealed class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] private float yawDegrees = 2.2f, pitchDegrees = .6f, period = 18f, slide = .6f;
        private Vector3 basePos; private Quaternion baseRot;
        private void Awake() { basePos = transform.position; baseRot = transform.rotation; }
        private void Update()
        {
            float t = Time.unscaledTime * Mathf.PI * 2f / period;
            transform.rotation = baseRot * Quaternion.Euler(Mathf.Sin(t * .7f) * pitchDegrees, Mathf.Sin(t) * yawDegrees, 0f);
            transform.position = basePos + transform.right * Mathf.Sin(t * .5f) * slide;
        }
    }
}
