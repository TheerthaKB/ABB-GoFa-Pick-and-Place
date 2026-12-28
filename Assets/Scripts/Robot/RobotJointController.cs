using System.Collections;
using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell
{
    /// <summary>
    /// Drives the six revolute joints of the ABB GoFa. Each joint transform is the frame of LINK01..LINK06
    /// with its origin exactly on the joint pivot (taken from the ABB CAD), so rotating the transform about the
    /// stored axis rotates that link and all its children. Angles are ABB-convention degrees.
    /// </summary>
    public class RobotJointController : MonoBehaviour
    {
        /// <summary>joints[0] = LINK01 (axis 1) ... joints[5] = LINK06 (axis 6).</summary>
        public Transform[] joints = new Transform[6];
        public Transform tcp;

        /// <summary>Set by the cycle controller on STOP: the running motion decelerates and holds.</summary>
        public bool Halted;
        public bool IsMoving { get; private set; }

        /// <summary>Speed override from the predictive safety layer: 1 = normal, 0 = protective stop.
        /// Independent of the operator's STOP (Halted), so neither can cancel the other.</summary>
        [System.NonSerialized] public float SafetyFactor = 1f;
        /// <summary>Read-only view of the motion being played, used for trajectory prediction.</summary>
        public JointTrajectory ActiveTrajectory { get; private set; }
        public float TrajectoryTime { get; private set; }

        readonly double[] q = new double[6];
        float motionFactor = 1f;

        static readonly Vector3[] AxisUnity =
        {
            new Vector3(0, 1, 0), new Vector3(0, 0, 1), new Vector3(0, 0, 1),
            new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0)
        };

        public double[] Angles { get { return (double[])q.Clone(); } }
        public float GetAngleDeg(int j) { return (float)(q[j] / GoFaModel.Rad); }
        public static float MinDeg(int j) { return (float)GoFaModel.MinDeg[j]; }
        public static float MaxDeg(int j) { return (float)GoFaModel.MaxDeg[j]; }

        public double[] HomeAngles()
        {
            double[] h = new double[6];
            for (int i = 0; i < 6; i++) h[i] = CellLayout.HomeDeg[i] * GoFaModel.Rad;
            return h;
        }

        public void SetHome() { SetAngles(HomeAngles()); }

        /// <summary>Set all six joints (radians), clamped to the ABB limits.</summary>
        public void SetAngles(double[] a)
        {
            for (int i = 0; i < 6; i++) q[i] = GoFaModel.Clamp(i, a[i]);
            Apply();
        }

        /// <summary>Independent control of a single joint (degrees).</summary>
        public void SetAngleDeg(int j, float deg)
        {
            q[j] = GoFaModel.Clamp(j, deg * GoFaModel.Rad);
            Apply();
        }

        void Apply()
        {
            for (int i = 0; i < 6; i++)
            {
                if (joints[i] == null) continue;
                // CAD->Unity mapping reverses handedness, so ABB-positive = Unity AngleAxis(-q).
                joints[i].localRotation = Quaternion.AngleAxis((float)(-q[i] / GoFaModel.Rad), AxisUnity[i]);
            }
        }

        public void CancelMotion() { IsMoving = false; motionFactor = 1f; ActiveTrajectory = null; }

        /// <summary>Play a smooth joint trajectory. Honors Halted (decelerates to a stop, resumes when released).</summary>
        public IEnumerator Play(JointTrajectory t)
        {
            IsMoving = true;
            ActiveTrajectory = t; TrajectoryTime = 0f;
            motionFactor = Mathf.Min(motionFactor, SafetyFactor);   // never start faster than safety allows
            float time = 0f;
            float dur = (float)t.Duration;
            while (time < dur - 1e-4f)
            {
                float target = Halted ? 0f : Mathf.Clamp01(SafetyFactor);
                motionFactor = Mathf.MoveTowards(motionFactor, target, Time.deltaTime * 4f);
                time = Mathf.Min(dur, time + Time.deltaTime * motionFactor);
                TrajectoryTime = time;
                SetAngles(t.Sample(time));
                yield return null;
            }
            SetAngles(t.End);
            IsMoving = false;
            ActiveTrajectory = null;
        }
    }
}
