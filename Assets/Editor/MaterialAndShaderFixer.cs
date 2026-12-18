#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Workaholic.Editor
{
    [InitializeOnLoad]
    public static class MaterialAndShaderFixer
    {
        static MaterialAndShaderFixer()
        {
            EditorApplication.delayCall += FixBrokenMaterialsOnce;
        }

        private static void FixBrokenMaterialsOnce()
        {
            if (SessionState.GetBool("WORKAHOLIC_MATERIALS_FIXED", false)) return;
            SessionState.SetBool("WORKAHOLIC_MATERIALS_FIXED", true);
            FixAllMaterials(silent: true);
        }

        [MenuItem("Workaholic/Fix All Broken Shaders & Materials")]
        public static void FixAllMaterialsMenu()
        {
            FixAllMaterials(silent: false);
        }

        public static void FixAllMaterials(bool silent = false)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader urpParticleUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader cwLit = Shader.Find("Curved World/Curved World Lit");
            Shader cwUnlit = Shader.Find("Curved World/Curved World Unlit");
            Shader tmpDf = Shader.Find("TextMeshPro/Distance Field");

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
            int fixedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                bool changed = false;
                string shaderName = mat.shader != null ? mat.shader.name : string.Empty;

                bool isErrorOrMissing =
                    mat.shader == null ||
                    shaderName.Contains("InternalErrorShader") ||
                    shaderName.Contains("FallbackError");

                bool isLegacyBuiltIn =
                    shaderName == "Standard" ||
                    shaderName == "Unlit/Texture" ||
                    shaderName == "Unlit/Color" ||
                    shaderName == "Unlit/Transparent" ||
                    shaderName.StartsWith("Particles/") ||
                    shaderName.StartsWith("Mobile/Particles/") ||
                    shaderName.StartsWith("Legacy Shaders/");

                if (isErrorOrMissing || isLegacyBuiltIn)
                {
                    Texture preservedTex = GetAnyTexture(mat);
                    Color preservedColor = GetAnyColor(mat);

                    string lowerPath = path.ToLowerInvariant();
                    if (lowerPath.Contains("sdf") || lowerPath.Contains("font") || lowerPath.Contains("liberationsans") || lowerPath.Contains("kanit"))
                    {
                        if (tmpDf != null) { mat.shader = tmpDf; changed = true; }
                    }
                    else if ((shaderName.Contains("Particles") || lowerPath.Contains("particle") || lowerPath.Contains("vfx") || lowerPath.Contains("fx")) && urpParticleUnlit != null)
                    {
                        mat.shader = urpParticleUnlit;
                        ApplyTextureAndColor(mat, preservedTex, preservedColor);
                        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        changed = true;
                    }
                    else if (lowerPath.Contains("unlit") || shaderName.Contains("Unlit"))
                    {
                        Shader target = mat.HasProperty("_Texture") && cwUnlit != null ? cwUnlit : urpUnlit;
                        if (target != null)
                        {
                            mat.shader = target;
                            ApplyTextureAndColor(mat, preservedTex, preservedColor);
                            changed = true;
                        }
                    }
                    else
                    {
                        Shader target = mat.HasProperty("_Texture") && cwLit != null ? cwLit : urpLit;
                        if (target != null)
                        {
                            mat.shader = target;
                            ApplyTextureAndColor(mat, preservedTex, preservedColor);
                            changed = true;
                        }
                    }
                }
                else if (shaderName == "Universal Render Pipeline/Lit" || shaderName == "Universal Render Pipeline/Unlit")
                {
                    if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null)
                    {
                        Texture tex = GetAnyTexture(mat);
                        if (tex != null)
                        {
                            mat.SetTexture("_BaseMap", tex);
                            changed = true;
                        }
                    }
                    if (mat.HasProperty("_BaseColor"))
                    {
                        Color c = mat.GetColor("_BaseColor");
                        if (c.r + c.g + c.b + c.a < 0.001f)
                        {
                            mat.SetColor("_BaseColor", Color.white);
                            changed = true;
                        }
                    }
                }
                else if (shaderName == "Curved World/Curved World Lit" || shaderName == "Curved World/Curved World Unlit")
                {
                    if (mat.HasProperty("_Texture") && mat.GetTexture("_Texture") == null && mat.HasProperty("_MainTex"))
                    {
                        Texture tex = mat.GetTexture("_MainTex");
                        if (tex != null)
                        {
                            mat.SetTexture("_Texture", tex);
                            changed = true;
                        }
                    }
                }

                if (changed)
                {
                    EditorUtility.SetDirty(mat);
                    fixedCount++;
                }
            }

            if (fixedCount > 0)
            {
                AssetDatabase.SaveAssets();
            }

            if (!silent || fixedCount > 0)
            {
                Debug.Log($"[MaterialAndShaderFixer] Fixed {fixedCount} material(s) for URP rendering.");
            }
        }

        private static Texture GetAnyTexture(Material mat)
        {
            string[] props = { "_BaseMap", "_MainTex", "_Texture" };
            foreach (string p in props)
            {
                if (mat.HasProperty(p))
                {
                    Texture t = mat.GetTexture(p);
                    if (t != null) return t;
                }
            }
            return null;
        }

        private static Color GetAnyColor(Material mat)
        {
            string[] props = { "_BaseColor", "_Color", "_Tint_Color" };
            foreach (string p in props)
            {
                if (mat.HasProperty(p))
                {
                    Color c = mat.GetColor(p);
                    if (c.r + c.g + c.b + c.a > 0.001f) return c;
                }
            }
            return Color.white;
        }

        private static void ApplyTextureAndColor(Material mat, Texture tex, Color col)
        {
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_Texture")) mat.SetTexture("_Texture", tex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
        }
    }
}
#endif
