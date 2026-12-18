using UnityEngine;

namespace Workaholic.Dream
{
    /// <summary>
    /// Shared URP-safe shader, material, and procedural particle VFX helpers.
    /// Ensures all runtime particles and transparent effects render cleanly in URP without pink/square artifacts.
    /// </summary>
    public static class DreamVfxHelper
    {
        private static Texture2D _softCircleTex;
        private static Texture2D _ringTex;
        private static Material _additiveParticleMat;
        private static Material _alphaParticleMat;

        public static Shader FindBestUrpParticleShader(bool additive)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (s != null) return s;

            s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s != null) return s;

            s = Shader.Find(additive ? "Mobile/Particles/Additive" : "Mobile/Particles/Alpha Blended");
            if (s != null) return s;

            return Shader.Find("Sprites/Default");
        }

        public static Material CreateUrpTransparentMaterial(Color color, bool additive = false)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend"))
            {
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            }
            if (mat.HasProperty("_DstBlend"))
            {
                mat.SetInt("_DstBlend", (int)(additive
                    ? UnityEngine.Rendering.BlendMode.One
                    : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            }
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive) mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3050;
            return mat;
        }

        public static Material GetParticleMaterial(bool additive = true)
        {
            if (additive && _additiveParticleMat != null) return _additiveParticleMat;
            if (!additive && _alphaParticleMat != null) return _alphaParticleMat;

            Shader shader = FindBestUrpParticleShader(additive);
            var mat = new Material(shader);
            Texture2D tex = GetSoftCircleTexture();

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f); // Multiply
            if (mat.HasProperty("_SrcBlend"))
            {
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            }
            if (mat.HasProperty("_DstBlend"))
            {
                mat.SetInt("_DstBlend", (int)(additive
                    ? UnityEngine.Rendering.BlendMode.One
                    : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            }
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3100;

            if (additive) _additiveParticleMat = mat;
            else _alphaParticleMat = mat;

            return mat;
        }

        public static void ConfigureParticleRenderer(ParticleSystem ps, bool additive = true, Texture2D customTex = null)
        {
            if (ps == null) return;
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            if (rend == null) return;

            if (customTex == null)
            {
                rend.sharedMaterial = GetParticleMaterial(additive);
            }
            else
            {
                var mat = new Material(GetParticleMaterial(additive));
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", customTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", customTex);
                rend.sharedMaterial = mat;
            }
        }

        public static Texture2D GetSoftCircleTexture()
        {
            if (_softCircleTex != null) return _softCircleTex;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / maxR;
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha = alpha * alpha; // Smooth radial glow falloff
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _softCircleTex = tex;
            return _softCircleTex;
        }

        public static Texture2D GetRingTexture()
        {
            if (_ringTex != null) return _ringTex;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / maxR;
                    float ring = 1f - Mathf.Abs(d - 0.78f) / 0.18f;
                    float alpha = Mathf.Clamp01(ring);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }
            tex.Apply();
            _ringTex = tex;
            return _ringTex;
        }

        public static void SpawnBurst(
            Vector3 position,
            Color startColor,
            Color endColor,
            int count = 16,
            float minSpeed = 4f,
            float maxSpeed = 10f,
            float minSize = 0.15f,
            float maxSize = 0.35f,
            float lifetime = 0.45f,
            bool additive = true,
            float gravity = 0.5f)
        {
            var go = new GameObject("DreamBurstVFX");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = lifetime;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(startColor, endColor);
            main.gravityModifier = gravity;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            ConfigureParticleRenderer(ps, additive);
            ps.Play();
            Object.Destroy(go, lifetime + 0.35f);
        }
    }
}
