using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace JCTool.SceneNexus
{
    [Serializable]
    public class SceneNexusData
    {
        public List<string> favouritesScenes = new List<string>();
        public List<SceneHistoryEntry> history = new List<SceneHistoryEntry>();

        // ─── Persistence ───────────────────────────────────────────

        private static string DataDirectory =>
            Path.Combine(Application.dataPath, "..", "Library", "SceneNexus");

        private static string DataFilePath =>
            Path.Combine(DataDirectory, "SceneNexusData.json");

        public static SceneNexusData Load()
        {
            try
            {
                if (File.Exists(DataFilePath))
                {
                    string json = File.ReadAllText(DataFilePath);
                    var data = JsonUtility.FromJson<SceneNexusData>(json);
                    return data ?? new SceneNexusData();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SceneNexus] Failed to load data, creating new: {e.Message}");
            }
            return new SceneNexusData();
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(DataDirectory))
                    Directory.CreateDirectory(DataDirectory);

                string json = JsonUtility.ToJson(this, true);
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SceneNexus] Failed to save data: {e.Message}");
            }
        }

        // ─── History ───────────────────────────────────────────────

        public void RecordSceneOpen(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath)) return;

            var entry = history.Find(e => e.scenePath == scenePath);
            if (entry == null)
            {
                entry = new SceneHistoryEntry { scenePath = scenePath };
                history.Add(entry);
            }

            entry.openCount++;
            entry.lastOpenedUtc = DateTime.UtcNow.ToString("o");
        }

        public List<SceneHistoryEntry> GetRecentScenes(int max = 5)
        {
            var sorted = new List<SceneHistoryEntry>(history);
            sorted.Sort((a, b) =>
                string.Compare(b.lastOpenedUtc, a.lastOpenedUtc, StringComparison.Ordinal));

            if (sorted.Count > max)
                sorted.RemoveRange(max, sorted.Count - max);

            return sorted;
        }

        public List<SceneHistoryEntry> GetMostOpenedScenes()
        {
            var sorted = new List<SceneHistoryEntry>(history);
            sorted.Sort((a, b) => b.openCount.CompareTo(a.openCount));
            return sorted;
        }

        public void ClearHistory()
        {
            history.Clear();
        }

        public void RemoveHistoryEntry(string scenePath)
        {
            history.RemoveAll(e => e.scenePath == scenePath);
        }

        // ─── Favourites ────────────────────────────────────────────

        public bool IsFavourite(string scenePath)
        {
            return favouritesScenes.Contains(scenePath);
        }

        public void ToggleFavourite(string scenePath)
        {
            if (IsFavourite(scenePath))
                favouritesScenes.Remove(scenePath);
            else
                favouritesScenes.Add(scenePath);
        }

        public void ClearFavourites()
        {
            favouritesScenes.Clear();
        }

        public void RemoveFavourite(string scenePath)
        {
            favouritesScenes.Remove(scenePath);
        }

        // ─── Utility ──────────────────────────────────────────────

        public int GetOpenCount(string scenePath)
        {
            var entry = history.Find(e => e.scenePath == scenePath);
            return entry?.openCount ?? 0;
        }

        public void ClearAllData()
        {
            history.Clear();
            favouritesScenes.Clear();
        }

        /// <summary>Returns the path to the JSON data file for display purposes.</summary>
        public static string GetDataFilePath() => DataFilePath;

        // ─── Thumbnails ────────────────────────────────────────────

        public static string ThumbnailDirectory =>
            Path.Combine(DataDirectory, "Thumbnails");

        /// <summary>Returns the PNG thumbnail path for a given scene asset path.</summary>
        public static string GetThumbnailPath(string scenePath)
        {
            string safeName = scenePath.Replace("/", "_").Replace("\\", "_").Replace(".unity", "");
            return Path.Combine(ThumbnailDirectory, safeName + ".png");
        }
    }

    [Serializable]
    public class SceneHistoryEntry
    {
        public string scenePath;
        public int openCount;
        public string lastOpenedUtc;
    }
}
