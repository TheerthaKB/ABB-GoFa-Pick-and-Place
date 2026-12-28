// Pure C# (no Unity) prediction and risk maths for PREDICTIVE-SAFE, so it can be tested outside the editor.
using System;

namespace GoFaCell.Core
{
    public enum RiskLevel { Low, Medium, High }

    public struct RiskResult
    {
        public double CurrentClearance;   // surface-to-surface distance now (m)
        public double MinClearance;       // smallest predicted clearance over the horizon (m)
        public double MinTime;            // when it happens (s from now)
        public double Ttc;                // first time the conflict buffer is breached; -1 = no conflict
        public double Score;              // 0..100
        public int ClosestRobotSegment;   // link segment at MinTime
    }

    public static class RiskModel
    {
        public const double HumanRadius = 0.25, RobotRadius = 0.10;
        public const double HumanBottom = 0.25, HumanTop = 1.55;
        public const double SafeClearance = 1.60;     // score 0 at or beyond this
        public const double FullClearance = 0.20;     // score 100 at or below this
        public const double ConflictBuffer = 0.35;    // defines a predicted conflict (TTC)
        public const double MediumScore = 35, HighScore = 70;

        /// <summary>Robot skeleton in the robot base frame: base, J2, J3, J5, TCP (4 segments).</summary>
        public static Vec3[] Skeleton(double[] q)
        {
            Pose[] f = GoFaModel.LinkFrames(q);
            Pose tcp = GoFaModel.Tcp(q, CellLayout.TcpOffset);
            return new[] { new Vec3(0, 0.1, 0), f[1].P, f[2].P, f[4].P, tcp.P };
        }

        /// <summary>Constant speed + constant turn rate extrapolation on the floor plane.</summary>
        public static Vec3[] PredictHuman(Vec3 pos, Vec3 vel, double turnRate, int steps, double dt)
        {
            var path = new Vec3[steps + 1];
            path[0] = pos;
            double speed = Math.Sqrt(vel.X * vel.X + vel.Z * vel.Z), heading = Math.Atan2(vel.X, vel.Z);
            for (int i = 1; i <= steps; i++)
            {
                if (speed > 0.05)
                {
                    if ((i - 1) * dt < 1.0) heading += turnRate * dt;   // do not extrapolate a turn for ever
                    pos = pos + new Vec3(Math.Sin(heading), 0, Math.Cos(heading)) * (speed * dt);
                }
                path[i] = pos;
            }
            return path;
        }

        static double Clamp01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        /// <summary>Closest distance between two line segments.</summary>
        public static double SegmentDistance(Vec3 p1, Vec3 q1, Vec3 p2, Vec3 q2)
        {
            Vec3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
            double a = Vec3.Dot(d1, d1), e = Vec3.Dot(d2, d2), f = Vec3.Dot(d2, r), s = 0, t = 0;
            if (a > 1e-12 && e > 1e-12)
            {
                double b = Vec3.Dot(d1, d2), c = Vec3.Dot(d1, r), den = a * e - b * b;
                s = den > 1e-12 ? Clamp01((b * f - c * e) / den) : 0;
                t = (b * s + f) / e;
                if (t < 0) { t = 0; s = Clamp01(-c / a); }
                else if (t > 1) { t = 1; s = Clamp01((b - c) / a); }
            }
            else if (a > 1e-12) s = Clamp01(-Vec3.Dot(d1, r) / a);
            else if (e > 1e-12) t = Clamp01(f / e);
            return ((p1 + d1 * s) - (p2 + d2 * t)).Length;
        }

        /// <summary>Surface clearance between the human capsule (feet at 'human') and the robot capsule chain.
        /// Both must be in the same frame, with 'floorY' the floor height in that frame.</summary>
        public static double Clearance(Vec3 human, double floorY, Vec3[] robot, out int segment)
        {
            Vec3 lo = new Vec3(human.X, floorY + HumanBottom, human.Z), hi = new Vec3(human.X, floorY + HumanTop, human.Z);
            double best = double.MaxValue; segment = 0;
            for (int i = 0; i + 1 < robot.Length; i++)
            {
                double d = SegmentDistance(lo, hi, robot[i], robot[i + 1]);
                if (d < best) { best = d; segment = i; }
            }
            return Math.Max(0, best - HumanRadius - RobotRadius);
        }

        static double Severity(double clearance) { return Clamp01((SafeClearance - clearance) / (SafeClearance - FullClearance)); }

        /// <summary>Compare time-aligned human and robot predictions (index i = i*dt seconds ahead).</summary>
        public static RiskResult Evaluate(Vec3[] human, Vec3[][] robot, double floorY, double dt)
        {
            var res = new RiskResult { MinClearance = double.MaxValue, Ttc = -1 };
            double score = 0, horizon = Math.Max(dt, (human.Length - 1) * dt);
            for (int i = 0; i < human.Length; i++)
            {
                int seg;
                double c = Clearance(human[i], floorY, robot[i], out seg), t = i * dt;
                if (i == 0) res.CurrentClearance = c;
                if (c < res.MinClearance) { res.MinClearance = c; res.MinTime = t; res.ClosestRobotSegment = seg; }
                if (res.Ttc < 0 && c <= ConflictBuffer) res.Ttc = t;
                // far-future conflicts weigh less (down to 45 % at the end of the horizon)
                score = Math.Max(score, Severity(c) * (1.0 - 0.55 * t / horizon));
            }
            res.Score = 100 * score;
            return res;
        }

        public static RiskLevel Classify(double score)
        {
            return score >= HighScore ? RiskLevel.High : score >= MediumScore ? RiskLevel.Medium : RiskLevel.Low;
        }
    }

    /// <summary>Escalates immediately; relaxes one level only after it has been safe for ReleaseDelay seconds.</summary>
    public sealed class SafetyLatch
    {
        public double ReleaseDelay = 1.0;
        public RiskLevel Level { get; private set; }
        double calm;
        public RiskLevel Update(RiskLevel measured, double dt)
        {
            if (measured >= Level) { Level = measured; calm = 0; }
            else if ((calm += dt) >= ReleaseDelay) { Level = Level - 1; calm = 0; }
            return Level;
        }
    }
}
