// GoFaKinematics.cs
// Pure C# (System only) kinematic model of the ABB GoFa CRB 15000-10/1.52.
// Pivots and axes were extracted from the supplied ABB CAD (STEP + OBJ):
//   J1  vertical (Z_cad) through the base axis
//   J2  Y_cad axis through (x=150, z=400)  mm
//   J3  Y_cad axis through (x=150, z=1107) mm
//   J4  X_cad axis at   (y=0,  z=1217)     mm
//   J5  Y_cad axis through (x=787, z=1217) mm
//   J6  X_cad axis at   (y=0,  z=1297)     mm  (flange face at x=888 mm)
// Joint limits are the ABB GoFa 10 kg datasheet values.
//
// COORDINATES: everything here is in Unity-style coordinates (metres, Y up).
//   unity = (x_cad, z_cad, y_cad) / 1000   (CAD Z-up -> Unity Y-up)
// Joint angles q are ABB-convention (right-handed about the CAD axis). Because the
// CAD->Unity mapping reverses handedness, the Unity rotation is AngleAxis(-q, axis).
using System;
using System.Collections.Generic;

namespace GoFaCell.Core
{
    public struct Vec3
    {
        public double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator *(Vec3 a, double s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }
        public static double Dot(Vec3 a, Vec3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static Vec3 Cross(Vec3 a, Vec3 b) { return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public double Length { get { return Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public Vec3 Normalized { get { double l = Length; return l < 1e-12 ? new Vec3(0, 0, 0) : new Vec3(X / l, Y / l, Z / l); } }
        public override string ToString() { return string.Format("({0:F4}, {1:F4}, {2:F4})", X, Y, Z); }
    }

    /// <summary>3x3 rotation matrix, row-major.</summary>
    public struct Mat3
    {
        public double M00, M01, M02, M10, M11, M12, M20, M21, M22;
        public static Mat3 Identity { get { Mat3 m = new Mat3(); m.M00 = m.M11 = m.M22 = 1; return m; } }

        public static Mat3 FromColumns(Vec3 x, Vec3 y, Vec3 z)
        {
            Mat3 m = new Mat3();
            m.M00 = x.X; m.M10 = x.Y; m.M20 = x.Z;
            m.M01 = y.X; m.M11 = y.Y; m.M21 = y.Z;
            m.M02 = z.X; m.M12 = z.Y; m.M22 = z.Z;
            return m;
        }
        public Vec3 Col0 { get { return new Vec3(M00, M10, M20); } }
        public Vec3 Col1 { get { return new Vec3(M01, M11, M21); } }
        public Vec3 Col2 { get { return new Vec3(M02, M12, M22); } }

        public static Mat3 operator *(Mat3 a, Mat3 b)
        {
            Mat3 r = new Mat3();
            r.M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20;
            r.M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21;
            r.M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22;
            r.M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20;
            r.M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21;
            r.M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22;
            r.M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20;
            r.M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21;
            r.M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22;
            return r;
        }
        public static Vec3 operator *(Mat3 a, Vec3 v)
        {
            return new Vec3(a.M00 * v.X + a.M01 * v.Y + a.M02 * v.Z,
                            a.M10 * v.X + a.M11 * v.Y + a.M12 * v.Z,
                            a.M20 * v.X + a.M21 * v.Y + a.M22 * v.Z);
        }
        public Mat3 Transposed
        {
            get
            {
                Mat3 r = new Mat3();
                r.M00 = M00; r.M01 = M10; r.M02 = M20;
                r.M10 = M01; r.M11 = M11; r.M12 = M21;
                r.M20 = M02; r.M21 = M12; r.M22 = M22;
                return r;
            }
        }
        /// <summary>Rodrigues rotation; identical to Unity's Quaternion.AngleAxis(angleRad in degrees, axis).</summary>
        public static Mat3 AxisAngle(Vec3 axis, double angleRad)
        {
            Vec3 a = axis.Normalized;
            double c = Math.Cos(angleRad), s = Math.Sin(angleRad), t = 1 - c;
            Mat3 r = new Mat3();
            r.M00 = t * a.X * a.X + c;        r.M01 = t * a.X * a.Y - s * a.Z; r.M02 = t * a.X * a.Z + s * a.Y;
            r.M10 = t * a.X * a.Y + s * a.Z;  r.M11 = t * a.Y * a.Y + c;       r.M12 = t * a.Y * a.Z - s * a.X;
            r.M20 = t * a.X * a.Z - s * a.Y;  r.M21 = t * a.Y * a.Z + s * a.X; r.M22 = t * a.Z * a.Z + c;
            return r;
        }
        /// <summary>Rotation vector (axis * angle) of this rotation.</summary>
        public Vec3 ToRotationVector()
        {
            double tr = M00 + M11 + M22;
            double cosA = Math.Max(-1.0, Math.Min(1.0, (tr - 1.0) * 0.5));
            double ang = Math.Acos(cosA);
            Vec3 v = new Vec3(M21 - M12, M02 - M20, M10 - M01);
            if (ang < 1e-7) return v * 0.5;
            if (Math.PI - ang < 1e-4)
            {
                // near 180 degrees: axis from the diagonal
                double xx = Math.Sqrt(Math.Max(0, (M00 + 1) * 0.5));
                double yy = Math.Sqrt(Math.Max(0, (M11 + 1) * 0.5));
                double zz = Math.Sqrt(Math.Max(0, (M22 + 1) * 0.5));
                if (xx >= yy && xx >= zz) { yy = (M01 + M10) >= 0 ? yy : -yy; zz = (M02 + M20) >= 0 ? zz : -zz; }
                else if (yy >= zz) { xx = (M01 + M10) >= 0 ? xx : -xx; zz = (M12 + M21) >= 0 ? zz : -zz; }
                else { xx = (M02 + M20) >= 0 ? xx : -xx; yy = (M12 + M21) >= 0 ? yy : -yy; }
                return new Vec3(xx, yy, zz).Normalized * ang;
            }
            return v.Normalized * ang;
        }
    }

    public struct Pose
    {
        public Vec3 P; public Mat3 R;
        public Pose(Vec3 p, Mat3 r) { P = p; R = r; }
    }

    public struct IkResult
    {
        public bool Converged; public double[] Q; public double PosErr; public double RotErrDeg; public int Iterations;
    }

    public static class GoFaModel
    {
        public const int N = 6;
        public const double Rad = Math.PI / 180.0;

        // ---- limits (ABB GoFa CRB 15000-10/1.52 datasheet) -------------------------------------
        public static readonly double[] MinDeg = { -270, -180, -225, -180, -180, -270 };
        public static readonly double[] MaxDeg = { 270, 180, 85, 180, 180, 270 };
        public static readonly double[] MaxSpeedDeg = { 120, 120, 125, 200, 200, 200 };

        // ---- zero-pose pivot positions (Unity coords, metres) ----------------------------------
        public static readonly Vec3[] Pivot =
        {
            new Vec3(0.000, 0.000, 0.0),   // J1
            new Vec3(0.150, 0.400, 0.0),   // J2
            new Vec3(0.150, 1.107, 0.0),   // J3
            new Vec3(0.150, 1.217, 0.0),   // J4 (point on axis)
            new Vec3(0.787, 1.217, 0.0),   // J5
            new Vec3(0.787, 1.297, 0.0)    // J6 (point on axis)
        };
        // rotation axes at zero pose (Unity coords)
        public static readonly Vec3[] Axis =
        {
            new Vec3(0, 1, 0), new Vec3(0, 0, 1), new Vec3(0, 0, 1),
            new Vec3(1, 0, 0), new Vec3(0, 0, 1), new Vec3(1, 0, 0)
        };
        /// <summary>Flange face centre relative to the J6 pivot, along the J6 axis (CAD: x = 888 mm).</summary>
        public const double FlangeOffset = 0.101;

        public static double[] ZeroQ() { return new double[N]; }

        public static double Clamp(int j, double qRad)
        {
            return Math.Max(MinDeg[j] * Rad, Math.Min(MaxDeg[j] * Rad, qRad));
        }

        /// <summary>World pose of every link frame (origin at that joint's pivot).</summary>
        public static Pose[] LinkFrames(double[] q)
        {
            Pose[] f = new Pose[N];
            Vec3 p = new Vec3(0, 0, 0); Mat3 r = Mat3.Identity; Vec3 prevPivot = new Vec3(0, 0, 0);
            for (int i = 0; i < N; i++)
            {
                p = p + r * (Pivot[i] - prevPivot);
                r = r * Mat3.AxisAngle(Axis[i], -q[i]);
                f[i] = new Pose(p, r);
                prevPivot = Pivot[i];
            }
            return f;
        }

        /// <summary>Tool centre point pose. tcpOffset = distance from the J6 pivot along the J6 axis.</summary>
        public static Pose Tcp(double[] q, double tcpOffset)
        {
            Pose[] f = LinkFrames(q);
            Pose l6 = f[N - 1];
            return new Pose(l6.P + l6.R * new Vec3(tcpOffset, 0, 0), l6.R);
        }

        // ---- inverse kinematics (damped least squares, numerical Jacobian) ---------------------
        static double[] SolveLinear(double[,] a, double[] b)
        {
            int n = b.Length; double[,] m = new double[n, n + 1];
            for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) m[i, j] = a[i, j]; m[i, n] = b[i]; }
            for (int c = 0; c < n; c++)
            {
                int piv = c; for (int r = c + 1; r < n; r++) if (Math.Abs(m[r, c]) > Math.Abs(m[piv, c])) piv = r;
                if (Math.Abs(m[piv, c]) < 1e-14) return new double[n];
                if (piv != c) for (int k = 0; k <= n; k++) { double t = m[c, k]; m[c, k] = m[piv, k]; m[piv, k] = t; }
                for (int r = c + 1; r < n; r++)
                {
                    double f = m[r, c] / m[c, c];
                    for (int k = c; k <= n; k++) m[r, k] -= f * m[c, k];
                }
            }
            double[] x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double s = m[i, n]; for (int j = i + 1; j < n; j++) s -= m[i, j] * x[j];
                x[i] = s / m[i, i];
            }
            return x;
        }

        static void Error(double[] q, double off, Vec3 tp, Mat3 tr, double[] e)
        {
            Pose c = Tcp(q, off);
            Vec3 dp = tp - c.P; Vec3 dr = (tr * c.R.Transposed).ToRotationVector();
            e[0] = dp.X; e[1] = dp.Y; e[2] = dp.Z; e[3] = dr.X; e[4] = dr.Y; e[5] = dr.Z;
        }

        /// <summary>Solve for joint angles (radians) reaching target TCP pose. Seed is kept near.</summary>
        public static IkResult SolveIK(Vec3 targetPos, Mat3 targetRot, double[] seed, double tcpOffset,
                                       int maxIter = 400, double posTol = 1e-4, double rotTolDeg = 0.05)
        {
            double[] q = (double[])seed.Clone();
            for (int j = 0; j < N; j++) q[j] = Clamp(j, q[j]);
            double[] e = new double[6]; double[] e2 = new double[6];
            double lambda = 0.05; int it;
            IkResult res = new IkResult();
            for (it = 0; it < maxIter; it++)
            {
                Error(q, tcpOffset, targetPos, targetRot, e);
                double pe = Math.Sqrt(e[0] * e[0] + e[1] * e[1] + e[2] * e[2]);
                double re = Math.Sqrt(e[3] * e[3] + e[4] * e[4] + e[5] * e[5]) / Rad;
                if (pe < posTol && re < rotTolDeg) { res.Converged = true; res.PosErr = pe; res.RotErrDeg = re; break; }
                // Jacobian (J[row, joint]) via finite differences of the error
                double[,] J = new double[6, N];
                const double h = 1e-6;
                for (int j = 0; j < N; j++)
                {
                    double old = q[j]; q[j] = old + h; Error(q, tcpOffset, targetPos, targetRot, e2); q[j] = old;
                    for (int r = 0; r < 6; r++) J[r, j] = -(e2[r] - e[r]) / h;   // d(task)/dq = -d(err)/dq
                }
                // A = J J^T + lambda^2 I
                double[,] A = new double[6, 6];
                for (int r = 0; r < 6; r++)
                    for (int c = 0; c < 6; c++)
                    {
                        double s = 0; for (int k = 0; k < N; k++) s += J[r, k] * J[c, k];
                        A[r, c] = s + (r == c ? lambda * lambda : 0);
                    }
                double[] y = SolveLinear(A, e);
                double maxStep = 0; double[] dq = new double[N];
                for (int j = 0; j < N; j++) { double s = 0; for (int r = 0; r < 6; r++) s += J[r, j] * y[r]; dq[j] = s; maxStep = Math.Max(maxStep, Math.Abs(s)); }
                double scale = maxStep > 0.25 ? 0.25 / maxStep : 1.0;
                for (int j = 0; j < N; j++) q[j] = Clamp(j, q[j] + dq[j] * scale);
                res.PosErr = pe; res.RotErrDeg = re;
            }
            res.Iterations = it; res.Q = q;
            if (!res.Converged)
            {
                Error(q, tcpOffset, targetPos, targetRot, e);
                res.PosErr = Math.Sqrt(e[0] * e[0] + e[1] * e[1] + e[2] * e[2]);
                res.RotErrDeg = Math.Sqrt(e[3] * e[3] + e[4] * e[4] + e[5] * e[5]) / Rad;
                res.Converged = res.PosErr < posTol * 2 && res.RotErrDeg < rotTolDeg * 2;
            }
            return res;
        }

        /// <summary>Tool pointing straight down (tool X axis = world -Y) with the jaw axis (tool Z) along jawDir.</summary>
        public static Mat3 ToolDown(Vec3 jawDir)
        {
            Vec3 x = new Vec3(0, -1, 0);
            Vec3 z = (jawDir - x * Vec3.Dot(jawDir, x)).Normalized;
            Vec3 y = Vec3.Cross(z, x);          // x = y cross z  (Unity basis convention)
            return Mat3.FromColumns(x, y, z);
        }

        public static double JointDistance(double[] a, double[] b)
        {
            double s = 0; for (int i = 0; i < N; i++) { double d = a[i] - b[i]; s += d * d; }
            return Math.Sqrt(s);
        }

        /// <summary>Try the jaw direction both ways (the jaws are symmetric) and keep the closest solution.</summary>
        public static IkResult SolveToolDown(Vec3 pos, Vec3 jawDir, double[] seed, double tcpOffset)
        {
            IkResult a = SolveIK(pos, ToolDown(jawDir), seed, tcpOffset);
            IkResult b = SolveIK(pos, ToolDown(-jawDir), seed, tcpOffset);
            if (a.Converged && b.Converged) return JointDistance(a.Q, seed) <= JointDistance(b.Q, seed) ? a : b;
            return a.Converged ? a : b;
        }

        /// <summary>Straight Cartesian line (tool orientation fixed) turned into a dense joint path.</summary>
        public static bool PlanLinear(double[] qStart, Vec3 target, double tcpOffset, double step, List<double[]> path, out string error)
        {
            error = null;
            Pose start = Tcp(qStart, tcpOffset);
            Vec3 d = target - start.P; double len = d.Length;
            int n = Math.Max(1, (int)Math.Ceiling(len / step));
            double[] q = (double[])qStart.Clone();
            path.Add((double[])q.Clone());
            for (int i = 1; i <= n; i++)
            {
                Vec3 p = start.P + d * ((double)i / n);
                IkResult r = SolveIK(p, start.R, q, tcpOffset, 120);
                if (!r.Converged) { error = "IK failed on linear segment at step " + i + "/" + n + " pos=" + p + " err=" + r.PosErr.ToString("F4"); return false; }
                q = r.Q; path.Add((double[])q.Clone());
            }
            return true;
        }
    }

