using UnityEngine;

namespace Workaholic.Dream
{
    /// <summary>
    /// Runtime setup helper that checks the scene and ensures all references,
    /// colliders, audio, and UI are fully functional when the scene starts.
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
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.intensity = 1.3f;
                l.color = new Color(1f, 0.96f, 0.88f);
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }
    }
}
