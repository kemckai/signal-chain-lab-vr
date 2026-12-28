using UnityEngine;

namespace SignalChainLabVR
{
    public static class MaterialUtil
    {
        static Shader cached;

        public static Shader LitShader()
        {
            if (cached != null) return cached;
            cached = Shader.Find("Standard");
            if (cached == null) cached = Shader.Find("Universal Render Pipeline/Lit");
            if (cached == null) cached = Shader.Find("Diffuse");
            if (cached == null) cached = Shader.Find("Unlit/Color");
            return cached;
        }

        public static Material ColorMat(Color color, float metallic = 0.1f, float smoothness = 0.35f)
        {
            var mat = new Material(LitShader());
            if (mat.HasProperty("_Color")) mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        public static Material Emissive(Color color, float intensity = 2.2f)
        {
            var mat = ColorMat(color, 0f, 0.6f);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * intensity);
            }
            return mat;
        }

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null && mat != null) renderer.sharedMaterial = mat;
            return go;
        }
    }
}
