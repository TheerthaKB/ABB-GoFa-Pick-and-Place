#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GoFaCell.EditorTools
{
    /// <summary>Bakes the generated workcell into the open scene so it remains visible outside Play mode.</summary>
    public static class GoFaSceneBaker
    {
        [MenuItem("Tools/GoFa Cell/Bake Workcell Into Scene")]
        public static void BakeWorkcell()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before baking the workcell.");
                return;
            }

            var bootstrap = Object.FindObjectOfType<WorkcellBootstrap>();
            if (bootstrap == null)
            {
                Debug.LogError("WorkcellBootstrap was not found. Open Assets/Scenes/Main.unity first.");
                return;
            }

            // Build all workcell objects and runtime controllers directly into the scene.
            WorkcellBuilder.Build(bootstrap.transform);

            // Prevent Awake() from generating a second copy when Play is pressed.
            Object.DestroyImmediate(bootstrap);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("[GoFa] Workcell baked into the scene. It will remain visible outside Play mode.");
        }
    }
}
#endif
