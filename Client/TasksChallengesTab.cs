using System;
using System.Collections.Generic;
using EFT;
using EFT.Counters;
using EFT.Quests;
using EFT.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MasteryCamo.Client
{
    internal static class TasksChallengesManager
    {
        private static readonly Dictionary<IntPtr, TasksChallengesView> Views = new Dictionary<IntPtr, TasksChallengesView>();
        private static readonly List<IntPtr> PruneBuffer = new List<IntPtr>();

        private static Texture2D _whiteTex;
        private static Sprite _whiteSprite;
        private static Texture2D _frameTex;
        private static Sprite _frameSprite;
        private static Texture2D _tabIconTex;
        private static Sprite _tabIconSprite;

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    _whiteTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                    var px = new Color[] { Color.white, Color.white, Color.white, Color.white };
                    _whiteTex.SetPixels(px);
                    _whiteTex.Apply(false, true);
                    _whiteSprite = Sprite.Create(_whiteTex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
                    _whiteSprite.hideFlags = HideFlags.HideAndDontSave;
                }
                return _whiteSprite;
            }
        }

        public static Sprite CardFrameSprite
        {
            get
            {
                if (_frameSprite == null)
                {
                    const int s = 8;
                    _frameTex = new Texture2D(s, s, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                    _frameTex.filterMode = FilterMode.Point;
                    var clear = new Color(1f, 1f, 1f, 0f);
                    var white = Color.white;
                    for (int y = 0; y < s; y++)
                    {
                        for (int x = 0; x < s; x++)
                        {
                            bool edge = x == 0 || y == 0 || x == s - 1 || y == s - 1;
                            _frameTex.SetPixel(x, y, edge ? white : clear);
                        }
                    }
                    _frameTex.Apply(false, true);
                    _frameSprite = Sprite.Create(
                        _frameTex,
                        new Rect(0, 0, s, s),
                        new Vector2(0.5f, 0.5f),
                        100f,
                        0,
                        SpriteMeshType.FullRect,
                        new Vector4(1f, 1f, 1f, 1f));
                    _frameSprite.hideFlags = HideFlags.HideAndDontSave;
                }
                return _frameSprite;
            }
        }

        public static Sprite TabIconSprite
        {
            get
            {
                if (_tabIconSprite == null)
                {
                    _tabIconTex = BuildTabMedalTexture();
                    _tabIconSprite = Sprite.Create(_tabIconTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);
                    _tabIconSprite.hideFlags = HideFlags.HideAndDontSave;
                }
                return _tabIconSprite;
            }
        }

        public static void OnTasksScreenShow(TasksScreen screen, IEftSession session)
        {
            if (screen == null)
                return;

            try
            {
                PruneDeadViews();
                TasksChallengesView view = GetOrCreateView(screen);
                if (view == null)
                    return;

                Profile profile = session?.Profile ?? ProgressionEvaluator.ResolveProfile(null);
                view.UpdateContext(profile);
                view.UpdateTabLocale();
                if (view.IsTabSelected)
                {
                    if (!view.WasRefreshedThisFrame)
                        view.ActivateAndRefresh();
                }
                else
                {
                    view.Deactivate(restoreSearchBar: false, clearPendingVanillaReset: true);
                }
            }
            catch (Exception ex)
            {
                Plugin.Instance?.LogWarning($"Failed to initialize Challenges tab on TasksScreen: {ex.Message}");
            }
        }

        public static void OnShowCurrentTabPrefix(TasksScreen screen)
        {
            if (screen == null || !Views.TryGetValue(screen.Pointer, out TasksChallengesView view))
                return;

            if (!view.IsAlive)
            {
                Views.Remove(screen.Pointer);
                return;
            }

            view.BeginShowCurrentTabGuard();
        }

        public static void OnShowCurrentTabPostfix(TasksScreen screen)
        {
            if (screen == null || !Views.TryGetValue(screen.Pointer, out TasksChallengesView view))
                return;

            if (!view.IsAlive)
            {
                Views.Remove(screen.Pointer);
                return;
            }

            Profile profile = screen._session?.Profile ?? ProgressionEvaluator.ResolveProfile(null);
            view.EndShowCurrentTabGuard(profile);
        }

        public static bool OnVanillaSubTabPrefix(TasksScreen screen, ref bool forced, bool restoreSearchBar)
        {
            if (screen == null || !Views.TryGetValue(screen.Pointer, out TasksChallengesView view))
                return true;

            if (!view.IsAlive)
            {
                Views.Remove(screen.Pointer);
                return true;
            }

            if (view.SuppressVanillaDuringShowCurrentTab)
                return false;

            if (view.ConsumeVanillaResetFlag())
            {
                forced = true;
                view.SetToggleOffSilent();
                view.Deactivate(restoreSearchBar: restoreSearchBar, clearPendingVanillaReset: true);
            }
            return true;
        }

        public static void TickPendingThumbnails()
        {
            if (Views.Count == 0)
                return;

            int budget = 4;
            foreach (KeyValuePair<IntPtr, TasksChallengesView> kvp in Views)
            {
                if (budget <= 0)
                    break;
                TasksChallengesView view = kvp.Value;
                if (view != null && view.IsAlive && view.IsShowing)
                    budget = view.PumpPendingThumbnails(budget);
            }
        }

        public static void RefreshVisibleViews()
        {
            if (Views.Count == 0)
                return;

            foreach (KeyValuePair<IntPtr, TasksChallengesView> kvp in Views)
            {
                TasksChallengesView view = kvp.Value;
                if (view != null && view.IsAlive && view.IsShowing)
                    view.RefreshVisible();
            }
        }

        public static void Dispose()
        {
            foreach (KeyValuePair<IntPtr, TasksChallengesView> kvp in Views)
                kvp.Value?.Dispose();
            Views.Clear();

            DestroyObj(ref _whiteSprite);
            DestroyObj(ref _whiteTex);
            DestroyObj(ref _frameSprite);
            DestroyObj(ref _frameTex);
            DestroyObj(ref _tabIconSprite);
            DestroyObj(ref _tabIconTex);
        }

        private static TasksChallengesView GetOrCreateView(TasksScreen screen)
        {
            if (Views.TryGetValue(screen.Pointer, out TasksChallengesView existing))
            {
                if (existing.IsAlive)
                    return existing;
                existing.Dispose();
                Views.Remove(screen.Pointer);
            }

            var view = new TasksChallengesView(screen);
            if (!view.Initialize())
            {
                view.Dispose();
                return null;
            }

            Views[screen.Pointer] = view;
            return view;
        }

        private static void PruneDeadViews()
        {
            PruneBuffer.Clear();
            foreach (KeyValuePair<IntPtr, TasksChallengesView> kvp in Views)
            {
                if (kvp.Value == null || !kvp.Value.IsAlive)
                    PruneBuffer.Add(kvp.Key);
            }
            for (int i = 0; i < PruneBuffer.Count; i++)
            {
                IntPtr key = PruneBuffer[i];
                if (Views.TryGetValue(key, out TasksChallengesView view))
                    view?.Dispose();
                Views.Remove(key);
            }
        }

        private static Texture2D BuildTabMedalTexture()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear
            };

            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - c) / 13.0f;
                    float ny = (y - c) / 13.0f;

                    // Shield outline
                    float shieldTop = ny <= 0.85f ? 1f : 0f;
                    float absX = Mathf.Abs(nx);
                    float maxW = ny >= 0.0f
                        ? 0.82f
                        : Mathf.Max(0f, 0.82f * (1f - Mathf.Pow(-ny / 0.92f, 1.45f)));
                    float dEdge = Mathf.Min(maxW - absX, 0.82f - ny);
                    float insideShield = (shieldTop > 0f && ny >= -0.92f && absX <= maxW + 0.08f) ? 1f : 0f;
                    float borderAlpha = insideShield * Mathf.Clamp01(1f - Mathf.Abs(dEdge - 0.09f) / 0.11f);

                    // 5-point star in the center
                    float sx = nx * 1.15f;
                    float sy = (ny - 0.08f) * 1.15f;
                    float r = Mathf.Sqrt(sx * sx + sy * sy);
                    float a = Mathf.Atan2(sx, sy);
                    float starR = 0.24f + 0.26f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(5f * a), 1.6f);
                    float starAlpha = Mathf.Clamp01((starR - r) / 0.09f);

                    float alpha = Mathf.Clamp01(Mathf.Max(borderAlpha, starAlpha));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply(false, true);
            return tex;
        }

        private static void DestroyObj<T>(ref T obj) where T : UnityEngine.Object
        {
            if (obj != null)
            {
                UnityEngine.Object.Destroy(obj);
                obj = null;
            }
        }
    }

    internal sealed class TasksChallengesView : IDisposable
    {
        private enum ChallengeFilter
        {
            All,
            InProgress,
            Completed
        }

        private struct PendingThumb
        {
            public RawImage Image;
            public string PresetId;
        }

        private struct SpecialChallengeEntry
        {
            public string Name;
            public bool IsSticker;
            public string PresetId;
            public Color FallbackColor;
            public Texture2D Texture;
            public float AspectRatio;
            public UnlockRequirement Requirement;
            public bool IsUnlocked;
            public EQuestStatus? QuestStatus;
            public bool HasAchievement;
            public string HintText;
        }

        // EFT dark tactical palette
        private static readonly Color ColRootBg = Hex("#0D0F12", 0.90f);
        private static readonly Color ColCardBg = Hex("#14171C", 0.96f);
        private static readonly Color ColCardFrame = Hex("#2A2F38", 1f);
        private static readonly Color ColDivider = Hex("#2A2F38", 1f);
        private static readonly Color ColTextMain = Hex("#D8D3C8", 1f);
        private static readonly Color ColTextSub = Hex("#B8B4AA", 1f);
        private static readonly Color ColTextMuted = Hex("#8E9299", 1f);
        private static readonly Color ColTextDim = Hex("#686D76", 1f);
        private static readonly Color ColTrack = Hex("#0A0C0F", 1f);
        private static readonly Color ColGold = Hex("#DDA420", 1f);
        private static readonly Color ColGoldBright = Hex("#E8BC4A", 1f);
        private static readonly Color ColPlatinum = Hex("#B8CBE0", 1f);
        private static readonly Color ColPlatinumBright = Hex("#D0DFEE", 1f);
        private static readonly Color ColDamascus = Hex("#3B78F0", 1f);
        private static readonly Color ColDarkMatter = Hex("#A84EF0", 1f);
        private static readonly Color ColGreen = Hex("#58A852", 1f);
        private static readonly Color ColGreenBg = Hex("#1C301E", 1f);
        private static readonly Color ColGreenFrame = Hex("#3F7A3B", 1f);
        private static readonly Color ColGreenText = Hex("#82DB7B", 1f);
        private static readonly Color ColAmberBg = Hex("#302614", 1f);
        private static readonly Color ColAmberFrame = Hex("#7A5B20", 1f);
        private static readonly Color ColIdleBg = Hex("#1B1E24", 1f);
        private static readonly Color ColIdleFrame = Hex("#343A45", 1f);
        private static readonly Color ColFilterOnBg = Hex("#D5CEBC", 1f);
        private static readonly Color ColFilterOnText = Hex("#14161A", 1f);
        private static readonly Color ColFilterOffBg = Hex("#1A1E24", 1f);
        private static readonly Color ColFilterOffText = Hex("#C7C1B4", 1f);
        private static readonly Color ColScrollTrack = Hex("#171B20", 0.9f);
        private static readonly Color ColScrollHandle = Hex("#5A5D64", 1f);

        private readonly TasksScreen _screen;
        private Profile _profile;
        private ChallengeFilter _filter = ChallengeFilter.All;

        private UIAnimatedToggleSpawner _tabSpawner;
        private GameObject _tabGo;
        private AnimatedToggle _tabToggle;
        private UISpawnableToggle _tabSpawnable;
        private Sprite _templateIconSprite;

        private GameObject _root;
        private ScrollRect _scrollRect;
        private RectTransform _content;
        private TextMeshProUGUI _summaryText;
        private TMP_FontAsset _font;
        private Material _fontMaterial;

        private Image _filterAllBg;
        private TextMeshProUGUI _filterAllText;
        private Image _filterProgBg;
        private TextMeshProUGUI _filterProgText;
        private Image _filterDoneBg;
        private TextMeshProUGUI _filterDoneText;

        private readonly List<PendingThumb> _pendingThumbs = new List<PendingThumb>();
        private bool _isShowing;
        private bool _needsVanillaReset;
        private bool _hidSearchBar;
        private bool _suppressDuringShowCurrentTab;
        private bool _restoreAfterShowCurrentTab;
        private int _lastRefreshFrame = -1;

        public bool IsAlive => _screen != null && _screen.gameObject != null;
        public bool IsShowing => _isShowing && _root != null && _root.activeSelf;
        public bool IsTabSelected => _tabToggle != null && _tabToggle.isOn;
        public bool SuppressVanillaDuringShowCurrentTab => _suppressDuringShowCurrentTab;
        public bool WasRefreshedThisFrame => _lastRefreshFrame == Time.frameCount;

        public TasksChallengesView(TasksScreen screen)
        {
            _screen = screen;
        }

        public bool Initialize()
        {
            if (!EnsureTabCloned())
                return false;

            ExtractTypography();
            return EnsurePanelCreated();
        }

        public void UpdateContext(Profile profile)
        {
            _profile = profile;
        }

        public void UpdateTabLocale()
        {
            if (_tabSpawner == null || _tabSpawnable == null)
                return;

            string label = UiLocale.T("CHALLENGES", "ИСПЫТАНИЯ");
            int fontSize = _tabSpawner._headerFontSize > 0 ? _tabSpawner._headerFontSize : 20;
            _tabSpawner._headerCaption = label;
            _tabSpawner.SetHeaderText(label, fontSize);
            if (_tabSpawnable._headerLabel != null)
                _tabSpawnable._headerLabel.text = label;
            if (_tabSpawnable._sizeLabel != null)
                _tabSpawnable._sizeLabel.text = label;
            ApplyTabIcon();
        }

        private void ApplyTabIcon()
        {
            Sprite icon = TasksChallengesManager.TabIconSprite;
            if (_tabSpawnable?._iconSprite != null)
                _tabSpawnable._iconSprite.sprite = icon;

            if (_tabGo == null)
                return;

            var images = _tabGo.GetComponentsInChildren<Image>(true);
            if (images == null)
                return;

            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null || img.sprite == null)
                    continue;

                bool matchesTemplate = _templateIconSprite != null && Il2CppCast.IsSameNativeObject(img.sprite, _templateIconSprite);
                bool matchesName = img.name.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0;
                if (matchesTemplate || matchesName)
                    img.sprite = icon;
            }
        }

        public bool ConsumeVanillaResetFlag()
        {
            if (!_isShowing && !_needsVanillaReset)
                return false;

            _needsVanillaReset = false;
            return true;
        }

        public void SetToggleOffSilent()
        {
            if (_tabSpawner != null)
                _tabSpawner.ToggleSilently(false);
            else if (_tabToggle != null)
                _tabToggle.ToggleSilent(false);
        }

        public void BeginShowCurrentTabGuard()
        {
            if (IsTabSelected)
            {
                _suppressDuringShowCurrentTab = true;
                _restoreAfterShowCurrentTab = true;
            }
            else
            {
                Deactivate(restoreSearchBar: false, clearPendingVanillaReset: true);
            }
        }

        public void EndShowCurrentTabGuard(Profile profile)
        {
            _suppressDuringShowCurrentTab = false;
            if (!_restoreAfterShowCurrentTab)
                return;

            _restoreAfterShowCurrentTab = false;
            _screen._mainQuestToggleSpawner?.ToggleSilently(false);
            _screen._defaultQuestsToggleSpawner?.ToggleSilently(false);
            _screen._dailyQuestsToggleSpawner?.ToggleSilently(false);
            _tabSpawner?.ToggleSilently(true);

            if (profile != null)
                UpdateContext(profile);
            UpdateTabLocale();
            ActivateAndRefresh();
        }

        public void ActivateAndRefresh()
        {
            if (_root == null || _screen == null)
                return;

            _isShowing = true;
            _needsVanillaReset = true;
            _lastRefreshFrame = Time.frameCount;

            Plugin plugin = Plugin.Instance;
            Profile profile = _profile ?? ProgressionEvaluator.ResolveProfile(null);
            _profile = profile;
            if (plugin?.ProgressionStore != null)
            {
                plugin.ProgressionStore.SyncFromServer(force: false);
                plugin.ProgressionStore.TryMigrateLegacyCountersIfNeeded(profile);
            }

            if (_screen._tasksPanel != null)
                _screen._tasksPanel.gameObject.SetActive(false);
            if (_screen._mainQuestView != null)
                _screen._mainQuestView.gameObject.SetActive(false);
            if (_screen._noActiveTasksObject != null)
                _screen._noActiveTasksObject.SetActive(false);

            TasksFilterInput search = _screen._questSearchInputField;
            if (search != null && (_screen._tasksPanel == null || !search.transform.IsChildOf(_screen._tasksPanel.transform)))
            {
                if (search.gameObject.activeSelf)
                {
                    _hidSearchBar = true;
                    search.gameObject.SetActive(false);
                }
            }

            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            RebuildContent();
        }

        public void Deactivate(bool restoreSearchBar, bool clearPendingVanillaReset)
        {
            _isShowing = false;
            if (clearPendingVanillaReset)
                _needsVanillaReset = false;

            if (_root != null)
                _root.SetActive(false);

            if (_hidSearchBar && restoreSearchBar && _screen?._questSearchInputField != null)
            {
                _screen._questSearchInputField.gameObject.SetActive(true);
                _hidSearchBar = false;
            }
        }

        public int PumpPendingThumbnails(int budget)
        {
            if (_pendingThumbs.Count == 0 || budget <= 0)
                return budget;

            CamoCatalog catalog = Plugin.Instance?.Catalog;
            if (catalog == null)
            {
                _pendingThumbs.Clear();
                return budget;
            }

            for (int i = _pendingThumbs.Count - 1; i >= 0 && budget > 0; i--)
            {
                PendingThumb pt = _pendingThumbs[i];
                if (pt.Image == null)
                {
                    _pendingThumbs.RemoveAt(i);
                    continue;
                }

                budget--;
                Texture2D tex = catalog.GetThumbnail(pt.PresetId);
                if (tex != null)
                {
                    pt.Image.texture = tex;
                    pt.Image.color = Color.white;
                    _pendingThumbs.RemoveAt(i);
                }
            }
            return budget;
        }

        public void RefreshVisible()
        {
            if (IsShowing)
                RebuildContent();
        }

        public void Dispose()
        {
            _pendingThumbs.Clear();
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
            if (_tabGo != null)
            {
                UnityEngine.Object.Destroy(_tabGo);
                _tabGo = null;
            }
        }

        private bool EnsureTabCloned()
        {
            UIAnimatedToggleSpawner template = _screen._dailyQuestsToggleSpawner ?? _screen._defaultQuestsToggleSpawner;
            if (template == null || template.transform == null || template.transform.parent == null)
                return false;

            _templateIconSprite = template.SpawnableToggle?._iconSprite?.sprite;
            Transform tabParent = template.transform.parent;
            ToggleGroup group = template._toggleGroup
                                ?? template.SpawnableToggle?.Toggle?.group
                                ?? tabParent.GetComponentInParent<ToggleGroup>();

            _tabGo = UnityEngine.Object.Instantiate(template.gameObject, tabParent);
            _tabGo.name = "MasteryCamo_ChallengesTab";
            _tabGo.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
            _tabGo.SetActive(true);

            _tabSpawner = _tabGo.GetComponent<UIAnimatedToggleSpawner>();
            if (_tabSpawner == null)
                return false;

            var spawnables = _tabGo.GetComponentsInChildren<UISpawnableToggle>(true);
            if (spawnables == null || spawnables.Length == 0)
            {
                _tabSpawner.SpawnObject();
                spawnables = _tabGo.GetComponentsInChildren<UISpawnableToggle>(true);
            }

            if (spawnables == null || spawnables.Length == 0)
                return false;

            _tabSpawnable = _tabSpawner.SpawnableToggle ?? spawnables[0];
            for (int i = 0; i < spawnables.Length; i++)
            {
                UISpawnableToggle cand = spawnables[i];
                if (cand != null && !Il2CppCast.IsSameNativeObject(cand, _tabSpawnable))
                    UnityEngine.Object.Destroy(cand.gameObject);
            }

            var locTexts = _tabGo.GetComponentsInChildren<LocalizedText>(true);
            if (locTexts != null)
            {
                for (int i = 0; i < locTexts.Length; i++)
                {
                    if (locTexts[i] != null)
                        locTexts[i].enabled = false;
                }
            }

            if (_tabSpawnable._iconSprite != null)
                _tabSpawnable._iconSprite.sprite = TasksChallengesManager.TabIconSprite;

            _tabToggle = _tabSpawnable.Toggle;
            if (_tabToggle == null)
                return false;

            if (group != null)
                _tabToggle.group = group;

            _tabSpawner.ToggleSilently(false);
            _tabToggle.onValueChanged.AddListener((UnityAction<bool>)OnToggleChanged);
            UpdateTabLocale();
            ApplyTabIcon();

            RectTransform parentRect = tabParent.TryCast<RectTransform>();
            if (parentRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);

            return true;
        }

        private void OnToggleChanged(bool isOn)
        {
            if (_suppressDuringShowCurrentTab)
                return;

            if (isOn)
            {
                ActivateAndRefresh();
            }
            else if (_isShowing)
            {
                _isShowing = false;
                // Keep _needsVanillaReset true so the upcoming Show*Quests prefix forces refresh.
                _needsVanillaReset = true;
                if (_root != null)
                    _root.SetActive(false);
            }
        }

        private void ExtractTypography()
        {
            TextMeshProUGUI src = _tabSpawnable?._headerLabel;
            if (src == null || src.font == null)
            {
                var tmps = _screen.GetComponentsInChildren<TextMeshProUGUI>(true);
                if (tmps != null)
                {
                    for (int i = 0; i < tmps.Length; i++)
                    {
                        if (tmps[i] != null && tmps[i].font != null)
                        {
                            src = tmps[i];
                            break;
                        }
                    }
                }
            }

            if (src != null)
            {
                _font = src.font;
                _fontMaterial = src.fontSharedMaterial;
            }
        }

        private bool EnsurePanelCreated()
        {
            RectTransform anchorTemplate = _screen._mainQuestView != null
                ? _screen._mainQuestView.GetComponent<RectTransform>()
                : null;
            if (anchorTemplate == null && _screen._tasksPanel != null)
                anchorTemplate = _screen._tasksPanel.GetComponent<RectTransform>();

            if (anchorTemplate == null || anchorTemplate.parent == null)
                return false;

            _root = CreateUiObject("MasteryCamo_ChallengesPanel", anchorTemplate.parent);
            RectTransform rootRt = _root.GetComponent<RectTransform>();
            rootRt.anchorMin = anchorTemplate.anchorMin;
            rootRt.anchorMax = anchorTemplate.anchorMax;
            rootRt.pivot = anchorTemplate.pivot;
            rootRt.anchoredPosition = anchorTemplate.anchoredPosition;
            rootRt.sizeDelta = anchorTemplate.sizeDelta;
            rootRt.offsetMin = anchorTemplate.offsetMin;
            rootRt.offsetMax = anchorTemplate.offsetMax;
            rootRt.localScale = Vector3.one;

            LayoutElement srcLe = anchorTemplate.GetComponent<LayoutElement>();
            if (srcLe != null)
            {
                LayoutElement dstLe = _root.AddComponent<LayoutElement>();
                dstLe.minWidth = srcLe.minWidth;
                dstLe.minHeight = srcLe.minHeight;
                dstLe.preferredWidth = srcLe.preferredWidth;
                dstLe.preferredHeight = srcLe.preferredHeight;
                dstLe.flexibleWidth = srcLe.flexibleWidth;
                dstLe.flexibleHeight = srcLe.flexibleHeight;
                dstLe.ignoreLayout = srcLe.ignoreLayout;
            }

            Image bg = _root.AddComponent<Image>();
            bg.sprite = TasksChallengesManager.WhiteSprite;
            bg.color = ColRootBg;
            bg.raycastTarget = true;

            VerticalLayoutGroup rootVlg = _root.AddComponent<VerticalLayoutGroup>();
            rootVlg.padding = new RectOffset(14, 14, 10, 10);
            rootVlg.spacing = 8f;
            rootVlg.childControlWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childForceExpandHeight = false;

            BuildTopBar(rootRt);
            AddDivider(rootRt);
            BuildScrollArea(rootRt);

            _root.SetActive(false);
            return true;
        }

        private void BuildTopBar(Transform parent)
        {
            GameObject bar = CreateUiObject("TopBar", parent);
            LayoutElement barLe = bar.AddComponent<LayoutElement>();
            barLe.preferredHeight = 32f;
            barLe.minHeight = 32f;

            HorizontalLayoutGroup hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            _summaryText = CreateText("Summary", bar.transform, string.Empty, 14f, ColTextMain, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            LayoutElement sumLe = _summaryText.gameObject.AddComponent<LayoutElement>();
            sumLe.flexibleWidth = 1f;
            sumLe.minWidth = 120f;

            CreateFilterButton(bar.transform, ChallengeFilter.All, out _filterAllBg, out _filterAllText);
            CreateFilterButton(bar.transform, ChallengeFilter.InProgress, out _filterProgBg, out _filterProgText);
            CreateFilterButton(bar.transform, ChallengeFilter.Completed, out _filterDoneBg, out _filterDoneText);
            UpdateFilterButtonVisuals();
        }

        private void CreateFilterButton(Transform parent, ChallengeFilter filter, out Image bgImg, out TextMeshProUGUI labelText)
        {
            GameObject go = CreateUiObject($"Filter_{filter}", parent);
            LayoutElement le = go.AddComponent<LayoutElement>();
            float w = filter == ChallengeFilter.All ? 64f : (filter == ChallengeFilter.InProgress ? 114f : 108f);
            le.preferredHeight = 26f;
            le.minWidth = w;
            le.preferredWidth = w;

            bgImg = go.AddComponent<Image>();
            bgImg.sprite = TasksChallengesManager.WhiteSprite;
            bgImg.color = ColFilterOffBg;
            bgImg.raycastTarget = true;

            GameObject frameGo = CreateUiObject("Frame", go.transform);
            StretchFull(frameGo.GetComponent<RectTransform>());
            Image frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = TasksChallengesManager.CardFrameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = ColIdleFrame;
            frameImg.raycastTarget = false;

            labelText = CreateText("Label", go.transform, string.Empty, 12.5f, ColFilterOffText, FontStyles.Bold, TextAlignmentOptions.Center, wrap: false);
            StretchFull(labelText.GetComponent<RectTransform>(), 6f, 6f, 0f, 0f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            ChallengeFilter captured = filter;
            btn.onClick.AddListener((UnityAction)(() =>
            {
                if (_filter == captured)
                    return;
                _filter = captured;
                UpdateFilterButtonVisuals();
                RebuildContent();
            }));
        }

        private void UpdateFilterButtonVisuals()
        {
            SetFilterStyle(_filterAllBg, _filterAllText, _filter == ChallengeFilter.All, UiLocale.T("ALL", "ВСЕ"));
            SetFilterStyle(_filterProgBg, _filterProgText, _filter == ChallengeFilter.InProgress, UiLocale.T("IN PROGRESS", "В ПРОЦЕССЕ"));
            SetFilterStyle(_filterDoneBg, _filterDoneText, _filter == ChallengeFilter.Completed, UiLocale.T("UNLOCKED", "ОТКРЫТЫЕ"));
        }

        private static void SetFilterStyle(Image bg, TextMeshProUGUI txt, bool active, string label)
        {
            if (bg != null)
                bg.color = active ? ColFilterOnBg : ColFilterOffBg;
            if (txt != null)
            {
                txt.text = label;
                txt.color = active ? ColFilterOnText : ColFilterOffText;
            }
        }

        private void BuildScrollArea(Transform parent)
        {
            GameObject scrollRow = CreateUiObject("ScrollArea", parent);
            LayoutElement rowLe = scrollRow.AddComponent<LayoutElement>();
            rowLe.flexibleHeight = 1f;
            rowLe.flexibleWidth = 1f;

            GameObject viewportGo = CreateUiObject("Viewport", scrollRow.transform);
            RectTransform viewportRt = viewportGo.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.pivot = new Vector2(0f, 1f);
            viewportRt.offsetMin = Vector2.zero;
            viewportRt.offsetMax = new Vector2(-12f, 0f);

            Image vpHit = viewportGo.AddComponent<Image>();
            vpHit.sprite = TasksChallengesManager.WhiteSprite;
            vpHit.color = new Color(0f, 0f, 0f, 0.005f);
            vpHit.raycastTarget = true;
            viewportGo.AddComponent<RectMask2D>();

            GameObject contentGo = CreateUiObject("Content", viewportGo.transform);
            _content = contentGo.GetComponent<RectTransform>();
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = Vector2.zero;

            VerticalLayoutGroup contentVlg = contentGo.AddComponent<VerticalLayoutGroup>();
            contentVlg.padding = new RectOffset(0, 4, 2, 16);
            contentVlg.spacing = 10f;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Slim vertical scrollbar docked to the right edge of ScrollArea
            GameObject sbGo = CreateUiObject("Scrollbar", scrollRow.transform);
            RectTransform sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-6f, 0f);
            sbRt.offsetMax = Vector2.zero;

            Image sbTrack = sbGo.AddComponent<Image>();
            sbTrack.sprite = TasksChallengesManager.WhiteSprite;
            sbTrack.color = ColScrollTrack;
            sbTrack.raycastTarget = true;

            GameObject slideArea = CreateUiObject("SlidingArea", sbGo.transform);
            StretchFull(slideArea.GetComponent<RectTransform>());
            GameObject handleGo = CreateUiObject("Handle", slideArea.transform);
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            StretchFull(handleRt);
            Image handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = TasksChallengesManager.WhiteSprite;
            handleImg.color = ColScrollHandle;
            handleImg.raycastTarget = true;

            Scrollbar sb = sbGo.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handleRt;
            sb.targetGraphic = handleImg;

            _scrollRect = scrollRow.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 36f;
            _scrollRect.viewport = viewportRt;
            _scrollRect.content = _content;
            _scrollRect.verticalScrollbar = sb;
            _scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            _scrollRect.verticalScrollbarSpacing = 6f;
        }

        private void RebuildContent()
        {
            if (_content == null)
                return;

            _pendingThumbs.Clear();
            for (int i = _content.childCount - 1; i >= 0; i--)
            {
                Transform child = _content.GetChild(i);
                GameObject go = child.gameObject;
                go.SetActive(false);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(go);
            }

            Plugin plugin = Plugin.Instance;
            ProgressionStore store = plugin?.ProgressionStore;
            ProgressionEvaluator evaluator = plugin?.Progression;
            CamoCatalog catalog = plugin?.Catalog;
            if (store == null || evaluator == null || catalog == null)
                return;

            ProgressionConfigFile cfg = store.Config;
            bool sequential = store.IsSequentialMode;
            Profile profile = _profile ?? ProgressionEvaluator.ResolveProfile(null);
            UpdateFilterButtonVisuals();

            int totalClasses = ProgressionStore.CoreWeaponClasses.Length + (cfg.IncludeGrenadeLaunchersAsBonus ? 1 : 0);
            int goldCount = store.CountUnlockedGoldClasses();
            int platCount = store.CountUnlockedPlatinumClasses();
            int platReq = Math.Max(1, cfg.ClassesRequiredForDamascus);

            if (_summaryText != null)
            {
                string summary = sequential
                    ? UiLocale.F(
                        "MASTERY: <color=#D0DFEE>PLATINUM {0}/{1}</color>   •   <color=#E8BC4A>GOLD {2}/{3}</color>",
                        "МАСТЕРСТВО: <color=#D0DFEE>ПЛАТИНА {0}/{1}</color>   •   <color=#E8BC4A>ЗОЛОТО {2}/{3}</color>",
                        platCount, platReq, goldCount, totalClasses)
                    : UiLocale.T("PROGRESSION MODE: GLOBAL", "РЕЖИМ ПРОГРЕССИИ: ГЛОБАЛЬНЫЙ");

                if (!evaluator.AreLocksEnabled)
                    summary += "   <color=#E8BC4A>[UNLOCK ALL]</color>";

                _summaryText.text = summary;
            }

            var shownMasteryIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Section 1: Global Mastery
            AddSectionHeader(_content, UiLocale.T("GLOBAL MASTERY", "ГЛОБАЛЬНОЕ МАСТЕРСТВО"));
            if (sequential)
            {
                var globalLabels = new List<string>(9) { UiLocale.T("Platinum classes", "Классы с Платиной") };
                CollectTierLabels(cfg.Damascus, globalLabels);
                CollectTierLabels(cfg.DarkMatter, globalLabels);
                float globalLabelWidth = ComputeLabelWidth(globalLabels);

                ClientMasteryProgressionData g = store.SnapshotGlobal();
                GameObject row = CreateTwoColRow(_content);
                BuildDamascusCard(row.transform, catalog, cfg, g, platCount, platReq, globalLabelWidth);
                BuildDarkMatterCard(row.transform, catalog, cfg, g, globalLabelWidth);
                shownMasteryIds.Add("damascus_mw19");
                shownMasteryIds.Add("dark_matter_bo6");
                shownMasteryIds.Add("dark_matter");
            }
            else
            {
                string[] globalIds = { "gold_mastery", "platinum_mw4", "damascus_mw19", "dark_matter_bo6" };
                for (int i = 0; i < globalIds.Length; i += 2)
                {
                    GameObject row = CreateTwoColRow(_content);
                    BuildGlobalMasteryPresetCard(row.transform, catalog.FindById(globalIds[i]), evaluator, profile);
                    if (i + 1 < globalIds.Length)
                        BuildGlobalMasteryPresetCard(row.transform, catalog.FindById(globalIds[i + 1]), evaluator, profile);
                    else
                        AddSpacer(row.transform, flexibleWidth: 1f);
                }
                for (int i = 0; i < globalIds.Length; i++)
                    shownMasteryIds.Add(globalIds[i]);
                shownMasteryIds.Add("dark_matter");
            }

            // Section 2: Weapon Classes (Gold & Platinum)
            if (sequential)
            {
                AddSectionHeader(_content, UiLocale.T("WEAPON CLASSES: GOLD & PLATINUM", "КЛАССЫ ОРУЖИЯ: ЗОЛОТО И ПЛАТИНА"));
                var classLabels = new List<string>(8);
                CollectTierLabels(cfg.Gold, classLabels);
                CollectTierLabels(cfg.Platinum, classLabels);
                float classLabelWidth = ComputeLabelWidth(classLabels);

                var classList = new List<string>(ProgressionStore.CoreWeaponClasses);
                if (cfg.IncludeGrenadeLaunchersAsBonus)
                    classList.Add("grenadeLauncher");

                int visibleClasses = 0;
                for (int i = 0; i < classList.Count; i++)
                {
                    string clsKey = classList[i];
                    ClientClassMasteryProgress cls = store.GetClassProgress(clsKey);
                    if (_filter == ChallengeFilter.InProgress && cls.PlatinumUnlocked)
                        continue;
                    if (_filter == ChallengeFilter.Completed && !cls.GoldUnlocked && !cls.PlatinumUnlocked)
                        continue;

                    BuildClassCard(_content, clsKey, cls, cfg, isBonus: string.Equals(clsKey, "grenadeLauncher", StringComparison.OrdinalIgnoreCase), classLabelWidth);
                    visibleClasses++;
                }

                if (visibleClasses == 0)
                    AddEmptyMessage(_content, UiLocale.T("No weapon classes match this filter.", "Нет классов для выбранного фильтра."));
            }

            // Section 3: Other camo & sticker challenges
            List<SpecialChallengeEntry> specialsAll = CollectSpecialEntries(catalog, plugin.Stickers, evaluator, profile, sequential, shownMasteryIds);
            if (specialsAll.Count > 0)
            {
                AddSectionHeader(_content, UiLocale.T("OTHER CHALLENGES: CAMOS & STICKERS", "ПРОЧИЕ ИСПЫТАНИЯ: КАМУФЛЯЖИ И НАКЛЕЙКИ"));
                var filtered = new List<SpecialChallengeEntry>(specialsAll.Count);
                for (int i = 0; i < specialsAll.Count; i++)
                {
                    SpecialChallengeEntry e = specialsAll[i];
                    if (_filter == ChallengeFilter.InProgress && e.IsUnlocked)
                        continue;
                    if (_filter == ChallengeFilter.Completed && !e.IsUnlocked)
                        continue;
                    filtered.Add(e);
                }

                if (filtered.Count == 0)
                {
                    AddEmptyMessage(_content, UiLocale.T("No challenges match this filter.", "Нет испытаний для выбранного фильтра."));
                }
                else
                {
                    var specialLabels = new List<string>(8);
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        UnlockRequirement r = filtered[i].Requirement;
                        if (r == null)
                            continue;
                        if (r.KillsRequired > 0) specialLabels.Add(UiLocale.T("Kills", "Убийства"));
                        if (r.HeadshotsRequired > 0) specialLabels.Add(UiLocale.T("Headshots", "В голову"));
                        if (r.PmcKillsRequired > 0) specialLabels.Add(UiLocale.T("PMCs", "ЧВК"));
                        if (r.BossKillsRequired > 0) specialLabels.Add(UiLocale.T("Bosses", "Боссы"));
                    }
                    float specialLabelWidth = ComputeLabelWidth(specialLabels);

                    for (int i = 0; i < filtered.Count; i += 2)
                    {
                        GameObject row = CreateTwoColRow(_content);
                        BuildSpecialCard(row.transform, filtered[i], profile, specialLabelWidth);
                        if (i + 1 < filtered.Count)
                            BuildSpecialCard(row.transform, filtered[i + 1], profile, specialLabelWidth);
                        else
                            AddSpacer(row.transform, flexibleWidth: 1f);
                    }
                }
            }

            Canvas.ForceUpdateCanvases();
            RectTransform rootRt = _root != null ? _root.GetComponent<RectTransform>() : null;
            if (rootRt != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rootRt);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            if (_scrollRect != null)
                _scrollRect.verticalNormalizedPosition = 1f;
        }

        private void BuildDamascusCard(Transform parent, CamoCatalog catalog, ProgressionConfigFile cfg, ClientMasteryProgressionData g, int platCount, int platReq, float labelWidth)
        {
            CamoPreset preset = catalog.FindById("damascus_mw19");
            Color accent = g.DamascusUnlocked ? ColGreen : ColDamascus;
            Transform body = CreateCard(parent, accent, flexibleWidth: 1f, minHeight: 112f, horizontalBody: false);

            Transform head = CreateHRow(body, 10f, TextAnchor.MiddleLeft);
            AddThumbnail(head, "damascus_mw19", Hex(preset?.PreviewColorHex ?? "#184AD0"), null, 1f, 50f);

            TextMeshProUGUI title = CreateText("Title", head, UiLocale.T("DAMASCUS", "ДАМАСК"), 18.5f, ColTextMain, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            LayoutElement titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.minWidth = 0f;

            bool gateOpen = !cfg.SequentialCounting || platCount >= platReq;
            AddStatusPill(head,
                g.DamascusUnlocked
                    ? UiLocale.T("UNLOCKED", "ОТКРЫТО")
                    : (gateOpen ? UiLocale.T("IN PROGRESS", "В ПРОЦЕССЕ") : UiLocale.T("LOCKED", "ЗАБЛОК.")),
                g.DamascusUnlocked ? PillKind.Unlocked : (gateOpen ? PillKind.Active : PillKind.Locked));

            AddProgressRow(body,
                UiLocale.T("Platinum classes", "Классы с Платиной"),
                platCount, platReq,
                platCount >= platReq ? ColGreen : ColDamascus,
                dimmed: false,
                labelWidth: labelWidth);

            AddTierCounterBars(body, cfg.Damascus, g.DamascusKills, g.DamascusHeadshots, g.DamascusPmcKills, g.DamascusBossKills,
                g.DamascusUnlocked ? ColGreen : ColDamascus,
                dimmed: !gateOpen && !g.DamascusUnlocked,
                labelWidth: labelWidth);

            if (!gateOpen && !g.DamascusUnlocked)
            {
                CreateText("Hint", body,
                    UiLocale.F("Unlock Platinum on {0} classes to advance", "Откройте Платину на {0} классах", platReq),
                    11f, ColTextDim, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, wrap: true);
            }
        }

        private void BuildDarkMatterCard(Transform parent, CamoCatalog catalog, ProgressionConfigFile cfg, ClientMasteryProgressionData g, float labelWidth)
        {
            CamoPreset preset = catalog.FindById("dark_matter_bo6") ?? catalog.FindById("dark_matter");
            Color accent = g.DarkMatterUnlocked ? ColGreen : ColDarkMatter;
            Transform body = CreateCard(parent, accent, flexibleWidth: 1f, minHeight: 112f, horizontalBody: false);

            Transform head = CreateHRow(body, 10f, TextAnchor.MiddleLeft);
            AddThumbnail(head, preset?.Id ?? "dark_matter_bo6", Hex(preset?.PreviewColorHex ?? "#6B2FB5"), null, 1f, 50f);

            TextMeshProUGUI title = CreateText("Title", head, UiLocale.T("DARK MATTER", "ТЁМНАЯ МАТЕРИЯ"), 18.5f, ColTextMain, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            LayoutElement titleLe = title.gameObject.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            titleLe.minWidth = 0f;

            bool gateOpen = !cfg.SequentialCounting || g.DamascusUnlocked;
            AddStatusPill(head,
                g.DarkMatterUnlocked
                    ? UiLocale.T("UNLOCKED", "ОТКРЫТО")
                    : (gateOpen ? UiLocale.T("IN PROGRESS", "В ПРОЦЕССЕ") : UiLocale.T("LOCKED", "ЗАБЛОК.")),
                g.DarkMatterUnlocked ? PillKind.Unlocked : (gateOpen ? PillKind.Active : PillKind.Locked));

            AddTierCounterBars(body, cfg.DarkMatter, g.DarkMatterKills, g.DarkMatterHeadshots, g.DarkMatterPmcKills, g.DarkMatterBossKills,
                g.DarkMatterUnlocked ? ColGreen : ColDarkMatter,
                dimmed: !gateOpen && !g.DarkMatterUnlocked,
                labelWidth: labelWidth);

            if (!gateOpen && !g.DarkMatterUnlocked)
            {
                CreateText("Hint", body,
                    UiLocale.T("Unlock Damascus first", "Сначала откройте Дамаск"),
                    11f, ColTextDim, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, wrap: true);
            }
        }

        private void BuildGlobalMasteryPresetCard(Transform parent, CamoPreset preset, ProgressionEvaluator evaluator, Profile profile)
        {
            if (preset == null)
            {
                AddSpacer(parent, flexibleWidth: 1f);
                return;
            }

            UnlockResult res = evaluator.Evaluate(preset.UnlockRequirement, profile);
            Color accent = res.IsUnlocked ? ColGreen : Hex(preset.PreviewAccentHex ?? preset.PreviewColorHex ?? "#DDA420");
            Transform body = CreateCard(parent, accent, flexibleWidth: 1f, minHeight: 74f, horizontalBody: false);

            Transform head = CreateHRow(body, 8f, TextAnchor.MiddleLeft);
            AddThumbnail(head, preset.Id, Hex(preset.PreviewColorHex ?? "#2A2F38"), null, 1f, 44f);

            Transform titleCol = CreateVCol(head, 2f, flexibleWidth: 1f);
            CreateText("Title", titleCol, preset.Name, 14f, ColTextMain, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            if (!string.IsNullOrWhiteSpace(res.TooltipDetail))
                CreateText("Req", titleCol, res.TooltipDetail, 11f, ColTextMuted, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, wrap: true);

            AddStatusPill(head,
                res.IsUnlocked ? UiLocale.T("UNLOCKED", "ОТКРЫТО") : UiLocale.T("LOCKED", "ЗАКРЫТО"),
                res.IsUnlocked ? PillKind.Unlocked : PillKind.Locked);
        }

        private void BuildClassCard(Transform parent, string weapClass, ClientClassMasteryProgress cls, ProgressionConfigFile cfg, bool isBonus, float labelWidth)
        {
            bool hasActivity = cls.GoldKills > 0 || cls.GoldHeadshots > 0 || cls.GoldPmcKills > 0 || cls.GoldBossKills > 0 ||
                               cls.PlatinumKills > 0 || cls.PlatinumHeadshots > 0 || cls.PlatinumPmcKills > 0 || cls.PlatinumBossKills > 0;
            Color accent = cls.PlatinumUnlocked
                ? ColPlatinum
                : (cls.GoldUnlocked ? ColGold : (hasActivity ? Hex("#5A6575") : Hex("#2C3038")));

            Transform body = CreateCard(parent, accent, flexibleWidth: 1f, minHeight: 62f, horizontalBody: true);
            HorizontalLayoutGroup hlg = body.GetComponent<HorizontalLayoutGroup>();
            if (hlg != null)
            {
                hlg.spacing = 14f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
            }

            // Column 1: Class title + overall pill
            Transform colTitle = CreateVCol(body, 4f, flexibleWidth: 0f);
            LayoutElement titleLe = colTitle.gameObject.AddComponent<LayoutElement>();
            titleLe.minWidth = 225f;
            titleLe.preferredWidth = 225f;
            titleLe.flexibleWidth = 0f;

            string className = ProgressionStore.GetLocalizedClassName(weapClass);
            if (isBonus)
                className += $" <size=10><color=#8E9299>[{UiLocale.T("BONUS", "БОНУС")}]</color></size>";
            CreateText("ClassName", colTitle, className, 14f, ColTextMain, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: true);

            Transform pillWrap = CreateHRow(colTitle, 0f, TextAnchor.MiddleLeft);
            if (cls.PlatinumUnlocked)
                AddStatusPill(pillWrap, UiLocale.T("PLATINUM ✓", "ПЛАТИНА ✓"), PillKind.Platinum);
            else if (cls.GoldUnlocked)
                AddStatusPill(pillWrap, UiLocale.T("GOLD ✓", "ЗОЛОТО ✓"), PillKind.Active);
            else if (hasActivity)
                AddStatusPill(pillWrap, UiLocale.T("IN PROGRESS", "В ПРОЦЕССЕ"), PillKind.Locked);
            else
                AddStatusPill(pillWrap, UiLocale.T("NOT STARTED", "НЕ НАЧАТО"), PillKind.Locked);

            AddVerticalRule(body, 44f);

            // Column 2: Gold
            Transform colGold = CreateVCol(body, 3f, flexibleWidth: 1.0f, zeroPreferredWidth: true);
            CreateText("GoldHdr", colGold, UiLocale.T("GOLD", "ЗОЛОТО"), 11f, ColGoldBright, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            if (cls.GoldUnlocked)
            {
                CreateText("GoldDone", colGold, UiLocale.T("✓ Unlocked", "✓ Открыто"), 12.5f, ColGreenText, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            }
            else
            {
                AddTierCounterBars(colGold, cfg.Gold, cls.GoldKills, cls.GoldHeadshots, cls.GoldPmcKills, cls.GoldBossKills, ColGold, dimmed: false, labelWidth: labelWidth);
            }

            AddVerticalRule(body, 44f);

            // Column 3: Platinum
            Transform colPlat = CreateVCol(body, 3f, flexibleWidth: 1.0f, zeroPreferredWidth: true);
            CreateText("PlatHdr", colPlat, UiLocale.T("PLATINUM", "ПЛАТИНА"), 11f, ColPlatinumBright, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            if (cls.PlatinumUnlocked)
            {
                CreateText("PlatDone", colPlat, UiLocale.T("✓ Unlocked", "✓ Открыто"), 12.5f, ColGreenText, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            }
            else if (cfg.SequentialCounting && !cls.GoldUnlocked)
            {
                CreateText("PlatLock", colPlat, UiLocale.T("Unlock Gold first", "Сначала откройте Золото"), 11.5f, ColTextDim, FontStyles.Italic, TextAlignmentOptions.MidlineLeft, wrap: true);
            }
            else
            {
                AddTierCounterBars(colPlat, cfg.Platinum, cls.PlatinumKills, cls.PlatinumHeadshots, cls.PlatinumPmcKills, cls.PlatinumBossKills, ColPlatinum, dimmed: false, labelWidth: labelWidth);
            }
        }

        private List<SpecialChallengeEntry> CollectSpecialEntries(
            CamoCatalog catalog,
            StickerCatalog stickers,
            ProgressionEvaluator evaluator,
            Profile profile,
            bool sequential,
            HashSet<string> excludedIds)
        {
            var list = new List<SpecialChallengeEntry>();

            IReadOnlyList<CamoPreset> presets = catalog.Presets;
            for (int i = 0; i < presets.Count; i++)
            {
                CamoPreset p = presets[i];
                if (p == null || p.UnlockRequirement == null || !p.UnlockRequirement.HasAnyCondition)
                    continue;
                if (catalog.IsHidden(p.Id))
                    continue;
                if (excludedIds.Contains(p.Id))
                    continue;
                if (sequential && !string.IsNullOrEmpty(ProgressionEvaluator.ResolveTier(p)))
                    continue;

                list.Add(CreateSpecialEntry(p.Name, isSticker: false, p.Id, Hex(p.PreviewColorHex ?? "#2A2F38"), null, 1f, p.UnlockRequirement, evaluator, profile));
            }

            if (stickers != null)
            {
                IReadOnlyList<StickerInfo> stList = stickers.Stickers;
                for (int i = 0; i < stList.Count; i++)
                {
                    StickerInfo st = stList[i];
                    if (st == null || st.UnlockRequirement == null || !st.UnlockRequirement.HasAnyCondition)
                        continue;

                    list.Add(CreateSpecialEntry(st.DisplayName, isSticker: true, null, Hex("#22262E"), st.Thumbnail, st.AspectRatio, st.UnlockRequirement, evaluator, profile));
                }
            }

            return list;
        }

        private static SpecialChallengeEntry CreateSpecialEntry(
            string name,
            bool isSticker,
            string presetId,
            Color fallbackColor,
            Texture2D directTex,
            float aspect,
            UnlockRequirement req,
            ProgressionEvaluator evaluator,
            Profile profile)
        {
            UnlockResult res = evaluator.Evaluate(req, profile);
            EQuestStatus? qs = !string.IsNullOrWhiteSpace(req.QuestId)
                ? ProgressionEvaluator.GetQuestStatus(profile, req.QuestId)
                : null;
            bool hasAch = !string.IsNullOrWhiteSpace(req.AchievementId) &&
                          profile != null &&
                          ProgressionEvaluator.HasAchievement(profile, req.AchievementId);

            string hint = UiLocale.IsRussian && !string.IsNullOrWhiteSpace(req.HintRu)
                ? req.HintRu
                : (!string.IsNullOrWhiteSpace(req.Hint) ? req.Hint : req.HintRu);

            if (string.IsNullOrWhiteSpace(hint) && !string.IsNullOrWhiteSpace(req.QuestId))
            {
                string qName = ProgressionEvaluator.TryGetQuestName(profile, req.QuestId);
                hint = !string.IsNullOrWhiteSpace(qName)
                    ? UiLocale.F("Complete quest '{0}'", "Завершить квест «{0}»", qName)
                    : UiLocale.F("Quest {0}", "Квест {0}", req.QuestId);
            }
            if (string.IsNullOrWhiteSpace(hint) && !string.IsNullOrWhiteSpace(req.AchievementId))
                hint = UiLocale.F("Achievement {0}", "Достижение {0}", req.AchievementId);

            return new SpecialChallengeEntry
            {
                Name = name,
                IsSticker = isSticker,
                PresetId = presetId,
                FallbackColor = fallbackColor,
                Texture = directTex,
                AspectRatio = aspect,
                Requirement = req,
                IsUnlocked = res.IsUnlocked,
                QuestStatus = qs,
                HasAchievement = hasAch,
                HintText = hint
            };
        }

        private void BuildSpecialCard(Transform parent, SpecialChallengeEntry entry, Profile profile, float labelWidth)
        {
            bool questActive = entry.QuestStatus == EQuestStatus.Started || entry.QuestStatus == EQuestStatus.AvailableForFinish;
            Color accent = entry.IsUnlocked ? ColGreen : (questActive ? ColGold : Hex("#3C424D"));
            Transform body = CreateCard(parent, accent, flexibleWidth: 1f, minHeight: 68f, horizontalBody: false);

            Transform head = CreateHRow(body, 8f, TextAnchor.MiddleLeft);
            AddThumbnail(head, entry.PresetId, entry.FallbackColor, entry.Texture, entry.AspectRatio, 46f);

            Transform infoCol = CreateVCol(head, 2f, flexibleWidth: 1f);
            string kindTag = entry.IsSticker
                ? $" <size=10><color=#8E9299>[{UiLocale.T("STICKER", "НАКЛ.")}]</color></size>"
                : $" <size=10><color=#8E9299>[{UiLocale.T("CAMO", "КАМО")}]</color></size>";
            CreateText("Name", infoCol, entry.Name + kindTag, 13.5f, ColTextMain, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: true);

            if (!string.IsNullOrWhiteSpace(entry.HintText))
                CreateText("Hint", infoCol, entry.HintText, 11f, ColTextSub, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, wrap: true);

            PillKind pillKind = entry.IsUnlocked ? PillKind.Unlocked : (questActive ? PillKind.Active : PillKind.Locked);
            string pillText = GetSpecialStatusLabel(entry);
            AddStatusPill(head, pillText, pillKind);

            UnlockRequirement r = entry.Requirement;
            if (r != null && profile != null)
            {
                if (r.KillsRequired > 0)
                    AddProgressRow(body, UiLocale.T("Kills", "Убийства"), ProgressionEvaluator.GetCounterInt(profile, CounterTag.Kills), r.KillsRequired, entry.IsUnlocked ? ColGreen : ColGold, false, labelWidth);
                if (r.HeadshotsRequired > 0)
                    AddProgressRow(body, UiLocale.T("Headshots", "В голову"), ProgressionEvaluator.GetCounterInt(profile, CounterTag.HeadShots), r.HeadshotsRequired, entry.IsUnlocked ? ColGreen : ColGold, false, labelWidth);
                if (r.PmcKillsRequired > 0)
                    AddProgressRow(body, UiLocale.T("PMCs", "ЧВК"), ProgressionEvaluator.GetCounterInt(profile, CounterTag.KilledPmc), r.PmcKillsRequired, entry.IsUnlocked ? ColGreen : ColGold, false, labelWidth);
                if (r.BossKillsRequired > 0)
                    AddProgressRow(body, UiLocale.T("Bosses", "Боссы"), ProgressionEvaluator.GetCounterInt(profile, CounterTag.KilledBoss), r.BossKillsRequired, entry.IsUnlocked ? ColGreen : ColGold, false, labelWidth);
            }
        }

        private static string GetSpecialStatusLabel(SpecialChallengeEntry entry)
        {
            if (entry.IsUnlocked)
                return UiLocale.T("UNLOCKED", "ОТКРЫТО");

            if (entry.QuestStatus.HasValue)
            {
                switch (entry.QuestStatus.Value)
                {
                    case EQuestStatus.Success: return UiLocale.T("DONE", "ВЫПОЛНЕН");
                    case EQuestStatus.AvailableForFinish: return UiLocale.T("READY", "К СДАЧЕ");
                    case EQuestStatus.Started: return UiLocale.T("ACTIVE", "АКТИВЕН");
                    case EQuestStatus.AvailableForStart: return UiLocale.T("AVAILABLE", "ДОСТУПЕН");
                    case EQuestStatus.Locked: return UiLocale.T("LOCKED", "НЕ ОТКРЫТ");
                    default: return UiLocale.T("NOT STARTED", "НЕ ВЗЯТ");
                }
            }

            if (entry.HasAchievement)
                return UiLocale.T("UNLOCKED", "ОТКРЫТО");

            return UiLocale.T("LOCKED", "ЗАКРЫТО");
        }

        private static void CollectTierLabels(TierRequirementConfig req, List<string> target)
        {
            if (req == null)
                return;

            if (req.Kills > 0) target.Add(UiLocale.T("Kills", "Убийства"));
            if (req.Headshots > 0) target.Add(UiLocale.T("Headshots", "В голову"));
            if (req.PmcKills > 0) target.Add(UiLocale.T("PMCs", "ЧВК"));
            if (req.BossKills > 0) target.Add(UiLocale.T("Bosses", "Боссы"));
        }

        private static float ComputeLabelWidth(IEnumerable<string> labels)
        {
            int maxChars = 0;
            if (labels != null)
            {
                foreach (string s in labels)
                {
                    if (!string.IsNullOrEmpty(s) && s.Length > maxChars)
                        maxChars = s.Length;
                }
            }
            if (maxChars <= 0)
                return 76f;

            return Mathf.Clamp(maxChars * 7.4f + 14f, 64f, 148f);
        }

        private void AddTierCounterBars(Transform parent, TierRequirementConfig req, int kills, int hs, int pmc, int boss, Color fillColor, bool dimmed, float labelWidth = 76f)
        {
            if (req == null)
                return;

            if (req.Kills > 0)
                AddProgressRow(parent, UiLocale.T("Kills", "Убийства"), kills, req.Kills, fillColor, dimmed, labelWidth);
            if (req.Headshots > 0)
                AddProgressRow(parent, UiLocale.T("Headshots", "В голову"), hs, req.Headshots, fillColor, dimmed, labelWidth);
            if (req.PmcKills > 0)
                AddProgressRow(parent, UiLocale.T("PMCs", "ЧВК"), pmc, req.PmcKills, fillColor, dimmed, labelWidth);
            if (req.BossKills > 0)
                AddProgressRow(parent, UiLocale.T("Bosses", "Боссы"), boss, req.BossKills, fillColor, dimmed, labelWidth);
        }

        private void AddProgressRow(Transform parent, string label, int current, int target, Color fillColor, bool dimmed, float labelWidth = 76f)
        {
            if (target <= 0)
                return;

            int clamped = Mathf.Clamp(current, 0, target);
            bool done = clamped >= target;
            float ratio = (float)clamped / target;

            Transform row = CreateHRow(parent, 6f, TextAnchor.MiddleLeft);
            LayoutElement rowLe = row.gameObject.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 16f;
            rowLe.minHeight = 16f;

            Color textCol = dimmed ? ColTextDim : (done ? ColGreenText : ColTextSub);
            TextMeshProUGUI lbl = CreateText("Lbl", row, label, 11.5f, textCol, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, wrap: false);
            LayoutElement lblLe = lbl.gameObject.AddComponent<LayoutElement>();
            lblLe.preferredWidth = labelWidth;
            lblLe.minWidth = labelWidth;

            GameObject trackGo = CreateUiObject("Track", row);
            LayoutElement trackLe = trackGo.AddComponent<LayoutElement>();
            trackLe.flexibleWidth = 1f;
            trackLe.preferredHeight = 6f;
            trackLe.minHeight = 6f;
            Image trackImg = trackGo.AddComponent<Image>();
            trackImg.sprite = TasksChallengesManager.WhiteSprite;
            trackImg.color = ColTrack;
            trackImg.raycastTarget = false;

            if (ratio > 0.001f)
            {
                GameObject fillGo = CreateUiObject("Fill", trackGo.transform);
                RectTransform fillRt = fillGo.GetComponent<RectTransform>();
                fillRt.anchorMin = new Vector2(0f, 0f);
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
                Image fillImg = fillGo.AddComponent<Image>();
                fillImg.sprite = TasksChallengesManager.WhiteSprite;
                Color c = done ? ColGreen : fillColor;
                if (dimmed)
                    c.a *= 0.45f;
                fillImg.color = c;
                fillImg.raycastTarget = false;
            }

            TextMeshProUGUI val = CreateText("Val", row, $"{clamped}/{target}", 11.5f, done ? ColGreenText : textCol, FontStyles.Bold, TextAlignmentOptions.MidlineRight, wrap: false);
            LayoutElement valLe = val.gameObject.AddComponent<LayoutElement>();
            valLe.preferredWidth = 60f;
            valLe.minWidth = 50f;
        }

        private Transform CreateCard(Transform parent, Color accentColor, float flexibleWidth, float minHeight, bool horizontalBody)
        {
            GameObject card = CreateUiObject("Card", parent);
            LayoutElement cardLe = card.AddComponent<LayoutElement>();
            cardLe.flexibleWidth = flexibleWidth;
            cardLe.minHeight = minHeight;

            Image bg = card.AddComponent<Image>();
            bg.sprite = TasksChallengesManager.WhiteSprite;
            bg.color = ColCardBg;
            bg.raycastTarget = false;

            GameObject frameGo = CreateUiObject("Frame", card.transform);
            StretchFull(frameGo.GetComponent<RectTransform>());
            Image frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = TasksChallengesManager.CardFrameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = ColCardFrame;
            frameImg.raycastTarget = false;

            GameObject accentGo = CreateUiObject("Accent", card.transform);
            RectTransform accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.offsetMin = new Vector2(0f, 1f);
            accentRt.offsetMax = new Vector2(4f, -1f);
            Image accentImg = accentGo.AddComponent<Image>();
            accentImg.sprite = TasksChallengesManager.WhiteSprite;
            accentImg.color = accentColor;
            accentImg.raycastTarget = false;

            GameObject bodyGo = CreateUiObject("Body", card.transform);
            RectTransform bodyRt = bodyGo.GetComponent<RectTransform>();
            StretchFull(bodyRt);

            if (horizontalBody)
            {
                HorizontalLayoutGroup hlg = bodyGo.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(14, 12, 8, 8);
                hlg.spacing = 10f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
            }
            else
            {
                VerticalLayoutGroup vlg = bodyGo.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(14, 12, 8, 8);
                vlg.spacing = 5f;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
            }

            // Mirror body preferred size to card root using a horizontal wrapper layout.
            HorizontalLayoutGroup outer = card.AddComponent<HorizontalLayoutGroup>();
            outer.padding = new RectOffset(0, 0, 0, 0);
            outer.childControlWidth = true;
            outer.childControlHeight = true;
            outer.childForceExpandWidth = true;
            outer.childForceExpandHeight = true;

            LayoutElement frameLe = frameGo.AddComponent<LayoutElement>();
            frameLe.ignoreLayout = true;
            LayoutElement accentLe = accentGo.AddComponent<LayoutElement>();
            accentLe.ignoreLayout = true;

            return bodyGo.transform;
        }

        private void AddThumbnail(Transform parent, string presetId, Color fallbackColor, Texture2D directTex, float aspect, float size)
        {
            GameObject slot = CreateUiObject("ThumbSlot", parent);
            LayoutElement le = slot.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;

            Image bg = slot.AddComponent<Image>();
            bg.sprite = TasksChallengesManager.WhiteSprite;
            bg.color = ColTrack;
            bg.raycastTarget = false;

            GameObject imgGo = CreateUiObject("Thumb", slot.transform);
            RectTransform imgRt = imgGo.GetComponent<RectTransform>();
            if (Mathf.Abs(aspect - 1f) > 0.05f)
            {
                float w = aspect >= 1f ? size - 2f : (size - 2f) * aspect;
                float h = aspect >= 1f ? (size - 2f) / aspect : size - 2f;
                imgRt.anchorMin = new Vector2(0.5f, 0.5f);
                imgRt.anchorMax = new Vector2(0.5f, 0.5f);
                imgRt.sizeDelta = new Vector2(w, h);
            }
            else
            {
                StretchFull(imgRt, 1f, 1f, 1f, 1f);
            }

            RawImage raw = imgGo.AddComponent<RawImage>();
            raw.raycastTarget = false;

            Texture2D tex = directTex;
            if (tex == null && !string.IsNullOrEmpty(presetId))
                tex = Plugin.Instance?.Catalog?.GetThumbnail(presetId);

            if (tex != null)
            {
                raw.texture = tex;
                raw.color = Color.white;
            }
            else
            {
                raw.texture = TasksChallengesManager.WhiteSprite.texture;
                raw.color = fallbackColor;
                if (!string.IsNullOrEmpty(presetId))
                    _pendingThumbs.Add(new PendingThumb { Image = raw, PresetId = presetId });
            }

            GameObject frameGo = CreateUiObject("ThumbFrame", slot.transform);
            StretchFull(frameGo.GetComponent<RectTransform>());
            Image frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = TasksChallengesManager.CardFrameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = ColCardFrame;
            frameImg.raycastTarget = false;
        }

        private enum PillKind
        {
            Locked,
            Active,
            Unlocked,
            Platinum
        }

        private void AddStatusPill(Transform parent, string text, PillKind kind)
        {
            Color bgCol, frameCol, txtCol;
            switch (kind)
            {
                case PillKind.Unlocked:
                    bgCol = ColGreenBg;
                    frameCol = ColGreenFrame;
                    txtCol = ColGreenText;
                    break;
                case PillKind.Active:
                    bgCol = ColAmberBg;
                    frameCol = ColAmberFrame;
                    txtCol = ColGoldBright;
                    break;
                case PillKind.Platinum:
                    bgCol = Hex("#222B36");
                    frameCol = Hex("#637994");
                    txtCol = ColPlatinumBright;
                    break;
                default:
                    bgCol = ColIdleBg;
                    frameCol = ColIdleFrame;
                    txtCol = ColTextMuted;
                    break;
            }

            GameObject pill = CreateUiObject("Pill", parent);
            Image bg = pill.AddComponent<Image>();
            bg.sprite = TasksChallengesManager.WhiteSprite;
            bg.color = bgCol;
            bg.raycastTarget = false;

            HorizontalLayoutGroup hlg = pill.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 2, 2);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject frameGo = CreateUiObject("Frame", pill.transform);
            StretchFull(frameGo.GetComponent<RectTransform>());
            Image frameImg = frameGo.AddComponent<Image>();
            frameImg.sprite = TasksChallengesManager.CardFrameSprite;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = frameCol;
            frameImg.raycastTarget = false;
            LayoutElement frameLe = frameGo.AddComponent<LayoutElement>();
            frameLe.ignoreLayout = true;

            TextMeshProUGUI lbl = CreateText("Txt", pill.transform, text, 10.5f, txtCol, FontStyles.Bold, TextAlignmentOptions.Center, wrap: false);
            LayoutElement le = pill.AddComponent<LayoutElement>();
            le.preferredHeight = 20f;
            le.minHeight = 20f;
            le.flexibleWidth = 0f;
            lbl.margin = Vector4.zero;
        }

        private void AddSectionHeader(Transform parent, string title)
        {
            GameObject hdr = CreateUiObject("SectionHeader", parent);
            LayoutElement le = hdr.AddComponent<LayoutElement>();
            le.preferredHeight = 24f;
            le.minHeight = 24f;

            VerticalLayoutGroup vlg = hdr.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(2, 0, 6, 0);
            vlg.spacing = 3f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateText("Label", hdr.transform, title, 12.5f, ColTextMuted, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, wrap: false);
            AddDivider(hdr.transform);
        }

        private void AddDivider(Transform parent)
        {
            GameObject div = CreateUiObject("Divider", parent);
            LayoutElement le = div.AddComponent<LayoutElement>();
            le.preferredHeight = 1f;
            le.minHeight = 1f;
            Image img = div.AddComponent<Image>();
            img.sprite = TasksChallengesManager.WhiteSprite;
            img.color = ColDivider;
            img.raycastTarget = false;
        }

        private void AddVerticalRule(Transform parent, float height)
        {
            GameObject rule = CreateUiObject("VRule", parent);
            LayoutElement le = rule.AddComponent<LayoutElement>();
            le.minWidth = 2f;
            le.preferredWidth = 2f;
            le.flexibleWidth = 0f;
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 1f;
            Image img = rule.AddComponent<Image>();
            img.sprite = TasksChallengesManager.WhiteSprite;
            img.color = ColDivider;
            img.raycastTarget = false;
        }

        private void AddEmptyMessage(Transform parent, string message)
        {
            TextMeshProUGUI txt = CreateText("Empty", parent, message, 13f, ColTextMuted, FontStyles.Italic, TextAlignmentOptions.Center, wrap: true);
            LayoutElement le = txt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 40f;
        }

        private static GameObject CreateTwoColRow(Transform parent)
        {
            GameObject row = CreateUiObject("TwoColRow", parent);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return row;
        }

        private static Transform CreateHRow(Transform parent, float spacing, TextAnchor align)
        {
            GameObject go = CreateUiObject("HRow", parent);
            HorizontalLayoutGroup hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = align;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            return go.transform;
        }

        private static Transform CreateVCol(Transform parent, float spacing, float flexibleWidth, bool zeroPreferredWidth = false)
        {
            GameObject go = CreateUiObject("VCol", parent);
            VerticalLayoutGroup vlg = go.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            if (flexibleWidth > 0f)
            {
                LayoutElement le = go.AddComponent<LayoutElement>();
                le.flexibleWidth = flexibleWidth;
                le.minWidth = 0f;
                if (zeroPreferredWidth)
                    le.preferredWidth = 0f;
            }
            return go.transform;
        }

        private static void AddSpacer(Transform parent, float flexibleWidth)
        {
            GameObject go = CreateUiObject("Spacer", parent);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = flexibleWidth;
        }

        private TextMeshProUGUI CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            FontStyles style,
            TextAlignmentOptions alignment,
            bool wrap)
        {
            GameObject go = CreateUiObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null)
                tmp.font = _font;
            if (_fontMaterial != null)
                tmp.fontSharedMaterial = _fontMaterial;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.layer = parent != null ? parent.gameObject.layer : 5;
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return go;
        }

        private static void StretchFull(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(0.5f, 0.5f, 0.5f, alpha);
        }
    }
}
