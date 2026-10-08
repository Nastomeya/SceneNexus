using System;
using System.Collections.Generic;
using System.ComponentModel;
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

        private enum Tab
        {
            [Description("Favourites")] Favourites,
            [Description("All Scenes")] AllScenes,
            [Description("Recent")] Recent,
            [Description("Most Opened")] MostOpened
        }

        private Tab _currentTab = Tab.Favourites;
        private Tab _frameTab = Tab.Favourites;
        private SceneNexusData _data;
        private string _searchQuery = "";
        private Vector2 _scrollPos;
        private readonly List<string> _allScenePaths = new();

        private const string PrefIncludePackageScenes = "JCTool.SceneNexus.IncludePackageScenes";
        private bool _includePackageScenes;

        private static readonly string starSymbol = "\u2606";
        private static readonly string starFilledSymbol = "\u2605";
        private static readonly string pointSymbol = "\u2738";
        private static readonly string arrowUpSymbol = "\u2191";
        private static readonly string diamondSymbol = "\u25C8";
        private static readonly string crossSymbol = "\u2716";
        private static readonly string spaceSymbol = "\uD83D\uDD0D";
        private static readonly string refreshSymbol = "\u21BB";
        private static readonly string multiplySymbol = "\u00D7";

        private static readonly string[] TabLabels = { starFilledSymbol + Tab.Favourites.GetDescription(), Tab.AllScenes.GetDescription(), pointSymbol + Tab.Recent.GetDescription(), arrowUpSymbol + Tab.MostOpened.GetDescription() };

        private const int MaxRecentScenes = 5;
        // ─── Thumbnails ────────────────────────────────────────────

        private const string PrefThumbWidth = "JCTool.SceneNexus.ThumbWidth";
        private const string PrefThumbGap = "JCTool.SceneNexus.ThumbGap";
        private const string PrefShowSettings = "JCTool.SceneNexus.ShowSettings";

        private float _thumbWidth;
        private float _thumbGap;
        private bool _showSettings;
        private float ThumbHeight => _thumbWidth / 1.77778f;

        private readonly Dictionary<string, Texture2D> _thumbCache = new Dictionary<string, Texture2D>();

        // ─── Styles (lazy-initialized) ─────────────────────────────

        private GUIStyle _headerStyle;
        private GUIStyle _headerBgStyle;
        private GUIStyle _headerBtnStyle;
        private GUIStyle _pathStyle;
        private GUIStyle _countBadge;
        private GUIStyle _starButton;
        private GUIStyle _rowBox;
        private GUIStyle _emptyLabel;
        private bool _stylesReady;
        private GUILayoutOption sceneLayoutOption => GUILayout.MinHeight(Mathf.Max(60f, ThumbHeight + 12f));

        // ─── Menu Entry ────────────────────────────────────────────

        [MenuItem(ConstantsData.OPEN_SN_MENU_PATH, priority = 100)] // Ctrl+Shift+O
        public static void ShowWindow()
        {
            var win = GetWindow<SceneNexusWindow>("Scene Nexus");
            win.minSize = new Vector2(360, 300);
        }

        // ─── Lifecycle ─────────────────────────────────────────────

        private void OnEnable()
        {
            _includePackageScenes = EditorPrefs.GetBool(PrefIncludePackageScenes, false);
            _thumbWidth = EditorPrefs.GetFloat(PrefThumbWidth, 120f);
            _thumbGap = EditorPrefs.GetFloat(PrefThumbGap, 4f);
            _showSettings = EditorPrefs.GetBool(PrefShowSettings, false);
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
                {
                    if (!_includePackageScenes && path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
                        continue;

                    _allScenePaths.Add(path);
                }
            }
            _allScenePaths.Sort(StringComparer.OrdinalIgnoreCase);
        }

        // ─── Style Initialization ──────────────────────────────────

        private void EnsureStyles()
        {
            if (_stylesReady && _headerBgStyle != null) return;

            _headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(4, 0, 4, 4)
            };

            _headerBgStyle = new GUIStyle(EditorStyles.toolbar)
            {
                fixedHeight = 0,
                stretchHeight = true,
            };

            _headerBtnStyle = new GUIStyle(EditorStyles.toolbarButton)
            {
                fixedHeight = 0,
                stretchHeight = true,
                alignment = TextAnchor.MiddleCenter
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

            // Lock the tab for this frame to prevent "Invalid GUILayout state" errors
            // caused by UI structure changing between Layout and Repaint events.
            if (Event.current.type == EventType.Layout)
                _frameTab = _currentTab;

            DrawHeader();
            DrawTabBar();
            DrawSearchBar();

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            {
                switch (_frameTab)
                {
                    case Tab.Favourites: DrawFavourites(); break;
                    case Tab.AllScenes: DrawAllScenes(); break;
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
            EditorGUILayout.BeginHorizontal(_headerBgStyle, GUILayout.Height(32));
            {
                GUILayout.Label(diamondSymbol + "Scene Nexus", _headerStyle);
                GUILayout.FlexibleSpace();
                var oldBgColour = GUI.backgroundColor;
                GUI.backgroundColor = _includePackageScenes ? goldColour : oldBgColour;
                bool newInclude = GUILayout.Toggle(_includePackageScenes, "Include Package Scenes", _headerBtnStyle, GUILayout.Height(30));
                if (newInclude != _includePackageScenes)
                {
                    _includePackageScenes = newInclude;
                    EditorPrefs.SetBool(PrefIncludePackageScenes, _includePackageScenes);
                    RefreshSceneList();
                }
                GUI.backgroundColor = oldBgColour;
                if (GUILayout.Button(new GUIContent(refreshSymbol, "Refresh scene list"), _headerBtnStyle, GUILayout.Width(30), GUILayout.Height(30)))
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
            if (_frameTab == Tab.Recent) return;

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            {
                GUILayout.Label(spaceSymbol, GUILayout.Width(22));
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
            var oldColour = GUI.contentColor;
            GUI.contentColor = _currentTab == _frameTab ? goldColour : greyColour;
            _currentTab = (Tab)GUILayout.Toolbar((int)_currentTab, TabLabels, EditorStyles.toolbarButton);
            GUI.contentColor = oldColour;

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

            string toRemove = DrawSceneList(filtered);
            if (toRemove != null)
            {
                _allScenePaths.Remove(toRemove);
                // Also clean it up from data if it was tracked
                _data.RemoveFavourite(toRemove);
                _data.RemoveHistoryEntry(toRemove);
                _data.Save();
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  TAB: Favourites
        // ═══════════════════════════════════════════════════════════

        private void DrawFavourites()
        {
            var favs = new List<string>(_data.favouritesScenes);
            var filtered = FilterScenes(favs);

            if (filtered.Count == 0)
            {
                EditorGUILayout.LabelField(
                    favs.Count == 0
                        ? "No favourite scenes yet.\nGo to 'All Scenes' and click " + starSymbol + " to add some."
                        : "No favourites match your search.",
                    _emptyLabel);
                return;
            }

            string toRemove = DrawSceneList(filtered);
            if (toRemove != null)
            {
                _data.RemoveFavourite(toRemove);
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

            DrawSceneList(recent);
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

            DrawSceneList(filtered);
        }

        // ─── Shared List & Row Drawing ─────────────────────────────

        // Used by Recent and Most Opened
        private void DrawSceneList(List<SceneHistoryEntry> entries)
        {
            string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            int rank = 0;
            string toRemove = null;

            foreach (var entry in entries)
            {
                rank++;
                if (DrawSceneRow(entry.scenePath, currentScenePath, entry, rank))
                {
                    toRemove = entry.scenePath;
                }
            }

            if (toRemove != null)
            {
                _data.RemoveHistoryEntry(toRemove);
                _data.Save();
            }
        }

        // Used by All Scenes and Favourites
        // Returns a scene path if the user clicked the Remove (X) button
        private string DrawSceneList(List<string> paths)
        {
            string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            string toRemove = null;

            foreach (var path in paths)
            {
                if (DrawSceneRow(path, currentScenePath))
                {
                    toRemove = path;
                }
            }
            return toRemove;
        }

        // Returns true if the remove button was clicked
        private bool DrawSceneRow(string scenePath, string currentScenePath, SceneHistoryEntry entry = null, int rank = 0)
        {
            bool isRemoveRequested = false;
            bool isActive = scenePath == currentScenePath;
            bool exists = File.Exists(scenePath);

            Rect rowRect = EditorGUILayout.BeginVertical(_rowBox, sceneLayoutOption);
            {
                EditorGUILayout.BeginHorizontal();
                {
                    DrawThumbnail(scenePath);

                    EditorGUILayout.BeginVertical();
                    {
                        // --- NAME ROW (Rect-based for precise width control) ---
                        Rect nameRow = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight + 2);
                        DrawNameRow(nameRow, scenePath, isActive, exists, entry, rank, ref isRemoveRequested);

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

            return isRemoveRequested;
        }

        /// <summary>
        /// Draws the name row using manual Rect layout so that fixed-width elements
        /// (star, badge, Open button) are always visible, and only the scene name clips.
        /// </summary>
        private void DrawNameRow(Rect row, string scenePath, bool isActive, bool exists,
            SceneHistoryEntry entry, int rank, ref bool isRemoveRequested)
        {
            float x = row.x;

            // ── LEFT: rank label (Most Opened tab) ──
            if (_currentTab == Tab.MostOpened)
            {
                GUI.Label(new Rect(x, row.y, 22, row.height), $"#{rank}", EditorStyles.miniLabel);
                x += 24;
            }

            // ── LEFT: star / cross button ──
            var oldColour = GUI.contentColor;
            if (_currentTab == Tab.Favourites || !exists)
            {
                GUI.contentColor = redColour;
                if (GUI.Button(new Rect(x, row.y, 26, row.height), new GUIContent(crossSymbol, "Remove missing scene"), _starButton))
                    isRemoveRequested = true;
            }
            else
            {
                bool isFav = _data.IsFavourite(scenePath);
                GUI.contentColor = isFav ? goldColour : greyColour;
                string icon = isFav ? starFilledSymbol : starSymbol;
                if (GUI.Button(new Rect(x, row.y, 26, row.height),
                        new GUIContent(icon, isFav ? "Remove from favourites" : "Add to favourites"), _starButton))
                {
                    _data.ToggleFavourite(scenePath);
                    _data.Save();
                }
            }
            GUI.contentColor = oldColour;
            x += 28;

            // ── RIGHT: Open button (anchored to right edge) ──
            const float openW = 50f;
            Rect openRect = new (row.xMax - openW, row.y, openW, row.height);
            GUI.enabled = exists;
            if (GUI.Button(openRect, "Open", EditorStyles.miniButton))
                OpenScene(scenePath);
            GUI.enabled = true;

            float rightEdge = openRect.x - 2;

            // ── RIGHT: badge (before Open button) ──
            string badgeText = null;
            float badgeW = 0;
            if (_currentTab == Tab.AllScenes)
            {
                int count = _data.GetOpenCount(scenePath);
                if (count > 0) { badgeText = multiplySymbol + count; badgeW = 40; }
            }
            else if (_currentTab == Tab.Recent && entry != null)
            {
                badgeText = FormatRelativeTime(entry.lastOpenedUtc); badgeW = 70;
            }
            else if (_currentTab == Tab.MostOpened && entry != null)
            {
                badgeText = multiplySymbol + $"{entry.openCount}"; badgeW = 50;
            }

            if (badgeText != null)
            {
                Rect badgeRect = new Rect(rightEdge - badgeW, row.y, badgeW, row.height);
                GUI.Label(badgeRect, badgeText, _countBadge);
                rightEdge = badgeRect.x - 2;
            }

            // ── CENTER: scene name (fills remaining space, clips text) ──
            float labelW = Mathf.Max(10, rightEdge - x);
            Rect labelRect = new Rect(x, row.y, labelW, row.height);

            string label = Path.GetFileNameWithoutExtension(scenePath);
            if (!exists) label += "  (missing)";

            GUIStyle labelStyle = new GUIStyle(EditorStyles.label)
            {
                fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal,
                clipping = TextClipping.Clip
            };
            if (!exists) labelStyle.normal.textColor = new Color(1f, 0.5f, 0.5f);

            if (_currentTab == Tab.AllScenes)
            {
                if (GUI.Button(labelRect, label, labelStyle))
                {
                    // Single-click pings in Project window
                    var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(scenePath);
                    if (asset != null) EditorGUIUtility.PingObject(asset);
                }
            }
            else
            {
                GUI.Label(labelRect, label, labelStyle);
            }
        }

        private Color goldColour = new(1f, 0.85f, 0.2f);
        private Color greyColour = new(0.5f, 0.5f, 0.5f);
        private Color redColour = new(1f, 0.4f, 0.4f);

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
            Rect thumbRect = GUILayoutUtility.GetRect(_thumbWidth, ThumbHeight,
                GUILayout.Width(_thumbWidth), GUILayout.Height(ThumbHeight));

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

            GUILayout.Space(_thumbGap); // gap between thumbnail and text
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

                // Settings Drawer
                EditorGUI.BeginChangeCheck();
                bool nextShowSettings = EditorGUILayout.Foldout(_showSettings, "Layout & Spacing Settings", true);
                if (EditorGUI.EndChangeCheck())
                {
                    _showSettings = nextShowSettings;
                    EditorPrefs.SetBool(PrefShowSettings, _showSettings);
                }

                if (_showSettings)
                {
                    EditorGUI.indentLevel++;
                    
                    // Thumbnail Width
                    EditorGUI.BeginChangeCheck();
                    float newWidth = EditorGUILayout.Slider("Thumbnail Width", _thumbWidth, 60f, 200f);
                    if (EditorGUI.EndChangeCheck())
                    {
                        _thumbWidth = Mathf.Round(newWidth);
                        EditorPrefs.SetFloat(PrefThumbWidth, _thumbWidth);
                    }

                    EditorGUI.indentLevel--;
                    EditorGUILayout.Space(4);
                }

                // Action buttons row
                EditorGUILayout.BeginHorizontal();
                {
                    GUILayout.FlexibleSpace();

                    switch (_frameTab)
                    {
                        case Tab.Favourites:
                            if (_data.favouritesScenes.Count > 0 &&
                                GUILayout.Button("Clear Favourites", EditorStyles.miniButton, GUILayout.Width(110)))
                            {
                                if (EditorUtility.DisplayDialog("Clear Favourites",
                                        "Remove all scenes from your favourites list?", "Clear", "Cancel"))
                                {
                                    _data.ClearFavourites();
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

                    if ((_data.history.Count > 0 || _data.favouritesScenes.Count > 0) &&
                        GUILayout.Button("Reset All Data", EditorStyles.miniButton, GUILayout.Width(100)))
                    {
                        if (EditorUtility.DisplayDialog("Reset All Data",
                                "Clear all favourites AND history?\nThis cannot be undone.", "Reset", "Cancel"))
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
                    GUILayout.Label($"Scenes: {_allScenePaths.Count}  |  Favourites: {_data.favouritesScenes.Count}  |  History: {_data.history.Count}",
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
        private string FormatRelativeTime(string utcIso)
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
