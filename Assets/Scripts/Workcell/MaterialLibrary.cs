using UnityEngine;

namespace GoFaCell
{
    /// <summary>Creates materials at runtime (Built-in "Standard" shader, with a URP fallback).</summary>
    public static class MaterialLibrary
    {
        static Shader litShader;

        static Shader LitShader()
        {
            if (litShader == null)
            {
                litShader = Shader.Find("Standard");
                if (litShader == null) litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (litShader == null) litShader = Shader.Find("Sprites/Default");
            }
            return litShader;
        }

        public static Texture2D Tex(string name) { return Resources.Load<Texture2D>("Textures/" + name); }

        static void SetColor(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        static void SetSmooth(Material m, float s)
        {
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", s);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s);
        }

        public static Material Lit(Color c, float metallic, float smoothness)
        {
            Material m = new Material(LitShader());
            SetColor(m, c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            SetSmooth(m, smoothness);
            return m;
        }

        public static Material Textured(Texture2D tex, Vector2 tiling, Color tint, float metallic, float smoothness)
        {
            Material m = Lit(tint, metallic, smoothness);
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = tiling;
            }
            return m;
        }

        public static Material Emissive(Color baseColor, Color emission)
        {
            Material m = Lit(baseColor, 0f, 0.6f);
            SetEmission(m, emission);
            return m;
        }

        public static void SetEmission(Material m, Color c)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", c);
        }

        /// <summary>Alpha-cutout material used for the wire-mesh fence panels.</summary>
        public static Material Cutout(Texture2D tex, Vector2 tiling)
        {
            Shader s = Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse");
            if (s == null) s = Shader.Find("Unlit/Transparent Cutout");
            if (s == null) s = LitShader();
            Material m = new Material(s);
            m.mainTexture = tex;
            m.mainTextureScale = tiling;
            if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.4f);
            SetColor(m, Color.white);
            return m;
        }
    }
}
