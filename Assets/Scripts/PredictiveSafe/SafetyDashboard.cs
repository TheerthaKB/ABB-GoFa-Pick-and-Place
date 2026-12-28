#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define GOFA_NEW_INPUT
#endif
using UnityEngine;
using GoFaCell.Core;
#if GOFA_NEW_INPUT
using UnityEngine.InputSystem;
#endif

namespace GoFaCell.Safety
{
    /// <summary>Right-hand real-time dashboard and warning banner (IMGUI). V = dashboard, T = scene graphics.</summary>
    public class SafetyDashboard : MonoBehaviour
    {
        public PredictiveSafeSystem system;

        bool show = true;
        GUIStyle head, label, value, banner;
        readonly float[] graph = new float[100];
        int next; float timer;

        void Update()
        {
            bool v, t;
#if GOFA_NEW_INPUT
            Keyboard k = Keyboard.current;
            v = k != null && k.vKey.wasPressedThisFrame; t = k != null && k.tKey.wasPressedThisFrame;
#else
            v = Input.GetKeyDown(KeyCode.V); t = Input.GetKeyDown(KeyCode.T);
#endif
            if (v) show = !show;
            if (t && system.Visuals != null) system.Visuals.visible = !system.Visuals.visible;
            timer += Time.deltaTime;
            if (timer >= 0.1f) { timer = 0f; graph[next] = (float)system.Result.Score; next = (next + 1) % graph.Length; }
        }

        static void Fill(Rect r, Color c)
        {
            Color old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Row(float x, ref float y, string name, string val, Color c)
        {
            GUI.Label(new Rect(x, y, 170, 22), name, label);
            value.normal.textColor = c;
            GUI.Label(new Rect(x + 140, y, 156, 22), val, value);
            y += 24;
        }

        void OnGUI()
        {
            if (!show || system == null || !system.Ready) return;
            if (head == null)
            {
                head = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
                head.normal.textColor = Color.white;
                label = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                label.normal.textColor = new Color(0.72f, 0.77f, 0.84f);
                value = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
                banner = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            float s = Mathf.Max(1f, Screen.height / 900f);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float sw = Screen.width / s, sh = Screen.height / s;

            RiskResult r = system.Result;
            RiskLevel level = system.Response.Level;
            Color col = RiskVisualizer.For(level), white = Color.white;

            var p = new Rect(sw - 330, 10, 320, 398);
            Fill(p, new Color(0.06f, 0.08f, 0.11f, 0.92f));
            Fill(new Rect(p.x, p.y, p.width, 5), col);
            float x = p.x + 12, y = p.y + 10;
            GUI.Label(new Rect(x, y, 300, 26), "PREDICTIVE-SAFE", head); y += 24;
            GUI.Label(new Rect(x, y, 300, 20), "Predictive human-robot risk (simulation)", label); y += 26;

            bool operatorStop = system.RobotController.Halted;
            string state = operatorStop ? "STOPPED (operator)" : level == RiskLevel.High ? "STOPPED" : level == RiskLevel.Medium ? "SLOWING" : "NORMAL";
            Fill(new Rect(x, y, 296, 30), operatorStop ? RiskVisualizer.Red : col);
            banner.normal.textColor = Color.black;
            GUI.Label(new Rect(x, y, 296, 30), "ROBOT: " + state, banner); y += 38;

            Row(x, ref y, "Worker speed", system.Human.Speed.ToString("F2") + " m/s", white);
            Row(x, ref y, "Current clearance", r.CurrentClearance.ToString("F2") + " m", white);
            Row(x, ref y, "Min. predicted clearance", r.MinClearance.ToString("F2") + " m", white);
            Row(x, ref y, "Estimated TTC", r.Ttc < 0 ? "no conflict" : r.Ttc.ToString("F1") + " s", r.Ttc < 0 ? white : RiskVisualizer.Red);
            Row(x, ref y, "Robot TCP speed", system.Robot.TcpSpeed.ToString("F2") + " m/s", white);
            Row(x, ref y, "Speed override", Mathf.RoundToInt(system.RobotController.SafetyFactor * 100f) + " %", col);
            Row(x, ref y, "Collision risk score", Mathf.RoundToInt((float)r.Score) + " / 100", col);
            Fill(new Rect(x, y, 296, 8), new Color(1f, 1f, 1f, 0.12f));
            Fill(new Rect(x, y, 2.96f * (float)r.Score, 8), col); y += 16;

            // ten-second risk history with the two thresholds
            Fill(new Rect(x, y, 296, 50), new Color(0f, 0f, 0f, 0.35f));
            for (int i = 0; i < graph.Length; i++)
            {
                float v = graph[(next + i) % graph.Length];
                Fill(new Rect(x + i * 2.96f, y + 50 - v * 0.5f, 2.4f, v * 0.5f), RiskVisualizer.For(RiskModel.Classify(v)));
            }
            Fill(new Rect(x, y + 50 - (float)RiskModel.MediumScore * 0.5f, 296, 1), new Color(1f, 0.82f, 0.1f, 0.6f));
            Fill(new Rect(x, y + 50 - (float)RiskModel.HighScore * 0.5f, 296, 1), new Color(1f, 0.2f, 0.15f, 0.6f));

            string msg = level == RiskLevel.High ? "CRITICAL: conflict predicted - robot stopped"
                       : level == RiskLevel.Medium ? "WARNING: worker approaching - speed reduced"
                       : "SAFE: no conflict predicted";
            float w = Mathf.Min(460f, sw - 40f);
            var b = new Rect((sw - w) / 2f, sh - 52, w, 40);
            Fill(b, new Color(col.r, col.g, col.b, level == RiskLevel.High ? 0.75f + 0.25f * Mathf.PingPong(Time.time * 2f, 1f) : 0.9f));
            banner.normal.textColor = Color.black;
            GUI.Label(b, msg, banner);
            GUI.Label(new Rect(12, sh - 26, 420, 22), "WASD move worker | Shift run | T paths | V dashboard", label);
            GUI.matrix = old;
        }
    }
}
