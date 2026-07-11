using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JCTool.SceneNexus
{
    /// <summary>
    /// Automatically tracks scene open events across the entire editor session.
    /// Uses [InitializeOnLoadMethod] to hook into EditorSceneManager.sceneOpened
    /// regardless of how the scene was opened (menu, project window, script, etc).
    /// </summary>
    public static class SceneNexusTracker
    {
        /// <summary>Raised after a scene open has been recorded to the JSON data.</summary>
        public static event Action OnSceneTracked;

        private const int ThumbnailWidth = 160;
        private const int ThumbnailHeight = 90;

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

            // Capture a thumbnail after the scene has rendered
            string pathCopy = scene.path;
#pragma warning disable UDR0005 // False positive: delayCall is self-clearing
            EditorApplication.delayCall += () =>
            {
                EditorApplication.delayCall += () => CaptureSceneThumbnail(pathCopy);
            };
#pragma warning restore UDR0005

            OnSceneTracked?.Invoke();
        }

        private static void CaptureSceneThumbnail(string scenePath)
        {
            try
            {
                Camera cam = Camera.main;
                if (cam == null)
                {
#if UNITY_2023_1_OR_NEWER
                    cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
#else
                    cam = UnityEngine.Object.FindObjectOfType<Camera>();
#endif
                }

                if (cam == null)
                {
                    var sceneView = SceneView.lastActiveSceneView;
                    if (sceneView != null)
                        cam = sceneView.camera;
                }

                if (cam == null) return;

                var rt = RenderTexture.GetTemporary(ThumbnailWidth, ThumbnailHeight, 24);
                var prevTarget = cam.targetTexture;

                cam.targetTexture = rt;
                cam.Render();

                var prevActive = RenderTexture.active;
                RenderTexture.active = rt;

                var tex = new Texture2D(ThumbnailWidth, ThumbnailHeight, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, ThumbnailWidth, ThumbnailHeight), 0, 0);
                tex.Apply();

                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                RenderTexture.ReleaseTemporary(rt);

                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);

                string thumbDir = SceneNexusData.ThumbnailDirectory;
                if (!Directory.Exists(thumbDir))
                    Directory.CreateDirectory(thumbDir);

                string thumbPath = SceneNexusData.GetThumbnailPath(scenePath);
                File.WriteAllBytes(thumbPath, png);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SceneNexus] Failed to capture thumbnail: {e.Message}");
            }
        }
    }
}
