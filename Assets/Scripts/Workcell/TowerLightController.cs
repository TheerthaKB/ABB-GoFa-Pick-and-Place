using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Three-colour tower light. GREEN = running normally, YELLOW = standby / paused, RED = stopped
    /// (flashing red = error). Driven automatically from WorkcellStatus.
    /// </summary>
    public class TowerLightController : MonoBehaviour
    {
        public WorkcellStatus status;
        public Renderer redLamp, yellowLamp, greenLamp;
        public Light redLight, yellowLight, greenLight;

        static readonly Color Red = new Color(1f, 0.1f, 0.08f);
        static readonly Color Yellow = new Color(1f, 0.75f, 0.05f);
        static readonly Color Green = new Color(0.1f, 1f, 0.2f);

        void Update()
        {
            bool r = false, y = false, g = false;
            switch (status.System)
            {
                case SystemState.Running: g = true; break;
                case SystemState.Standby: y = true; break;
                case SystemState.Stopped: r = true; break;
                case SystemState.Error: r = Mathf.Repeat(Time.time, 1f) < 0.5f; break;
            }
            Set(redLamp, redLight, Red, r);
            Set(yellowLamp, yellowLight, Yellow, y);
            Set(greenLamp, greenLight, Green, g);
        }

        static void Set(Renderer lamp, Light light, Color col, bool on)
        {
            if (lamp != null)
            {
                Color body = on ? col : col * 0.18f;
                lamp.material.color = body;
                MaterialLibrary.SetEmission(lamp.material, on ? col * 2.2f : Color.black);
            }
            if (light != null) light.enabled = on;
        }
    }
}
