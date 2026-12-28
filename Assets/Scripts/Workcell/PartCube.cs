using System.Collections.Generic;
using UnityEngine;

namespace GoFaCell
{
    /// <summary>A small package / cube that travels along the conveyor and is handled by the robot.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PartCube : MonoBehaviour
    {
        public enum PartState { OnBelt, Held, Placed }
        public static readonly List<PartCube> All = new List<PartCube>();

        public Rigidbody Body;
        public PartState State = PartState.OnBelt;
        public float Size = 0.06f;

        void Awake() { Body = GetComponent<Rigidbody>(); }
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        /// <summary>Attach to the gripper TCP: frozen relative to the tool.</summary>
        public void AttachTo(Transform tool)
        {
            State = PartState.Held;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            transform.SetParent(tool, true);
        }

        /// <summary>Detach from the gripper and hand back to physics (it settles on the pallet).</summary>
        public void Release()
        {
            transform.SetParent(null, true);
            Body.isKinematic = false;
            Body.constraints = RigidbodyConstraints.None;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            State = PartState.Placed;
        }

        public static void DestroyAll()
        {
            for (int i = All.Count - 1; i >= 0; i--) if (All[i] != null) Destroy(All[i].gameObject);
            All.Clear();
        }
    }
}
