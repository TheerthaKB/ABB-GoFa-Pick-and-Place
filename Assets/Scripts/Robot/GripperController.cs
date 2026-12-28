using System.Collections;
using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Parallel-jaw gripper mounted on the flange of LINK06. Two fingers slide symmetrically along the
    /// jaw axis (tool local Z). Closing stops on the part width; the part is attached by the pick controller.
    /// </summary>
    public class GripperController : MonoBehaviour
    {
        public Transform fingerA, fingerB;      // slide along local +Z / -Z
        public Transform tcp;                    // tool centre point (between the fingertips)
        public float fingerThickness = 0.012f;
        public float openHalfGap = 0.050f;       // distance from centre line to inner finger face
        public float minHalfGap = 0.004f;
        public float speed = 0.12f;              // m/s per finger
        public bool Halted;
        [System.NonSerialized] public bool SafetyHalted;   // set by the predictive safety layer

        float halfGap;
        public float HalfGap { get { return halfGap; } }
        public bool IsOpen { get { return Mathf.Abs(halfGap - openHalfGap) < 0.0005f; } }

        void Awake() { halfGap = openHalfGap; ApplyGap(); }

        void ApplyGap()
        {
            float off = halfGap + fingerThickness * 0.5f;
            if (fingerA != null) { Vector3 p = fingerA.localPosition; p.z = off; fingerA.localPosition = p; }
            if (fingerB != null) { Vector3 p = fingerB.localPosition; p.z = -off; fingerB.localPosition = p; }
        }

        public void SetOpenImmediate() { halfGap = openHalfGap; ApplyGap(); }
        public void CancelMotion() { }

        /// <summary>Close until the inner faces are targetHalfGap from the centre (the part half-width).</summary>
        public IEnumerator Close(float targetHalfGap)
        {
            targetHalfGap = Mathf.Max(minHalfGap, targetHalfGap);
            while (Mathf.Abs(halfGap - targetHalfGap) > 1e-4f)
            {
                if (!Halted && !SafetyHalted) { halfGap = Mathf.MoveTowards(halfGap, targetHalfGap, speed * Time.deltaTime); ApplyGap(); }
                yield return null;
            }
            halfGap = targetHalfGap; ApplyGap();
        }

        public IEnumerator Open()
        {
            while (Mathf.Abs(halfGap - openHalfGap) > 1e-4f)
            {
                if (!Halted && !SafetyHalted) { halfGap = Mathf.MoveTowards(halfGap, openHalfGap, speed * Time.deltaTime); ApplyGap(); }
                yield return null;
            }
            halfGap = openHalfGap; ApplyGap();
        }
    }
}
