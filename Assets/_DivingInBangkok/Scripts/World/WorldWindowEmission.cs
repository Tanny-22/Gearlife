using System;
using UnityEngine;
namespace DivingInBangkok
{
    public sealed class WorldWindowEmission : MonoBehaviour
    {
        [Serializable] public sealed class Surface {public Renderer renderer;public int slot;}
        [SerializeField] private TimeOfDayController timeOfDay;
        [SerializeField] private Surface[] surfaces=Array.Empty<Surface>();
        [SerializeField] private Color color=new Color(.65f,.45f,.22f);
        private MaterialPropertyBlock block;private float applied=-10;
        private void Awake(){if(!timeOfDay)timeOfDay=FindFirstObjectByType<TimeOfDayController>();block=new MaterialPropertyBlock();}
        private void LateUpdate()
        {
            if(!timeOfDay)return;float level=1-timeOfDay.Daylight;if(Mathf.Abs(level-applied)<.01f)return;applied=level;
            foreach(var surface in surfaces){if(!surface.renderer)continue;surface.renderer.GetPropertyBlock(block,surface.slot);block.SetColor("_EmissionColor",color*level);surface.renderer.SetPropertyBlock(block,surface.slot);block.Clear();}
        }
    }
}
