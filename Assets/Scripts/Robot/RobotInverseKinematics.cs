using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell
{
    /// <summary>
    /// Unity-facing inverse kinematics. The maths lives in GoFaCell.Core (damped-least-squares IK on the exact
    /// CAD joint geometry); this component converts between world space and the robot base frame.
    /// </summary>
    public class RobotInverseKinematics : MonoBehaviour
    {
        public Transform robotBase;

        static Vec3 V(Vector3 v) { return new Vec3(v.x, v.y, v.z); }
        static Vector3 V(Vec3 v) { return new Vector3((float)v.X, (float)v.Y, (float)v.Z); }

        public bool PlanToolDown(double[] qStart, Vector3 worldTarget, Vector3 jawDirWorld, float speed,
                                 out JointTrajectory traj, out double[] qEnd, out string error)
        {
            Vector3 local = robotBase.InverseTransformPoint(worldTarget);
            Vector3 jaw = robotBase.InverseTransformDirection(jawDirWorld);
            return MotionPlanner.ToolDownMove(qStart, V(local), V(jaw), speed, out traj, out qEnd, out error);
        }

        public bool PlanLinear(double[] qStart, Vector3 worldTarget, float speed,
                               out JointTrajectory traj, out double[] qEnd, out string error)
        {
            Vector3 local = robotBase.InverseTransformPoint(worldTarget);
            return MotionPlanner.LinearMove(qStart, V(local), speed, out traj, out qEnd, out error);
        }

        public JointTrajectory PlanJoints(double[] qStart, double[] qEnd, float speed)
        {
            return MotionPlanner.JointMove(qStart, qEnd, speed);
        }

        /// <summary>TCP position in world space for a joint vector (forward kinematics).</summary>
        public Vector3 TcpWorld(double[] q)
        {
            var p = GoFaModel.Tcp(q, CellLayout.TcpOffset);   // (var: UnityEngine.Pose would be ambiguous)
            return robotBase.TransformPoint(V(p.P));
        }
    }
}
