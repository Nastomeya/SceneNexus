using System;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace JCTool.SceneNexus
{
    /// <summary>
    /// Automatically tracks scene open events across the entire editor session.
    /// Uses [InitializeOnLoad] to hook into EditorSceneManager.sceneOpened
    /// regardless of how the scene was opened (menu, project window, script, etc).
    /// </summary>
    public static class SceneNexusTracker
    {
        /// <summary>Raised after a scene open has been recorded to the JSON data.</summary>
        public static event Action OnSceneTracked;

        [UnityEditor.InitializeOnLoadMethod]
        private static void Init()
        {
            EditorSceneManager.sceneOpened -= HandleSceneOpened;
#pragma warning disable UDR0001 // False positive: RuntimeInitializeOnLoadMethod is not applicable to Editor-only assemblies
            EditorSceneManager.sceneOpened += HandleSceneOpened;
#pragma warning restore UDR0001
        }

        private static void HandleSceneOpened(Scene scene, OpenSceneMode mode)
        {
            // Ignore untitled / unsaved scenes
            if (string.IsNullOrEmpty(scene.path)) return;

            var data = SceneNexusData.Load();
            data.RecordSceneOpen(scene.path);
            data.Save();

            OnSceneTracked?.Invoke();
        }
    }
}
