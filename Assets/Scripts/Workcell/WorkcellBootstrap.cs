using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// The only object stored in Main.unity. On Play it builds the entire workcell (robot from the baked ABB CAD
    /// meshes, conveyor, cage, tower light, console, lighting, camera) and wires all controllers together.
    /// </summary>
    public class WorkcellBootstrap : MonoBehaviour
    {
        void Awake() { WorkcellBuilder.Build(transform); }
    }
}
