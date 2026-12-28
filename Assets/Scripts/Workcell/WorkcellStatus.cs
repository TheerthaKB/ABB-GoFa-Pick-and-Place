using UnityEngine;

namespace GoFaCell
{
    /// <summary>High level state shown on the tower light, console and HUD.</summary>
    public enum SystemState { Standby, Running, Stopped, Error }

    /// <summary>Shared, read-mostly status blackboard for the whole workcell.</summary>
    public class WorkcellStatus : MonoBehaviour
    {
        public SystemState System = SystemState.Standby;
        public string Operation = "Standby - press START";
        public string Conveyor = "STOPPED";
        public string Robot = "HOME";
        public int PlacedCount;
        public string LastMessage = "";

        public string SystemText
        {
            get
            {
                switch (System)
                {
                    case SystemState.Running: return "RUNNING";
                    case SystemState.Stopped: return "STOPPED";
                    case SystemState.Error: return "ERROR";
                    default: return "STANDBY";
                }
            }
        }

        public Color SystemColor
        {
            get
            {
                switch (System)
                {
                    case SystemState.Running: return new Color(0.2f, 0.9f, 0.3f);
                    case SystemState.Stopped: return new Color(1f, 0.25f, 0.2f);
                    case SystemState.Error: return new Color(1f, 0.25f, 0.2f);
                    default: return new Color(1f, 0.8f, 0.1f);
                }
            }
        }
    }
}
