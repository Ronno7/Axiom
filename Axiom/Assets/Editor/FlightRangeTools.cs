using UnityEditor;
using UnityEditor.SceneManagement;

namespace GeometricFlight.Editor
{
    /// <summary>Plays the dev flight range (the real Opening, straight into the mastery test)
    /// without leaving the scene that's open. The range starts this one play only.</summary>
    [InitializeOnLoad]
    public static class FlightRangeTools
    {
        private const string RangePath = "Assets/Scenes/Dev/FlightRange.unity";

        static FlightRangeTools()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.EnteredEditMode) Release();
            };
            if (!EditorApplication.isPlayingOrWillChangePlaymode) Release();
        }

        [MenuItem("Tools/Axiom/Fly the Flight Range")]
        public static void Fly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var range = AssetDatabase.LoadAssetAtPath<SceneAsset>(RangePath);
            if (range == null) return;
            EditorSceneManager.playModeStartScene = range;
            EditorApplication.isPlaying = true;
        }

        private static void Release()
        {
            SceneAsset start = EditorSceneManager.playModeStartScene;
            if (start != null && AssetDatabase.GetAssetPath(start) == RangePath) EditorSceneManager.playModeStartScene = null;
        }
    }
}
