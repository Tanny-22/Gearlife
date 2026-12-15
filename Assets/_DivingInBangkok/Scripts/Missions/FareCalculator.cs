using UnityEngine;

namespace DivingInBangkok
{
    public static class FareCalculator
    {
        public static int Calculate(TaxiMission mission, float meters, float seconds, out int penalty)
        {
            int gross = mission.baseFare + Mathf.RoundToInt(Mathf.Max(0f, meters) * .001f * mission.bahtPerKilometer);
            float lateSeconds = Mathf.Max(0f, seconds - mission.includedTripSeconds);
            penalty = Mathf.Min(gross, mission.maximumLatePenalty,
                Mathf.RoundToInt(lateSeconds * mission.latePenaltyPerSecond));
            return gross - penalty;
        }
    }
}
