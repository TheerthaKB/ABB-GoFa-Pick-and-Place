using UnityEngine;

namespace GoFaCell
{
    /// <summary>External operator console: four physical buttons (START/STOP/RESET/HOME) and a status display.</summary>
    public class OperatorConsole : MonoBehaviour
    {
        public Camera viewCamera;
        public WorkcellStatus status;
        public TextMesh display;
        public ConsoleButton startButton, stopButton, resetButton, homeButton;

        void Update()
        {
            if (viewCamera != null && InputUtil.MouseButtonDown(0) && !HudOverlay.PointerOverHud)
            {
                Ray ray = viewCamera.ScreenPointToRay(InputUtil.MousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, 60f))
                {
                    ConsoleButton b = hit.collider.GetComponentInParent<ConsoleButton>();
                    if (b != null) b.Press();
                }
            }
            if (display != null && status != null)
            {
                string c = ColorUtility.ToHtmlStringRGB(status.SystemColor);
                display.text =
                    "SYSTEM: <color=#" + c + ">" + status.SystemText + "</color>\n" +
                    "CONVEYOR: " + Trunc(status.Conveyor, 24) + "\n" +
                    "ROBOT: " + Trunc(status.Robot, 26) + "\n" +
                    "PLACED: " + status.PlacedCount + "\n" +
                    "STATE: " + Trunc(status.Operation, 28);
            }
        }

        static string Trunc(string s, int n) { return s.Length <= n ? s : s.Substring(0, n - 1) + "."; }
    }
}
