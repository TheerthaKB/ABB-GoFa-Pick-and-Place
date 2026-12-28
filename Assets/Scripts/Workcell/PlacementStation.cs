using System.Collections.Generic;
using UnityEngine;
using GoFaCell.Core;

namespace GoFaCell
{
    /// <summary>3x3 pallet at the placement station. When all nine cells are filled the pallet is swapped (cleared).</summary>
    public class PlacementStation : MonoBehaviour
    {
        readonly List<PartCube> placed = new List<PartCube>();
        public int PalletCount { get { return placed.Count; } }
        public bool IsFull { get { return placed.Count >= 9; } }

        public Vector3 NextPlaceWorld()
        {
            Vec3 p = CellLayout.PlaceCenter(placed.Count % 9);
            return new Vector3((float)p.X, (float)p.Y, (float)p.Z);
        }

        public void Register(PartCube c) { placed.Add(c); }

        public void ClearPallet()
        {
            foreach (PartCube c in placed) if (c != null) Destroy(c.gameObject);
            placed.Clear();
        }
    }
}
