using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Screen-space operator panel (IMGUI): live status, START/STOP/RESET/HOME buttons (same functions as the
    /// physical console buttons) and a joint jog panel for independent control of all six axes.
    /// Hotkeys: F5 START, F6 STOP, F7 RESET, F8 HOME, J jog panel, H hide HUD, 1-4 camera views.
    /// </summary>
    public class HudOverlay : MonoBehaviour
    {
        public PickPlaceController controller;
        public WorkcellStatus status;
        public RobotJointController robot;

        public static bool PointerOverHud;
        bool showHud = true, showJog;
        Rect panel = new Rect(10, 10, 320, 0);
        Rect jogPanel = new Rect(10, 0, 320, 250);
        GUIStyle title, label, big;

        float Scale { get { return Mathf.Max(1f, Screen.height / 900f); } }

        void Update()
        {
            if (InputUtil.Pressed(Hotkey.Start)) controller.PressStart();
            if (InputUtil.Pressed(Hotkey.Stop)) controller.PressStop();
            if (InputUtil.Pressed(Hotkey.Reset)) controller.PressReset();
            if (InputUtil.Pressed(Hotkey.Home)) controller.PressHome();
            if (InputUtil.Pressed(Hotkey.ToggleJog)) showJog = !showJog;
            if (InputUtil.Pressed(Hotkey.ToggleHud)) showHud = !showHud;

            Vector2 m = InputUtil.MousePosition;
            Vector2 g = new Vector2(m.x / Scale, (Screen.height - m.y) / Scale);
            PointerOverHud = showHud && (panel.Contains(g) || (showJog && jogPanel.Contains(g)));
        }

        void OnGUI()
        {
            if (!showHud) { PointerOverHud = false; return; }
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
                label = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                big = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            }
            float s = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

            panel.height = 292;
            GUI.Box(panel, GUIContent.none);
            GUILayout.BeginArea(new Rect(panel.x + 10, panel.y + 6, panel.width - 20, panel.height - 12));
            GUILayout.Label("ABB GoFa CRB 15000 - Pick & Place Cell", title);
            Color old = GUI.contentColor;
            GUI.contentColor = status.SystemColor;
            GUILayout.Label(status.SystemText, big);
            GUI.contentColor = old;
            GUILayout.Label("State:     " + status.Operation, label);
            GUILayout.Label("Conveyor:  " + status.Conveyor, label);
            GUILayout.Label("Robot:     " + status.Robot, label);
            GUILayout.Label("Placed:    " + status.PlacedCount, label);
            if (!string.IsNullOrEmpty(status.LastMessage)) { GUI.contentColor = new Color(1f, 0.6f, 0.4f); GUILayout.Label(status.LastMessage, label); GUI.contentColor = old; }
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("START (F5)", GUILayout.Height(34))) controller.PressStart();
            if (GUILayout.Button("STOP (F6)", GUILayout.Height(34))) controller.PressStop();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("RESET (F7)", GUILayout.Height(34))) controller.PressReset();
            if (GUILayout.Button("HOME (F8)", GUILayout.Height(34))) controller.PressHome();
            GUILayout.EndHorizontal();
            showJog = GUILayout.Toggle(showJog, "Joint jog panel (J)   |   H: hide HUD", label);
            GUILayout.Label("Camera: right-drag orbit, wheel zoom, keys 1-4 views", label);
            GUILayout.EndArea();

            if (showJog)
            {
                jogPanel.y = panel.yMax + 8;
                GUI.Box(jogPanel, GUIContent.none);
                GUILayout.BeginArea(new Rect(jogPanel.x + 10, jogPanel.y + 6, jogPanel.width - 20, jogPanel.height - 12));
                bool allowed = !controller.IsBusy && !robot.IsMoving && robot.SafetyFactor >= 1f;   // no jogging past a safety response
                GUILayout.Label(allowed ? "Joint jog (independent axis control)" : "Jog disabled while a cycle/home move is active (press HOME or RESET)", title);
                GUI.enabled = allowed;
                for (int j = 0; j < 6; j++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("J" + (j + 1), label, GUILayout.Width(26));
                    float v = robot.GetAngleDeg(j);
                    float nv = GUILayout.HorizontalSlider(v, RobotJointController.MinDeg(j), RobotJointController.MaxDeg(j));
                    if (Mathf.Abs(nv - v) > 0.001f) robot.SetAngleDeg(j, nv);
                    GUILayout.Label(nv.ToString("F1") + "\u00B0", label, GUILayout.Width(56));
                    GUILayout.EndHorizontal();
                }
                GUI.enabled = true;
                GUILayout.EndArea();
            }
        }
    }
}
