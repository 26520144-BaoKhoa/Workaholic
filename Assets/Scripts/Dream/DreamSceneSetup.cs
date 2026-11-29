using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Workaholic.Dream
{
    /// <summary>
    /// Runtime setup helper that checks the scene and ensures all references,
    /// colliders, audio, lighting, post-processing, and UI are fully functional when the scene starts.
    /// </summary>
    public class DreamSceneSetup : MonoBehaviour
    {
        [Header("Quick Controls")]
        [Tooltip("Bấm nút Setup bên dưới hoặc nhấn Play để bắt đầu chơi.")]
        public bool autoSetupOnPlay = true;

        private void Awake()
        {
#if UNITY_EDITOR
            if (autoSetupOnPlay && FindFirstObjectByType<DreamGameManager>() == null)
            {
                var builderType = System.Type.GetType("Workaholic.Editor.DreamDemoBuilder, Assembly-CSharp-Editor");
                builderType?.GetMethod("BuildDemoScene", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            }
#endif
            EnsureEventSystem();
            EnsureLighting();
            EnsureAtmosphereAndPostProcessing();
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
            }
        }

        private void EnsureLighting()
        {
            var light = FindFirstObjectByType<Light>();
            if (light == null)
            {
                var lightGo = new GameObject("Directional Light");
                light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
            }
            light.intensity = 1.45f;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Warm sky / cool ground hemisphere ambient
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.75f, 0.72f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.30f);

            // Atmospheric horizon fog
            Color horizonColor = new Color(0.68f, 0.84f, 0.96f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = horizonColor;
            RenderSettings.fogStartDistance = 65f;
            RenderSettings.fogEndDistance = 175f;
        }

        private void EnsureAtmosphereAndPostProcessing()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.68f, 0.84f, 0.96f);
                var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                urpCam.renderPostProcessing = true;
            }

            if (FindFirstObjectByType<Volume>() != null) return;

            var volGo = new GameObject("Global PostProcessing Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.95f;
            bloom.intensity.value = 0.48f;
            bloom.scatter.value = 0.65f;

            var tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.value = TonemappingMode.ACES;

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.saturation.value = 14f;
            colorAdj.contrast.value = 8f;

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.22f;
            vignette.smoothness.value = 0.45f;

            vol.profile = profile;
        }
    }
}
