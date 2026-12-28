using System;
using UnityEngine;

namespace GoFaCell
{
    /// <summary>A physical push button on the operator console (clickable with the mouse).</summary>
    public class ConsoleButton : MonoBehaviour
    {
        public string label;
        public Transform cap;
        public Renderer capRenderer;
        public Color color = Color.white;
        public Action OnPressed;

        Vector3 restPos;
        float pressTimer;

        void Start() { if (cap != null) restPos = cap.localPosition; }

        public void Press()
        {
            pressTimer = 0.18f;
            if (OnPressed != null) OnPressed();
        }

        void Update()
        {
            if (cap == null) return;
            pressTimer = Mathf.Max(0f, pressTimer - Time.deltaTime);
            cap.localPosition = restPos + new Vector3(0f, pressTimer > 0f ? -0.008f : 0f, 0f);
            if (capRenderer != null)
                MaterialLibrary.SetEmission(capRenderer.material, color * (pressTimer > 0f ? 2.5f : 0.35f));
        }
    }
}
