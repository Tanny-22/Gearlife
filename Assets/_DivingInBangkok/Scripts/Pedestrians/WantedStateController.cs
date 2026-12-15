using UnityEngine;

namespace DivingInBangkok
{
    public sealed class WantedStateController : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static int ResolvedCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            Active = false;
            ResolvedCount = 0;
        }

        public void RaiseAlert() => Active = true;

        public void Resolve()
        {
            if (!Active) return;
            Active = false;
            ResolvedCount++;
        }
    }
}
