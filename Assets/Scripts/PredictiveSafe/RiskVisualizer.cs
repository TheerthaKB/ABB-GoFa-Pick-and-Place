using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell.Safety
{
    /// <summary>Scene graphics: predicted paths, worker trail, floor rings and the closest-approach link.</summary>
    public class RiskVisualizer : MonoBehaviour
    {
        public static readonly Color Green = new Color(0.15f, 0.9f, 0.35f), Yellow = new Color(1f, 0.82f, 0.1f), Red = new Color(1f, 0.2f, 0.15f);
        public static Color For(RiskLevel l) { return l == RiskLevel.High ? Red : l == RiskLevel.Medium ? Yellow : Green; }

        Material mat;
        LineRenderer human, robot, trail, humanRing, cellRing, link, endRing;
        public bool visible = true;

        void Awake()
        {
            mat = new Material(Shader.Find("Sprites/Default"));
            human = Line("HumanPrediction", 0.05f);
            robot = Line("RobotPrediction", 0.03f);
            trail = Line("HumanHistory", 0.02f);
            humanRing = Line("HumanRing", 0.035f);
            cellRing = Line("RobotZoneRing", 0.035f);
            endRing = Line("HumanPredictedEnd", 0.02f);
            link = Line("ClosestApproach", 0.015f);
        }

        LineRenderer Line(string n, float width)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = mat; l.widthMultiplier = width; l.useWorldSpace = true;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false;
            return l;
        }

        static void Paint(LineRenderer l, Color a, float endAlpha) { l.startColor = a; a.a = endAlpha; l.endColor = a; }

        static void Ring(LineRenderer l, Vector3 c, float r, Color col)
        {
            l.positionCount = 49;
            for (int i = 0; i <= 48; i++)
            {
                float a = i * Mathf.PI * 2f / 48f;
                l.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * r, 0.012f, c.z + Mathf.Sin(a) * r));
            }
            Paint(l, col, col.a);
        }

        static Vector3 V(Vec3 v) { return new Vector3((float)v.X, (float)v.Y, (float)v.Z); }

        public void Draw(HumanTracker h, Vec3[] humanPath, Vec3[][] robotPath, RiskResult r, RiskLevel level, float dt, Vector3 robotBase)
        {
            foreach (Transform c in transform) c.gameObject.SetActive(visible);
            if (!visible) return;
            Color col = For(level);

            human.positionCount = humanPath.Length;
            robot.positionCount = robotPath.Length;
            for (int i = 0; i < humanPath.Length; i++) human.SetPosition(i, V(humanPath[i]) + Vector3.up * 0.05f);
            for (int i = 0; i < robotPath.Length; i++) robot.SetPosition(i, V(robotPath[i][robotPath[i].Length - 1]));
            Paint(human, col, 0.25f);
            Paint(robot, new Color(0.2f, 0.8f, 1f), 0.4f);

            trail.positionCount = h.History.Count;
            for (int i = 0; i < h.History.Count; i++) trail.SetPosition(i, h.History[i].position + Vector3.up * 0.03f);
            Paint(trail, new Color(1f, 1f, 1f, 0.1f), 0.7f);

            Ring(humanRing, h.Position, (float)RiskModel.HumanRadius + 0.1f, col);
            Ring(endRing, V(humanPath[humanPath.Length - 1]), (float)RiskModel.HumanRadius, new Color(col.r, col.g, col.b, 0.5f));
            Ring(cellRing, robotBase, 0.6f, col);

            // line between the two closest predicted points (only when relevant)
            link.enabled = level != RiskLevel.Low;
            int k = Mathf.Clamp(Mathf.RoundToInt((float)r.MinTime / dt), 0, humanPath.Length - 1);
            Vector3 a = V(robotPath[k][r.ClosestRobotSegment]), b = V(robotPath[k][r.ClosestRobotSegment + 1]);
            Vector3 chest = V(humanPath[k]) + Vector3.up;
            Vector3 ab = b - a;
            float s = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector3.Dot(chest - a, ab) / ab.sqrMagnitude) : 0f;
            link.positionCount = 2; link.SetPosition(0, a + ab * s); link.SetPosition(1, chest);
            Paint(link, col, 1f);
        }

        void OnDestroy() { if (mat != null) Destroy(mat); }
    }
}
