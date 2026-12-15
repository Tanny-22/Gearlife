using UnityEngine;

namespace DivingInBangkok
{
    public sealed class MissionUI : MonoBehaviour
    {
        public string Title { get; private set; }
        public string Instruction { get; private set; }

        public void SetStatus(string title, string message)
        {
            Title = title;
            Instruction = message;
        }
    }
}
