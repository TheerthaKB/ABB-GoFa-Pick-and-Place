using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell.Safety
{
    /// <summary>
    /// Reads the real GoFa: TCP speed from its transform, and future poses from the trajectory the existing
    /// pick-and-place code is playing. Prediction assumes PROGRAMMED speed (not the reduced safety speed),
    /// so a stopped robot does not look safe merely because it has been stopped.
    /// </summary>
    public class RobotTracker : MonoBehaviour
    {
        public RobotJointController robot;

        public float TcpSpeed { get; private set; }
        Vector3 lastTcp; bool hasLast;

        public Vector3 TcpPosition { get { return robot.tcp != null ? robot.tcp.position : robot.transform.position; } }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            Vector3 p = TcpPosition;
            float v = hasLast ? (p - lastTcp).magnitude / dt : 0f;
            if (v > 5f) v = 0f;   // RESET teleports the arm home: not a real speed
            TcpSpeed = Mathf.Lerp(TcpSpeed, v, 1f - Mathf.Exp(-10f * dt));
            lastTcp = p; hasLast = true;
        }

        /// <summary>World-space skeleton at each future step (index 0 = now).</summary>
        public Vec3[][] Predict(int steps, float dt)
        {
            var result = new Vec3[steps + 1][];
            JointTrajectory t = robot.ActiveTrajectory;
            double[] now = robot.Angles;
            for (int i = 0; i <= steps; i++)
            {
                double[] q = now;
                if (i > 0 && t != null && !robot.Halted) q = t.Sample(robot.TrajectoryTime + i * dt);
                Vec3[] s = RiskModel.Skeleton(q);
                for (int k = 0; k < s.Length; k++)
                {
                    Vector3 w = robot.transform.TransformPoint(new Vector3((float)s[k].X, (float)s[k].Y, (float)s[k].Z));
                    s[k] = new Vec3(w.x, w.y, w.z);
                }
                result[i] = s;
            }
            return result;
        }
    }
}
