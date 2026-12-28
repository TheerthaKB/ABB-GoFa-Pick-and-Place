using System;
using UnityEngine;

namespace GoFaCell
{
    /// <summary>
    /// Loads the baked ABB GoFa link meshes from Resources/GoFaMeshes/LINK0x.bytes.
    /// The .bytes files are the original ABB CAD OBJ geometry (units converted mm -> m, CAD Z-up -> Unity Y-up,
    /// vertices expressed relative to each link's joint pivot, original CAD normals kept).
    /// Format: 'GOFA', int vertexCount, int indexCount, float3[] positions, float3[] normals, int[] indices.
    /// </summary>
    public static class GoFaMeshLoader
    {
        public static Mesh Load(string linkName)
        {
            TextAsset asset = Resources.Load<TextAsset>("GoFaMeshes/" + linkName);
            if (asset == null) { Debug.LogError("[GoFa] Missing mesh resource GoFaMeshes/" + linkName); return null; }
            byte[] b = asset.bytes;
            if (b.Length < 12 || b[0] != (byte)'G' || b[1] != (byte)'O' || b[2] != (byte)'F' || b[3] != (byte)'A')
            { Debug.LogError("[GoFa] Bad mesh header in " + linkName); return null; }
            int nv = BitConverter.ToInt32(b, 4);
            int ni = BitConverter.ToInt32(b, 8);
            float[] pf = new float[nv * 3];
            float[] nf = new float[nv * 3];
            int[] idx = new int[ni];
            Buffer.BlockCopy(b, 12, pf, 0, nv * 12);
            Buffer.BlockCopy(b, 12 + nv * 12, nf, 0, nv * 12);
            Buffer.BlockCopy(b, 12 + nv * 24, idx, 0, ni * 4);
            Vector3[] v = new Vector3[nv];
            Vector3[] n = new Vector3[nv];
            for (int i = 0; i < nv; i++)
            {
                v[i] = new Vector3(pf[i * 3], pf[i * 3 + 1], pf[i * 3 + 2]);
                n[i] = new Vector3(nf[i * 3], nf[i * 3 + 1], nf[i * 3 + 2]);
            }
            Mesh m = new Mesh();
            m.name = linkName;
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = v;
            m.normals = n;
            m.SetIndices(idx, MeshTopology.Triangles, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Per-link colours taken from the OBJ's MTL files (links.txt).</summary>
        public static Color LinkColor(string linkName, Color fallback)
        {
            TextAsset t = Resources.Load<TextAsset>("GoFaMeshes/links");
            if (t == null) return fallback;
            foreach (string line in t.text.Split('\n'))
            {
                string[] p = line.Trim().Split(' ');
                if (p.Length >= 4 && p[0] == linkName)
                {
                    float r, g, bl;
                    if (float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r) &&
                        float.TryParse(p[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out g) &&
                        float.TryParse(p[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out bl))
                        return new Color(r, g, bl);
                }
            }
            return fallback;
        }
    }
}