    /// <summary>Time-parameterised joint-space path with per-joint speed limits and a smooth (quintic) profile.</summary>
    public sealed class JointTrajectory
    {
        readonly List<double[]> pts; readonly double[] cum; readonly double total;
        public double Duration { get; private set; }

        public JointTrajectory(IList<double[]> points, double speedScale, double minDuration)
        {
            pts = new List<double[]>(); foreach (double[] p in points) pts.Add((double[])p.Clone());
            cum = new double[pts.Count]; double c = 0; cum[0] = 0;
            for (int i = 1; i < pts.Count; i++)
            {
                double seg = 0;
                for (int j = 0; j < GoFaModel.N; j++)
                    seg = Math.Max(seg, Math.Abs(pts[i][j] - pts[i - 1][j]) / (GoFaModel.MaxSpeedDeg[j] * GoFaModel.Rad));
                c += seg; cum[i] = c;
            }
            total = c;
            Duration = Math.Max(minDuration, 1.875 * total / Math.Max(0.05, speedScale));
        }

        public double[] End { get { return (double[])pts[pts.Count - 1].Clone(); } }

        public double[] Sample(double t)
        {
            double tau = Duration <= 1e-9 ? 1 : Math.Max(0, Math.Min(1, t / Duration));
            double s = tau * tau * tau * (10 - 15 * tau + 6 * tau * tau);        // quintic smoothstep
            if (pts.Count == 1 || total <= 1e-12) return (double[])pts[pts.Count - 1].Clone();
            double target = s * total;
            int k = 1; while (k < pts.Count - 1 && cum[k] < target) k++;
            double span = cum[k] - cum[k - 1]; double f = span <= 1e-12 ? 1 : (target - cum[k - 1]) / span;
            f = Math.Max(0, Math.Min(1, f));
            double[] q = new double[GoFaModel.N];
            for (int j = 0; j < GoFaModel.N; j++) q[j] = pts[k - 1][j] + (pts[k][j] - pts[k - 1][j]) * f;
            return q;
        }
    }

