#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Workaholic.Dream;

namespace Workaholic.Editor
{
    [CustomEditor(typeof(DreamSceneSetup))]
    public class DreamSceneSetupEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.Space(15);
            GUI.backgroundColor = new Color(0.2f, 0.85f, 0.3f);
            if (GUILayout.Button("⚡ SETUP ENDLESS SUBWAY DEMO SCENE (1-CLICK)", GUILayout.Height(45)))
            {
                DreamDemoBuilder.BuildDemoScene();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox(
                "Bạn có thể:\n" +
                "1. Bấm nút màu xanh [SETUP ENDLESS SUBWAY DEMO SCENE] ở trên.\n" +
                "2. Hoặc trên thanh menu trên cùng của Unity: Workaholic -> Setup Endless Subway Demo Scene.\n" +
                "3. Hoặc chỉ cần bấm nút Play (▶) ở giữa trên cùng để bắt đầu chơi!",
                MessageType.Info
            );
        }
    }
}
#endif
