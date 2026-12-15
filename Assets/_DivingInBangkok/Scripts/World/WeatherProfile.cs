using UnityEngine;

namespace DivingInBangkok
{
    [CreateAssetMenu(menuName = "Diving in Bangkok/Weather Profile")]
    public sealed class WeatherProfile : ScriptableObject
    {
        [Range(0f, 1f)] public float rain;
        [Range(0f, 1f)] public float overcast;
        [Range(0f, 1f)] public float targetWetness;
    }
}