    /// <summary>All workcell positions in one place (world coordinates, metres) so Unity and tests share them.</summary>
    public static class CellLayout
    {
        public const double RobotBaseY = 0.02;           // robot sits on a 20 mm steel plate
        public const double TcpOffset = 0.101 + 0.140;   // J6 pivot -> flange face -> gripper TCP
        public const double CubeSize = 0.06;

        public const double BeltX = 0.62, BeltTopY = 0.55, BeltZStart = 2.95, BeltZEnd = 0.26, BeltWidth = 0.36;
        public const double PickZ = 0.40;
        public static Vec3 PickCenter { get { return new Vec3(BeltX, BeltTopY + CubeSize / 2, PickZ); } }

        public const double PalletX = 0.62, PalletZ = -0.40, PalletTopY = 0.47, CellSpacing = 0.10;
        public static Vec3 PlaceCenter(int cell)
        {
            int cx = cell % 3 - 1, cz = cell / 3 - 1;
            return new Vec3(PalletX + cx * CellSpacing, PalletTopY + CubeSize / 2 + 0.002, PalletZ + cz * CellSpacing);
        }
        public const double ApproachHeight = 0.16;
        // Home: arm upright, wrist bent 90 deg so the gripper points down (clear of belt and pallet).
        public static readonly double[] HomeDeg = { 0, 0, 0, 0, 90, 0 };

        /// <summary>World -> robot-local (robot base at x=z=0, y=RobotBaseY, no rotation).</summary>
        public static Vec3 ToRobot(Vec3 w) { return new Vec3(w.X, w.Y - RobotBaseY, w.Z); }
    }
}
