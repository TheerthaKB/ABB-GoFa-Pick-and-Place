using System.Collections.Generic;
using UnityEngine;

namespace GoFaCell.Safety
{
    /// <summary>Records the worker's recent positions and derives velocity, speed and turn rate from them.</summary>
    public class HumanTracker : MonoBehaviour
    {
        public struct Sample { public float time; public Vector3 position; }

        public float historySeconds = 2f;      // length of the recorded trail
        public float velocityWindow = 0.35f;   // span used for the velocity estimate

        readonly List<Sample> history = new List<Sample>();
        public IReadOnlyList<Sample> History { get { return history; } }
        public Vector3 Position { get { return transform.position; } }
        public Vector3 Velocity { get; private set; }
        public float Speed { get { return Velocity.magnitude; } }
        public Vector3 Direction { get { return Speed > 0.05f ? Velocity.normalized : transform.forward; } }
        public float TurnRate { get; private set; }   // rad/s

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            float now = Time.time;
            history.Add(new Sample { time = now, position = transform.position });
            while (history.Count > 1 && now - history[0].time > historySeconds) history.RemoveAt(0);

            int i = history.Count - 1;
            while (i > 0 && now - history[i].time < velocityWindow) i--;
            float span = now - history[i].time;
            Vector3 v = span > 0.01f ? (transform.position - history[i].position) / span : Vector3.zero;
            v.y = 0f;

            float turn = 0f;
            if (v.magnitude > 0.2f && Velocity.magnitude > 0.2f)
                turn = Mathf.Clamp(Vector3.SignedAngle(Velocity, v, Vector3.up) * Mathf.Deg2Rad / dt, -2f, 2f);
            TurnRate = Mathf.Lerp(TurnRate, turn, 1f - Mathf.Exp(-6f * dt));
            Velocity = v;
        }
    }
}
