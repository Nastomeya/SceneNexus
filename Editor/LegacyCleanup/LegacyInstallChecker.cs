using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace JCTool.SceneNexus.LegacyCleanup
{
    /// <summary>
    /// Detects the old (pre-UPM, v1.0.x) Scene Nexus installation inside
    /// <c>Assets/JCTool/SceneNexus</c> and offers to remove it, either by moving it to a
    /// backup folder outside <c>Assets/</c> or by deleting it permanently.
    /// <para>
    /// This class lives in its own assembly with NO references to other Scene Nexus assemblies.
    /// The old Assets/ copy shares assembly names or types with the UPM package, which causes
    /// duplicate-assembly compile errors; keeping this isolated lets it still compile and run.
    /// </para>
    /// </summary>
    [InitializeOnLoad]
    internal static class LegacyInstallChecker
    {
        private const string LOG_PREFIX = "[SceneNexus]";
        private const string DIALOG_TITLE = "Scene Nexus - Old Version Detected";

        // Old installation path (v1.0.x).
        // Only the SceneNexus folder is moved/deleted; the parent Assets/JCTool folder is only removed if left completely empty.
        private const string LEGACY_ROOT = "Assets/JCTool/SceneNexus";

        // Backup folder, relative to the project root (outside Assets/ so Unity will not import it).
        private const string BACKUP_ROOT = "SceneNexus_LegacyBackup";

        private const string DEFAULT_PACKAGE_NAME = "com.jctool.scenenexus";

        private const string SESSION_SNOOZE_KEY = "JCTool.SceneNexus.LegacyCheck.Snoozed";
        private const string DONT_ASK_KEY_PREFIX = "JCTool.SceneNexus.LegacyCheck.DontAskAgain.";

        private const string MENU_PATH = "Tools/JCTool/Scene Nexus/Check for Old Version in Assets";

        static LegacyInstallChecker()
        {
            if (Application.isBatchMode)
                return;

            // Delay until the editor has finished loading.
            EditorApplication.delayCall += () => RunCheck(manual: false);
        }

        [MenuItem(MENU_PATH, priority = 100)]
        private static void RunCheckFromMenu()
        {
            RunCheck(manual: true);
        }

        #region Detection

        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);

        private static string FullLegacyPath => Path.Combine(ProjectRoot, LEGACY_ROOT);

        /// <summary>Per-project key so "Don't Ask Again" does not leak into other projects.</summary>
        private static string DontAskAgainKey => DONT_ASK_KEY_PREFIX + PlayerSettings.productGUID;

        private static bool LegacyInstallExists()
        {
            string fullPath = FullLegacyPath;
            if (!Directory.Exists(fullPath))
                return false;

            // Require actual files (ignore leftover .meta or hidden OS files) so empty folders do not trigger the popup.
            return Directory.EnumerateFiles(fullPath, "*", SearchOption.AllDirectories)
                .Any(file => !file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)
                          && !Path.GetFileName(file).StartsWith("."));
        }

        #endregion

        #region Dialog flow

        private static void RunCheck(bool manual)
        {
            if (!LegacyInstallExists())
            {
                if (manual)
                {
                    EditorUtility.DisplayDialog(
                        "Scene Nexus",
                        $"No old version was found in '{LEGACY_ROOT}'.\n\nYour project is clean.",
                        "OK");
                }
                return;
            }

            if (!manual && (SessionState.GetBool(SESSION_SNOOZE_KEY, false) || EditorPrefs.GetBool(DontAskAgainKey, false)))
                return;

            int choice = EditorUtility.DisplayDialogComplex(
                DIALOG_TITLE,
                "An older version of Scene Nexus was found in your Assets folder:\n\n" +
                $"    {LEGACY_ROOT}\n\n" +
                "Scene Nexus is now installed through the Package Manager (UPM). " +
                "Keeping the old folder will cause duplicate class / assembly errors.\n\n" +
                "Would you like to remove the old version now?",
                "Remove Old Version", // 0
                "Remind Me Later",    // 1
                "Don't Ask Again"     // 2
            );

            switch (choice)
            {
                case 0:
                    AskHowToRemove();
                    break;
                case 1:
                    SessionState.SetBool(SESSION_SNOOZE_KEY, true);
                    break;
                case 2:
                    EditorPrefs.SetBool(DontAskAgainKey, true);
                    Debug.Log($"{LOG_PREFIX} Old version reminder disabled for this project. " +
                              $"You can still run the check manually via '{MENU_PATH}'.");
                    break;
            }
        }

        private static void AskHowToRemove()
        {
            int choice = EditorUtility.DisplayDialogComplex(
                "Remove Old Version",
                $"How would you like to remove '{LEGACY_ROOT}'?\n\n" +
                "BACK UP & REMOVE (recommended)\n" +
                "Moves the folder outside of Assets/ into:\n" +
                $"    <Project>/{BACKUP_ROOT}/<timestamp>/\n" +
                "Unity will no longer import it, but you can still recover any files you need later.\n\n" +
                "DELETE PERMANENTLY\n" +
                "Deletes the folder from disk. This CANNOT be undone.\n\n" +
                "Note: if you created or modified your own scenes, prefabs or materials inside that folder, " +
                "please make sure you keep a copy of them before deleting.",
                "Back Up & Remove",   // 0
                "Cancel",             // 1
                "Delete Permanently"  // 2
            );

            switch (choice)
            {
                case 0:
                    if (TryBackupAndRemove(out string backupPath))
                        OnRemoved(backupPath);
                    break;
                case 1:
                    SessionState.SetBool(SESSION_SNOOZE_KEY, true);
                    break;
                case 2:
                    bool confirmed = EditorUtility.DisplayDialog(
                        "Delete Permanently?",
                        $"'{LEGACY_ROOT}' and everything inside it will be permanently deleted.\n\n" +
                        "This action CANNOT be undone.\n\nAre you sure?",
                        "Delete",
                        "Cancel");

                    if (!confirmed)
                    {
                        SessionState.SetBool(SESSION_SNOOZE_KEY, true);
                        break;
                    }

                    if (TryDeletePermanently())
                        OnRemoved(null);
                    break;
            }
        }

        private static void OnRemoved(string backupPath)
        {
            AssetDatabase.Refresh();

            SessionState.SetBool(SESSION_SNOOZE_KEY, false);
            EditorPrefs.DeleteKey(DontAskAgainKey);

            ShowCleanupCompleteDialog(backupPath);
        }

        private static void ShowCleanupCompleteDialog(string backupPath)
        {
            string backupInfo = string.IsNullOrEmpty(backupPath)
                ? string.Empty
                : $"\n\nA backup was saved to:\n    {backupPath}";

            bool open = EditorUtility.DisplayDialog(
                "Cleanup Complete",
                "The old version of Scene Nexus has been successfully removed from your Assets folder." + backupInfo +
                "\n\nScene Nexus is now running cleanly via the Package Manager.",
                "Open Scene Nexus",
                "Close");

            if (open)
            {
                EditorApplication.ExecuteMenuItem("Tools/JCTool/Scene Nexus");
            }
        }

        #endregion

        #region File operations

        private static bool TryBackupAndRemove(out string backupPath)
        {
            backupPath = null;

            try
            {
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupDir = Path.Combine(ProjectRoot, BACKUP_ROOT, stamp);
                Directory.CreateDirectory(backupDir);

                string source = FullLegacyPath;
                string destination = Path.Combine(backupDir, "SceneNexus");

                // Same volume as the project, so this is a fast rename rather than a copy.
                Directory.Move(source, destination);

                // Keep the .meta alongside so GUIDs are preserved if the user restores it.
                string sourceMeta = source + ".meta";
                if (File.Exists(sourceMeta))
                    File.Move(sourceMeta, destination + ".meta");

                CleanupEmptyParentFolder(source);

                backupPath = destination;
                Debug.Log($"{LOG_PREFIX} Old version moved from '{LEGACY_ROOT}' to backup: {destination}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"{LOG_PREFIX} Failed to back up the old version: {e}");
                EditorUtility.DisplayDialog(
                    "Backup Failed",
                    $"Could not move '{LEGACY_ROOT}' to the backup folder.\n\n{e.Message}\n\n" +
                    "Please close any programs that may be using those files and try again, " +
                    $"or remove the folder manually. You can re-run this check from:\n{MENU_PATH}",
                    "OK");
                return false;
            }
        }

        private static bool TryDeletePermanently()
        {
            try
            {
                string source = FullLegacyPath;
                FileUtil.DeleteFileOrDirectory(LEGACY_ROOT);
                FileUtil.DeleteFileOrDirectory(LEGACY_ROOT + ".meta");

                CleanupEmptyParentFolder(source);

                Debug.Log($"{LOG_PREFIX} Old version deleted from '{LEGACY_ROOT}'.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"{LOG_PREFIX} Failed to delete the old version: {e}");
                EditorUtility.DisplayDialog(
                    "Delete Failed",
                    $"Could not delete '{LEGACY_ROOT}'.\n\n{e.Message}\n\nPlease remove the folder manually.",
                    "OK");
                return false;
            }
        }

        private static void CleanupEmptyParentFolder(string childPath)
        {
            try
            {
                string parentDir = Path.GetDirectoryName(childPath);
                if (Directory.Exists(parentDir) && !Directory.EnumerateFileSystemEntries(parentDir).Any())
                {
                    FileUtil.DeleteFileOrDirectory(parentDir);
                    string parentMeta = parentDir + ".meta";
                    if (File.Exists(parentMeta))
                        FileUtil.DeleteFileOrDirectory(parentMeta);
                }
            }
            catch
            {
                // Non-critical; ignore if the directory is locked or non-empty
            }
        }

        #endregion

        /// <summary>
        /// Returns the name of the package this script was shipped in,
        /// so the Package Manager can locate it if needed.
        /// </summary>
        private static string ResolvePackageName()
        {
            try
            {
                PackageInfo info = PackageInfo.FindForAssembly(typeof(LegacyInstallChecker).Assembly);
                if (info != null && !string.IsNullOrEmpty(info.name))
                    return info.name;
            }
            catch
            {
                // Fall through to default.
            }

            return DEFAULT_PACKAGE_NAME;
        }
    }
}
