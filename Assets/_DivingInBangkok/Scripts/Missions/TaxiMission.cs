using UnityEngine;

namespace DivingInBangkok
{
    [CreateAssetMenu(menuName = "Diving in Bangkok/Taxi Mission")]
    public sealed class TaxiMission : ScriptableObject
    {
        [Min(0)] public int baseFare = 35;
        [Min(0f)] public float bahtPerKilometer = 8f;
        [Min(0f)] public float includedTripSeconds = 75f;
        [Min(0f)] public float latePenaltyPerSecond = .3f;
        [Min(0)] public int maximumLatePenalty = 15;
        [Min(.1f)] public float stopHoldSeconds = .65f;
    }
}
