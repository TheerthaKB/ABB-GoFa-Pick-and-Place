using System.Collections.Generic;
using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Surface-velocity conveyor: parts resting on the belt are carried along the belt direction while the belt
    /// runs and held still when it is paused. The belt texture scrolls and the rollers rotate.
    /// </summary>
    public class ConveyorController : MonoBehaviour
    {
        public Vector3 direction = new Vector3(0, 0, -1);   // towards the robot
        public float speed = 0.25f;                          // m/s
        public Renderer beltRenderer;
        public Transform[] rollers;
        public float textureTilesPerMetre = 3.3f;

        public bool Running { get; private set; }
        readonly List<Rigidbody> riders = new List<Rigidbody>();
        Material beltMat;
        float scroll;

        void Start() { if (beltRenderer != null) beltMat = beltRenderer.material; }

        public void SetRunning(bool run) { Running = run; }
        public void Register(Rigidbody rb) { if (rb != null && !riders.Contains(rb)) riders.Add(rb); }
        public void Unregister(Rigidbody rb) { riders.Remove(rb); }
        public void ClearRiders() { riders.Clear(); }

        void FixedUpdate()
        {
            Vector3 dir = direction.normalized;
            for (int i = riders.Count - 1; i >= 0; i--)
            {
                Rigidbody rb = riders[i];
                if (rb == null) { riders.RemoveAt(i); continue; }
                if (rb.isKinematic) continue;
                Vector3 v = rb.linearVelocity;
                Vector3 horiz = Running ? dir * speed : Vector3.zero;
                rb.linearVelocity = new Vector3(horiz.x, v.y, horiz.z);
                rb.angularVelocity = Vector3.zero;
            }
        }

        void Update()
        {
            if (!Running) return;
            scroll += speed * Time.deltaTime * textureTilesPerMetre;
            if (beltMat != null) beltMat.mainTextureOffset = new Vector2(0f, scroll);
            if (rollers != null)
                for (int i = 0; i < rollers.Length; i++)
                    if (rollers[i] != null) rollers[i].Rotate(Vector3.right, speed / 0.045f * Mathf.Rad2Deg * Time.deltaTime, Space.Self);
        }
    }
}
