using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Orbit camera. Right mouse drag = orbit, mouse wheel = zoom, keys 1-4 = preset views
    /// (1 whole cell, 2 front, 3 robot close-up, 4 operator console).
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        public Camera cam;
        public Vector3 target = new Vector3(0.25f, 0.85f, 0.55f);
        public float yaw = 28f, pitch = 22f, distance = 7.6f;

        Vector3 goalTarget; float goalYaw, goalPitch, goalDist;

        struct View { public Vector3 t; public float yaw, pitch, dist; public View(Vector3 t, float y, float p, float d) { this.t = t; yaw = y; pitch = p; dist = d; } }
        View[] presets;

        void Start()
        {
            presets = new[]
            {
                new View(new Vector3(0.25f, 0.85f, 0.55f), 28f, 22f, 7.6f),
                new View(new Vector3(0.2f, 1.0f, 0f), 0f, 12f, 6.0f),
                new View(new Vector3(0.45f, 0.9f, 0.1f), 55f, 18f, 3.4f),
                new View(new Vector3(1.15f, 1.0f, -1.95f), -10f, 14f, 2.8f)
            };
            ApplyPreset(0, true);
        }

        void ApplyPreset(int i, bool instant)
        {
            View v = presets[i];
            goalTarget = v.t; goalYaw = v.yaw; goalPitch = v.pitch; goalDist = v.dist;
            if (instant) { target = goalTarget; yaw = goalYaw; pitch = goalPitch; distance = goalDist; Place(); }
        }

        void Update()
        {
            if (InputUtil.Pressed(Hotkey.Cam1)) ApplyPreset(0, false);
            if (InputUtil.Pressed(Hotkey.Cam2)) ApplyPreset(1, false);
            if (InputUtil.Pressed(Hotkey.Cam3)) ApplyPreset(2, false);
            if (InputUtil.Pressed(Hotkey.Cam4)) ApplyPreset(3, false);

            if (InputUtil.MouseButtonHeld(1))
            {
                Vector2 d = InputUtil.MouseDelta;
                goalYaw += d.x * 0.25f;
                goalPitch = Mathf.Clamp(goalPitch - d.y * 0.25f, 3f, 80f);
            }
            float s = InputUtil.Scroll;
            if (Mathf.Abs(s) > 0.001f) goalDist = Mathf.Clamp(goalDist * (1f - s * 0.08f), 1.2f, 14f);

            float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
            target = Vector3.Lerp(target, goalTarget, k);
            yaw = Mathf.Lerp(yaw, goalYaw, k);
            pitch = Mathf.Lerp(pitch, goalPitch, k);
            distance = Mathf.Lerp(distance, goalDist, k);
            Place();
        }

        void Place()
        {
            if (cam == null) return;
            float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), -Mathf.Cos(y) * Mathf.Cos(p)) * distance;
            cam.transform.position = target + offset;
            cam.transform.LookAt(target);
        }
    }
}
