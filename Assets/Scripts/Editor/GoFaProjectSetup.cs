#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GoFaCell.EditorTools
{
    /// <summary>
    /// Opens Assets/Scenes/Main.unity the first time the project loads, sets Linear colour space, and offers
    /// a menu item to regenerate the scene if it is ever damaged.
    /// </summary>
    [InitializeOnLoad]
    public static class GoFaProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        static GoFaProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
                if (!SessionState.GetBool("GoFaOpened", false))
                {
                    SessionState.SetBool("GoFaOpened", true);
                    if (System.IO.File.Exists(ScenePath) && string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path))
                        EditorSceneManager.OpenScene(ScenePath);
                }
            };
        }

        [MenuItem("Tools/GoFa Cell/Rebuild Main Scene")]
        public static void RebuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("WorkcellBootstrap");
            go.AddComponent<WorkcellBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[GoFa] Main scene rebuilt at " + ScenePath);
        }
    }
}
#endif
