// MotionPlanner.cs - pure C# planning helpers (MoveJ / MoveL to tool-down poses).
using System.Collections.Generic;

namespace GoFaCell.Core
{
    public static class MotionPlanner
    {
        public const double LinearStep = 0.01;      // 10 mm Cartesian sampling for MoveL
        public const double MinMoveTime = 0.35;

        /// <summary>Joint-space move between two configurations.</summary>
        public static JointTrajectory JointMove(double[] qStart, double[] qEnd, double speedScale)
        {
            List<double[]> p = new List<double[]>(); p.Add((double[])qStart.Clone()); p.Add((double[])qEnd.Clone());
            return new JointTrajectory(p, speedScale, MinMoveTime);
        }

        /// <summary>MoveJ to a tool-down pose (robot-local coordinates), jaw axis along jawDir.</summary>
        public static bool ToolDownMove(double[] qStart, Vec3 targetLocal, Vec3 jawDir, double speedScale,
                                        out JointTrajectory traj, out double[] qEnd, out string error)
        {
            traj = null; qEnd = qStart; error = null;
            IkResult r = GoFaModel.SolveToolDown(targetLocal, jawDir, qStart, CellLayout.TcpOffset);
            if (!r.Converged)
            {
                error = "Target not reachable: " + targetLocal + " (pos err " + r.PosErr.ToString("F4") + " m, rot err " + r.RotErrDeg.ToString("F2") + " deg)";
                return false;
            }
            qEnd = r.Q; traj = JointMove(qStart, qEnd, speedScale); return true;
        }

        /// <summary>MoveL: straight Cartesian line, orientation held, solved with IK along the path.</summary>
        public static bool LinearMove(double[] qStart, Vec3 targetLocal, double speedScale,
                                      out JointTrajectory traj, out double[] qEnd, out string error)
        {
            traj = null; qEnd = qStart;
            List<double[]> path = new List<double[]>();
            if (!GoFaModel.PlanLinear(qStart, targetLocal, CellLayout.TcpOffset, LinearStep, path, out error)) return false;
            traj = new JointTrajectory(path, speedScale, MinMoveTime);
            qEnd = path[path.Count - 1]; return true;
        }
    }
}
