using System.Collections.Generic;
using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Photo-eye style detector at the pickup position. A part is "detected" when its centre reaches the
    /// beam plane (pickZ). The part is then snapped to the exact pick pose so the robot always grasps it identically.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class PickupSensor : MonoBehaviour
    {
        public Vector3 pickPoint;                // world position of the part centre at pickup
        public float triggerTolerance = 0.005f;
        public Renderer indicator;               // small LED on the sensor posts
        public PartCube Detected { get; private set; }

        readonly HashSet<PartCube> inZone = new HashSet<PartCube>();
        Material ledMat;

        void Start()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            if (indicator != null) ledMat = indicator.material;
        }

        void OnTriggerEnter(Collider other)
        {
            PartCube c = other.GetComponentInParent<PartCube>();
            if (c != null) inZone.Add(c);
        }

        void OnTriggerExit(Collider other)
        {
            PartCube c = other.GetComponentInParent<PartCube>();
            if (c != null) inZone.Remove(c);
        }

        void FixedUpdate()
        {
            if (Detected != null && Detected.State != PartCube.PartState.OnBelt) Detected = null;
            if (Detected == null)
            {
                foreach (PartCube c in inZone)
                {
                    if (c == null || c.State != PartCube.PartState.OnBelt) continue;
                    // belt moves towards -Z; the beam is crossed when the part centre passes pickPoint.z
                    if (c.Body.position.z <= pickPoint.z + triggerTolerance)
                    {
                        c.Body.position = new Vector3(pickPoint.x, c.Body.position.y, pickPoint.z);
                        c.transform.position = c.Body.position;
                        c.Body.linearVelocity = Vector3.zero;
                        Detected = c;
                        break;
                    }
                }
            }
            if (ledMat != null)
            {
                Color col = Detected != null ? Color.red : new Color(0.1f, 0.8f, 0.2f);
                ledMat.color = col; ledMat.SetColor("_EmissionColor", col * 2f);
            }
        }

        public void Clear() { Detected = null; inZone.Clear(); }
    }
}
