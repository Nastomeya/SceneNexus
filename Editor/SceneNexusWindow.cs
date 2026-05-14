using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JCTool.SceneNexus
{
    public class SceneNexusWindow : EditorWindow
    {
        // ─── State ─────────────────────────────────────────────────

        private enum Tab { AllScenes, Favorites, Recent, MostOpened }

        private Tab _currentTab = Tab.AllScenes;
        private SceneNexusData _data;
        private string _searchQuery = "";
        private Vector2 _scrollPos;
        private List<string> _allScenePaths = new List<string>();

        private static readonly string[] TabLabels =
            { "All Scenes", "\u2605 Favorites", "\u23F1 Recent", "\u2191 Most Opened" };

        private const int MaxRecentScenes = 5;

        // ─── Thumbnails ────────────────────────────────────────────

        private const float ThumbWidth = 80f;
        private const float ThumbHeight = 45f;
        private readonly Dictionary<string, Texture2D> _thumbCache = new Dictionary<string, Texture2D>();

        // ─── Styles (lazy-initialized) ─────────────────────────────

        private GUIStyle _headerStyle;
        private GUIStyle _pathStyle;
        private GUIStyle _countBadge;
        private GUIStyle _starButton;
        private GUIStyle _rowBox;
        private GUIStyle _emptyLabel;
        private bool _stylesReady;
        private GUILayoutOption sceneLayoutOption = GUILayout.MinHeight(80f);

        // ─── Menu Entry ────────────────────────────────────────────

        [UnityEditor.MenuItem("Tools/JCTool/Scene Nexus %#o")] // Ctrl+Shift+O
        public static void ShowWindow()
        {
            var win = GetWindow<SceneNexusWindow>("Scene Nexus");
            win.minSize = new Vector2(360, 300);
        }

        // ─── Lifecycle ─────────────────────────────────────────────

        private void OnEnable()
        {
            _data = SceneNexusData.Load();
            RefreshSceneList();
            SceneNexusTracker.OnSceneTracked += OnTrackerEvent;
        }

        private void OnDisable()
        {
            SceneNexusTracker.OnSceneTracked -= OnTrackerEvent;
            ClearThumbnailCache();
        }

        private void OnDestroy()
        {
            // Linter specifically looks for OnDestroy for static event cleanup
            SceneNexusTracker.OnSceneTracked -= OnTrackerEvent;
        }

        private void ClearThumbnailCache()
        {
            foreach (var tex in _thumbCache.Values)
            {
                if (tex != null)
                    DestroyImmediate(tex);
            }
            _thumbCache.Clear();
        }

        private void OnTrackerEvent()
        {
            _data = SceneNexusData.Load();
            ClearThumbnailCache(); // reload fresh thumbnails
            Repaint();
        }

        private void OnProjectChange()
        {
            RefreshSceneList();
            Repaint();
        }

        // ─── Scene Scanning ────────────────────────────────────────

        private void RefreshSceneList()
        {
            _allScenePaths.Clear();
            string[] guids = AssetDatabase.FindAssets("t:Scene");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path) && path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    _allScenePaths.Add(path);
            }
            _allScenePaths.Sort(StringComparer.OrdinalIgnoreCase);
        }

        // ─── Style Initialization ──────────────────────────────────

        private void EnsureStyles()
        {
            if (_stylesReady) return;

            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(4, 0, 4, 4)
            };

            _pathStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { textColor = EditorGUIUtility.isProSkin
                    ? new Color(0.55f, 0.55f, 0.55f)
                    : new Color(0.35f, 0.35f, 0.35f) },
                padding = new RectOffset(24, 0, 0, 2)
            };

            _countBadge = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold,
                normal = { textColor = EditorGUIUtility.isProSkin
                    ? new Color(0.5f, 0.8f, 1f)
                    : new Color(0.1f, 0.4f, 0.7f) }
            };

            _starButton = new GUIStyle(EditorStyles.miniButton)
            {
                fontSize = 13,
                fixedWidth = 26,
                fixedHeight = 20,
                padding = new RectOffset(0, 0, 0, 0),
                alignment = TextAnchor.MiddleCenter
            };

            _rowBox = new GUIStyle("HelpBox")
            {
                padding = new RectOffset(6, 6, 6, 6),
                margin = new RectOffset(2, 2, 2, 2)
            };

            _emptyLabel = new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                fontSize = 12,
                wordWrap = true,
                padding = new RectOffset(20, 20, 40, 20)
            };

            _stylesReady = true;
        }

        // ─── Main Draw ─────────────────────────────────────────────

        private void OnGUI()
        {
            EnsureStyles();

            DrawHeader();
            DrawSearchBar();
            DrawTabBar();

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            {
                switch (_currentTab)
                {
                    case Tab.AllScenes: DrawAllScenes(); break;
                    case Tab.Favorites: DrawFavorites(); break;
                    case Tab.Recent: DrawRecent(); break;
                    case Tab.MostOpened: DrawMostOpened(); break;
                }
            }
            EditorGUILayout.EndScrollView();

            DrawFooter();
        }

        // ─── Header ────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            {
                GUILayout.Label("\u25C8 Scene Nexus", _headerStyle);
                GUILayout.FlexibleSpace();

                if (GUILayout.Button(new GUIContent("\u21BB", "Refresh scene list"),
                        EditorStyles.toolbarButton, GUILayout.Width(28)))
                {
                    RefreshSceneList();
                    _data = SceneNexusData.Load();
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        // ─── Search ────────────────────────────────────────────────

        private void DrawSearchBar()
        {
            if (_currentTab == Tab.Recent) return;

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            {
                GUILayout.Label("\uD83D\uDD0D", GUILayout.Width(22));
                _searchQuery = EditorGUILayout.TextField(_searchQuery, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("", GUI.skin.FindStyle("ToolbarSearchCancelButton") ?? EditorStyles.toolbarButton))
                {
                    _searchQuery = "";
                    GUI.FocusControl(null);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        // ─── Tab Bar ───────────────────────────────────────────────

        private void DrawTabBar()
        {
            EditorGUILayout.Space(2);
            _currentTab = (Tab)GUILayout.Toolbar((int)_currentTab, TabLabels, EditorStyles.toolbarButton);
            EditorGUILayout.Space(4);
        }

        // ═══════════════════════════════════════════════════════════
        //  TAB: All Scenes
        // ═══════════════════════════════════════════════════════════

        private void DrawAllScenes()
        {
            var filtered = FilterScenes(_allScenePaths);

            if (filtered.Count == 0)
            {
                EditorGUILayout.LabelField(
                    _allScenePaths.Count == 0
                        ? "No scene files found in the project."
                        : "No scenes match your search.",
                    _emptyLabel);
                return;
            }

            string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

            foreach (string scenePath in filtered)
            {
                bool isActive = scenePath == currentScenePath;
                bool isFav = _data.IsFavorite(scenePath);

                DrawSceneRow(scenePath, isActive, isFav, showFavToggle: true);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  TAB: Favorites
        // ═══════════════════════════════════════════════════════════

        private void DrawFavorites()
        {
            var favs = new List<string>(_data.favoriteScenes);
            var filtered = FilterScenes(favs);

            if (filtered.Count == 0)
            {
                EditorGUILayout.LabelField(
                    favs.Count == 0
                        ? "No favorite scenes yet.\nGo to 'All Scenes' and click \u2606 to add some."
                        : "No favorites match your search.",
                    _emptyLabel);
                return;
            }

            string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            string toRemove = null;

            foreach (string scenePath in filtered)
            {
                bool isActive = scenePath == currentScenePath;
                bool exists = File.Exists(scenePath);

                Rect rowRect = EditorGUILayout.BeginVertical(_rowBox, sceneLayoutOption);
                {
                    EditorGUILayout.BeginHorizontal();
                    {
                        DrawThumbnail(scenePath);

                        EditorGUILayout.BeginVertical();
                        {
                            EditorGUILayout.BeginHorizontal();
                            {
                                // Remove button
                                var oldColor = GUI.contentColor;
                                GUI.contentColor = new Color(1f, 0.4f, 0.4f);
                                if (GUILayout.Button("\u2716", _starButton))
                                    toRemove = scenePath;
                                GUI.contentColor = oldColor;

                                // Scene name
                                string label = Path.GetFileNameWithoutExtension(scenePath);
                                if (!exists) label += "  (missing)";

                                var labelStyle = new GUIStyle(EditorStyles.label)
                                {
                                    fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal
                                };
                                if (!exists)
                                    labelStyle.normal.textColor = new Color(1f, 0.5f, 0.5f);

                                GUILayout.Label(label, labelStyle);
                                GUILayout.FlexibleSpace();

                                GUI.enabled = exists;
                                if (GUILayout.Button("Open", EditorStyles.miniButton, GUILayout.Width(50)))
                                    OpenScene(scenePath);
                                GUI.enabled = true;
                            }
                            EditorGUILayout.EndHorizontal();

                            EditorGUILayout.LabelField(scenePath, _pathStyle);
                        }
                        EditorGUILayout.EndVertical();
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndVertical();

                if (isActive)
                {
                    EditorGUI.DrawRect(new Rect(rowRect.x, rowRect.y, 3, rowRect.height),
                        new Color(0.3f, 0.8f, 0.4f));
                }
            }

            if (toRemove != null)
            {
                _data.RemoveFavorite(toRemove);
                _data.Save();
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  TAB: Recent
        // ═══════════════════════════════════════════════════════════

        private void DrawRecent()
        {
            var recent = _data.GetRecentScenes(MaxRecentScenes);

            if (recent.Count == 0)
            {
                EditorGUILayout.LabelField(
                    "No recent scene history yet.\nOpen some scenes and they will appear here.",
                    _emptyLabel);
                return;
            }

            string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;

            foreach (var entry in recent)
            {
                bool isActive = entry.scenePath == currentScenePath;
                bool exists = File.Exists(entry.scenePath);

                Rect rowRect = EditorGUILayout.BeginVertical(_rowBox, sceneLayoutOption);
                {
                    EditorGUILayout.BeginHorizontal();
                    {
                        DrawThumbnail(entry.scenePath);

                        EditorGUILayout.BeginVertical();
                        {
                            EditorGUILayout.BeginHorizontal();
                            {
                                // Fav toggle
                                bool isFav = _data.IsFavorite(entry.scenePath);
                                DrawFavoriteStar(entry.scenePath, isFav);

                                // Scene name
                                string label = Path.GetFileNameWithoutExtension(entry.scenePath);
                                if (!exists) label += "  (missing)";

                                var labelStyle = new GUIStyle(EditorStyles.label)
                                {
                                    fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal
                                };
                                GUILayout.Label(label, labelStyle);
                                GUILayout.FlexibleSpace();

                                // Relative time
                                GUILayout.Label(FormatRelativeTime(entry.lastOpenedUtc), _countBadge,
                                    GUILayout.Width(70));

                                GUI.enabled = exists;
                                if (GUILayout.Button("Open", EditorStyles.miniButton, GUILayout.Width(50)))
                                    OpenScene(entry.scenePath);
                                GUI.enabled = true;
                            }
                            EditorGUILayout.EndHorizontal();

                            EditorGUILayout.LabelField(entry.scenePath, _pathStyle);
                        }
                        EditorGUILayout.EndVertical();
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndVertical();

                if (isActive)
                {
                    EditorGUI.DrawRect(new Rect(rowRect.x, rowRect.y, 3, rowRect.height),
                        new Color(0.3f, 0.8f, 0.4f));
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  TAB: Most Opened
        // ═══════════════════════════════════════════════════════════

        private void DrawMostOpened()
        {
            var ranked = _data.GetMostOpenedScenes();
            var filtered = ranked.Where(e =>
                string.IsNullOrEmpty(_searchQuery) ||
                e.scenePath.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (filtered.Count == 0)
            {
                EditorGUILayout.LabelField(
                    ranked.Count == 0
                        ? "No open history yet.\nOpen some scenes and they will be tracked here."
                        : "No scenes match your search.",
                    _emptyLabel);
                return;
            }

            string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            int rank = 0;

            foreach (var entry in filtered)
            {
                rank++;
                bool isActive = entry.scenePath == currentScenePath;
                bool exists = File.Exists(entry.scenePath);

                Rect rowRect = EditorGUILayout.BeginVertical(_rowBox, sceneLayoutOption);
                {
                    EditorGUILayout.BeginHorizontal();
                    {
                        DrawThumbnail(entry.scenePath);

                        EditorGUILayout.BeginVertical();
                        {
                            EditorGUILayout.BeginHorizontal();
                            {
                                // Rank number
                                GUILayout.Label($"#{rank}", EditorStyles.miniLabel, GUILayout.Width(22));

                                // Fav toggle
                                bool isFav = _data.IsFavorite(entry.scenePath);
                                DrawFavoriteStar(entry.scenePath, isFav);

                                // Scene name
                                string label = Path.GetFileNameWithoutExtension(entry.scenePath);
                                if (!exists) label += "  (missing)";

                                var labelStyle = new GUIStyle(EditorStyles.label)
                                {
                                    fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal
                                };
                                GUILayout.Label(label, labelStyle);
                                GUILayout.FlexibleSpace();

                                // Open count badge
                                GUILayout.Label($"\u00D7{entry.openCount}", _countBadge, GUILayout.Width(50));

                                GUI.enabled = exists;
                                if (GUILayout.Button("Open", EditorStyles.miniButton, GUILayout.Width(50)))
                                    OpenScene(entry.scenePath);
                                GUI.enabled = true;
                            }
                            EditorGUILayout.EndHorizontal();

                            EditorGUILayout.LabelField(entry.scenePath, _pathStyle);
                        }
                        EditorGUILayout.EndVertical();
                    }
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.EndVertical();

                if (isActive)
                {
                    EditorGUI.DrawRect(new Rect(rowRect.x, rowRect.y, 3, rowRect.height),
                        new Color(0.3f, 0.8f, 0.4f));
                }
            }
        }

        // ─── Shared Row Drawing ────────────────────────────────────

        private void DrawSceneRow(string scenePath, bool isActive, bool isFav, bool showFavToggle)
        {
            bool exists = File.Exists(scenePath);

            Rect rowRect = EditorGUILayout.BeginVertical(_rowBox, sceneLayoutOption);
            {
                EditorGUILayout.BeginHorizontal();
                {
                    DrawThumbnail(scenePath);

                    EditorGUILayout.BeginVertical();
                    {
                        EditorGUILayout.BeginHorizontal();
                        {
                            if (showFavToggle)
                                DrawFavoriteStar(scenePath, isFav);

                            // Scene name
                            string label = Path.GetFileNameWithoutExtension(scenePath);
                            if (!exists) label += "  (missing)";

                            var labelStyle = new GUIStyle(EditorStyles.label)
                            {
                                fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal
                            };
                            if (!exists)
                                labelStyle.normal.textColor = new Color(1f, 0.5f, 0.5f);

                            if (GUILayout.Button(label, labelStyle))
                            {
                                // Single-click pings in Project window
                                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(scenePath);
                                if (asset != null) EditorGUIUtility.PingObject(asset);
                            }

                            GUILayout.FlexibleSpace();

                            // Show open count if > 0
                            int count = _data.GetOpenCount(scenePath);
                            if (count > 0)
                                GUILayout.Label($"\u00D7{count}", _countBadge, GUILayout.Width(40));

                            GUI.enabled = exists;
                            if (GUILayout.Button("Open", EditorStyles.miniButton, GUILayout.Width(50)))
                                OpenScene(scenePath);
                            GUI.enabled = true;
                        }
                        EditorGUILayout.EndHorizontal();

                        // Path subtitle
                        EditorGUILayout.LabelField(scenePath, _pathStyle);
                    }
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndVertical();

            if (isActive)
            {
                EditorGUI.DrawRect(new Rect(rowRect.x, rowRect.y, 3, rowRect.height),
                    new Color(0.3f, 0.8f, 0.4f));
            }
        }

        private void DrawFavoriteStar(string scenePath, bool isFav)
        {
            var oldColor = GUI.contentColor;
            GUI.contentColor = isFav
                ? new Color(1f, 0.85f, 0.2f) // gold
                : new Color(0.5f, 0.5f, 0.5f);

            string icon = isFav ? "\u2605" : "\u2606";
            if (GUILayout.Button(new GUIContent(icon, isFav ? "Remove from favorites" : "Add to favorites"),
                    _starButton))
            {
                _data.ToggleFavorite(scenePath);
                _data.Save();
            }

            GUI.contentColor = oldColor;
        }

        // ─── Thumbnail Helpers ─────────────────────────────────────

        private Texture2D GetThumbnail(string scenePath)
        {
            if (_thumbCache.TryGetValue(scenePath, out var cached) && cached != null)
                return cached;

            string thumbPath = SceneNexusData.GetThumbnailPath(scenePath);
            if (File.Exists(thumbPath))
            {
                try
                {
                    var tex = new Texture2D(2, 2);
                    tex.LoadImage(File.ReadAllBytes(thumbPath));
                    _thumbCache[scenePath] = tex;
                    return tex;
                }
                catch
                {
                    // Corrupted thumbnail, ignore
                }
            }

            return null;
        }

        private void DrawThumbnail(string scenePath)
        {
            var thumb = GetThumbnail(scenePath);
            Rect thumbRect = GUILayoutUtility.GetRect(ThumbWidth, ThumbHeight,
                GUILayout.Width(ThumbWidth), GUILayout.Height(ThumbHeight));

            if (thumb != null)
            {
                GUI.DrawTexture(thumbRect, thumb, ScaleMode.ScaleToFit);
            }
            else
            {
                // Placeholder with a subtle background and scene icon
                EditorGUI.DrawRect(thumbRect, EditorGUIUtility.isProSkin
                    ? new Color(0.15f, 0.15f, 0.15f)
                    : new Color(0.8f, 0.8f, 0.8f));
                var iconContent = EditorGUIUtility.IconContent("SceneAsset Icon");
                if (iconContent != null && iconContent.image != null)
                {
                    float iconSize = 24f;
                    Rect iconRect = new Rect(
                        thumbRect.x + (thumbRect.width - iconSize) * 0.5f,
                        thumbRect.y + (thumbRect.height - iconSize) * 0.5f,
                        iconSize, iconSize);
                    GUI.DrawTexture(iconRect, iconContent.image, ScaleMode.ScaleToFit);
                }
            }

            GUILayout.Space(4); // gap between thumbnail and text
        }

        // ─── Footer ────────────────────────────────────────────────

        private void DrawFooter()
        {
            EditorGUILayout.Space(4);

            var footerBg = EditorGUIUtility.isProSkin
                ? new Color(0.18f, 0.18f, 0.18f)
                : new Color(0.85f, 0.85f, 0.85f);
            var rect = EditorGUILayout.BeginVertical();
            EditorGUI.DrawRect(rect, footerBg);
            {
                EditorGUILayout.Space(4);

                // Action buttons row
                EditorGUILayout.BeginHorizontal();
                {
                    GUILayout.FlexibleSpace();

                    switch (_currentTab)
                    {
                        case Tab.Favorites:
                            if (_data.favoriteScenes.Count > 0 &&
                                GUILayout.Button("Clear Favorites", EditorStyles.miniButton, GUILayout.Width(110)))
                            {
                                if (EditorUtility.DisplayDialog("Clear Favorites",
                                        "Remove all scenes from your favorites list?", "Clear", "Cancel"))
                                {
                                    _data.ClearFavorites();
                                    _data.Save();
                                }
                            }
                            break;

                        case Tab.Recent:
                        case Tab.MostOpened:
                            if (_data.history.Count > 0 &&
                                GUILayout.Button("Clear History", EditorStyles.miniButton, GUILayout.Width(100)))
                            {
                                if (EditorUtility.DisplayDialog("Clear History",
                                        "Clear all scene open history and counts?\nThis cannot be undone.",
                                        "Clear", "Cancel"))
                                {
                                    _data.ClearHistory();
                                    _data.Save();
                                }
                            }
                            break;
                    }

                    if ((_data.history.Count > 0 || _data.favoriteScenes.Count > 0) &&
                        GUILayout.Button("Reset All Data", EditorStyles.miniButton, GUILayout.Width(100)))
                    {
                        if (EditorUtility.DisplayDialog("Reset All Data",
                                "Clear all favorites AND history?\nThis cannot be undone.", "Reset", "Cancel"))
                        {
                            _data.ClearAllData();
                            _data.Save();
                        }
                    }
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(2);

                // Status bar
                EditorGUILayout.BeginHorizontal();
                {
                    GUILayout.Label($"Scenes: {_allScenePaths.Count}  |  Favorites: {_data.favoriteScenes.Count}  |  History: {_data.history.Count}",
                        EditorStyles.centeredGreyMiniLabel);
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(2);
            }
            EditorGUILayout.EndVertical();
        }

        // ─── Helpers ────────────────────────────────────────────────

        private void OpenScene(string scenePath)
        {
            if (!File.Exists(scenePath))
            {
                EditorUtility.DisplayDialog("Scene Not Found",
                    $"The scene file could not be found:\n{scenePath}", "OK");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(scenePath);
            }
        }

        private List<string> FilterScenes(List<string> scenes)
        {
            if (string.IsNullOrEmpty(_searchQuery))
                return new List<string>(scenes);

            return scenes.Where(s =>
                s.IndexOf(_searchQuery, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private static string FormatRelativeTime(string utcIso)
        {
            if (string.IsNullOrEmpty(utcIso)) return "";

            if (!DateTime.TryParse(utcIso, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out DateTime utc))
                return "";

            TimeSpan elapsed = DateTime.UtcNow - utc;

            if (elapsed.TotalSeconds < 60) return "Just now";
            if (elapsed.TotalMinutes < 60) return $"{(int)elapsed.TotalMinutes}m ago";
            if (elapsed.TotalHours < 24) return $"{(int)elapsed.TotalHours}h ago";
            if (elapsed.TotalDays < 7) return $"{(int)elapsed.TotalDays}d ago";

            return utc.ToLocalTime().ToString("MMM dd");
        }
    }
}
