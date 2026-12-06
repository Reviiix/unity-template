using System;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using UnityTemplate.Accessibility;
using UnityTemplate.Core;
using UnityTemplate.Progression;
using UnityTemplate.Theming;
using UnityTemplate.UserInterface.Kit;
using UnityTemplate.Utilities;

namespace UnityTemplate.UserInterface.MainMenus.StageSelection
{
    /// <summary>The stage selection screen: one map per area (stage group) with paths between its stages, running across the screen in landscape and down it in portrait. A marker walks along the paths to the tapped stage; tapping the stage it stands on, or PLAY, starts it. PREV and NEXT change area.</summary>
    public class StageSelectionMenu : MenuBase
    {
        private const float HopSeconds = 0.22f;
        private const float MarkerGap = 12f;
        private const string DefaultTitle = "STAGE SELECTION";
        private const string PlayText = "PLAY ";
        [SerializeField] private Button nextLevelGroupButton;
        [SerializeField] private Button previousLevelGroupButton;
        [Tooltip("The scroll content, used as the template for each area's map page.")]
        [SerializeField] private Transform levelItemParent;
        [SerializeField] private ScrollRect levelScroller;
        [SerializeField] private AssetReferenceGameObject stageItemPrefab;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Button playButton;
        [SerializeField] private TMP_Text playLabel;
        [SerializeField] private RectTransform marker;
        [SerializeField] private Sprite pathSprite;
        [SerializeField] private float nodeSize = 112f;
        [SerializeField] private float pathThickness = 14f;
        [SerializeField] private ThemeColour openPath = ThemeColour.Accent;
        [SerializeField] private ThemeColour lockedPath = ThemeColour.Border;
        private readonly StringBuilder labelBuilder = new();
        private AsyncOperationHandle<GameObject> stageItemHandle;
        private AreaPage[] pages = Array.Empty<AreaPage>();
        private int currentGroup;
        private bool isPortraitLayout;
        private Sequence walk;
        private ProgressService progress;
        private SaveService saveService;
        private ThemeService theme;
        private AccessibilityService accessibility;
        private StageLoader stageLoader;

        /// <summary>Stops listening for RESET ALL and theme changes, and releases the stage item prefab and any generated maps when the menu is destroyed.</summary>
        private void OnDestroy()
        {
            if (saveService != null) saveService.DataLoaded -= OnDataLoaded;
            if (theme != null) theme.Changed -= RefreshStageButtons;
            foreach (var page in pages)
            {
                if (page.IsMapGenerated)
                {
                    Destroy(page.Map);
                }
            }
            if (stageItemHandle.IsValid()) Addressables.Release(stageItemHandle);
        }

        /// <summary>Lays the shown map out again when the screen size changes.</summary>
        private void OnRectTransformDimensionsChange()
        {
            if (pages.Length > 0)
            {
                LayoutPage(pages[currentGroup]);
            }
        }

        /// <summary>Builds one map page per area from the stage catalogue, then shows the first area.</summary>
        public async void Initialise()
        {
            progress = ServiceLocator.Get<ProgressService>();
            saveService = ServiceLocator.Get<SaveService>();
            theme = ServiceLocator.Get<ThemeService>();
            accessibility = ServiceLocator.Get<AccessibilityService>();
            stageLoader = ServiceLocator.Get<StageLoader>();
            try
            {
                stageItemHandle = Addressables.LoadAssetAsync<GameObject>(stageItemPrefab);
                var itemPrefab = await stageItemHandle.ToAwaitable();
                if (this == null) return;
                if (stageItemHandle.Status != AsyncOperationStatus.Succeeded || itemPrefab == null)
                {
                    Debug.LogError("The stage item prefab could not be loaded; the stage selection menu stays empty. " + stageItemHandle.OperationException);
                    return;
                }
                BuildPages(itemPrefab);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return;
            }

            saveService.DataLoaded += OnDataLoaded;
            theme.Changed += RefreshStageButtons;
            nextLevelGroupButton.onClick.AddListener(() => ShowGroup(currentGroup + 1));
            previousLevelGroupButton.onClick.AddListener(() => ShowGroup(currentGroup - 1));
            playButton.onClick.AddListener(PlayCurrentStage);
            ShowGroup(StartGroup());
        }

        /// <summary>Shows the menu with up-to-date unlocks, ratings and paths, which change when a stage is played.</summary>
        public override void Show()
        {
            base.Show();
            if (pages.Length == 0)
            {
                return;
            }
            RefreshStageButtons();
            LayoutPage(pages[currentGroup]);
        }

        /// <summary>Creates a map page per area: a path image per link and a stage button per node; areas without a StageMap get a straight line.</summary>
        private void BuildPages(GameObject itemPrefab)
        {
            var catalogue = progress.Catalogue;
            var (continueGroup, continueStage) = progress.GetContinueStage();
            pages = new AreaPage[catalogue.GroupCount];
            marker.SetParent(levelItemParent.parent, false);
            for (var group = 0; group < catalogue.GroupCount; group++)
            {
                var map = catalogue.GetMap(group);
                var isMapGenerated = map == null;
                if (isMapGenerated)
                {
                    map = StageMap.CreateStraightLine(labelBuilder.Clear().Append("AREA ").Append(group + 1).ToString(), catalogue.GetStageCount(group));
                }
                var root = (RectTransform)Instantiate(levelItemParent, levelItemParent.parent);
                root.name = labelBuilder.Clear().Append("GRP_Area").Append(group).ToString();
                var page = new AreaPage(group, map, isMapGenerated, root);
                BuildPaths(page);
                BuildNodes(page, itemPrefab);
                page.CurrentNode = group == continueGroup && map.TryGetNodeForStage(continueStage, out var node) ? node : 0;
                pages[group] = page;
            }

            if (pages.Length > 0)
            {
                marker.SetParent(pages[0].Root, false);
            }
            Destroy(levelItemParent.gameObject);
            RefreshStageButtons();
        }

        /// <summary>Adds a rounded line under the nodes for every path on the area's map.</summary>
        private void BuildPaths(AreaPage page)
        {
            var layer = new GameObject("GRP_Paths", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page.Root, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            var linkCount = 0;
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                linkCount += page.Map.GetNext(node).Count;
            }
            page.Links = new (int From, int To, Image Line)[linkCount];
            var index = 0;
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                foreach (var next in page.Map.GetNext(node))
                {
                    var line = new GameObject("IMG_Path", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    line.transform.SetParent(layer, false);
                    line.sprite = pathSprite;
                    line.type = Image.Type.Sliced;
                    line.pixelsPerUnitMultiplier = 64f / (pathThickness * 0.5f);
                    line.raycastTarget = false;
                    line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0, 1);
                    line.rectTransform.pivot = new Vector2(0, 0.5f);
                    page.Links[index++] = (node, next, line);
                }
            }
        }

        /// <summary>Adds a labelled stage button for every node; tapping it walks there, or starts the stage when the marker is already on it.</summary>
        private void BuildNodes(AreaPage page, GameObject itemPrefab)
        {
            var catalogue = progress.Catalogue;
            page.Items = new StageListItem[page.Map.NodeCount];
            page.NodePositions = new Vector2[page.Map.NodeCount];
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                var stage = page.Map.GetStage(node);
                var item = Instantiate(itemPrefab, page.Root).GetComponentInChildren<StageListItem>();
                var rect = (RectTransform)item.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(nodeSize, nodeSize);
                rect.localScale = Vector3.one;
                item.StageNameDisplay.SetText(StageName(page.Group, stage));
                var tappedNode = node;
                item.Button.onClick.AddListener(() => OnNodeTapped(page, tappedNode));
                page.Items[node] = item;
            }
        }

        /// <summary>Sizes the page to the map (scrolling sideways in landscape, or down in portrait, when longer than the screen) and places nodes, paths and the marker on it; after a rotation it scrolls back to the marker.</summary>
        private void LayoutPage(AreaPage page)
        {
            var viewport = levelScroller.viewport.rect.size;
            var isPortrait = ScreenShape.IsPortrait(viewport);
            var hasRotated = isPortrait != isPortraitLayout;
            isPortraitLayout = isPortrait;
            levelScroller.horizontal = !isPortrait;
            levelScroller.vertical = isPortrait;
            page.Root.anchorMin = Vector2.zero;
            page.Root.anchorMax = Vector2.one;
            page.Root.pivot = new Vector2(0, 1);
            page.Root.sizeDelta = StageMapLayout.PageOverflow(page.Map.Width, viewport, isPortrait);
            if (hasRotated)
            {
                levelScroller.StopMovement();
                page.Root.anchoredPosition = Vector2.zero;
            }
            else
            {
                page.Root.anchoredPosition = isPortrait ? new Vector2(0, page.Root.anchoredPosition.y) : new Vector2(page.Root.anchoredPosition.x, 0);
            }
            var size = page.Root.rect.size;
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                var point = StageMapLayout.NodePoint(page.Map.GetPosition(node), size, nodeSize, MarkerSpace, isPortrait);
                page.NodePositions[node] = point;
                ((RectTransform)page.Items[node].transform).anchoredPosition = point;
            }
            foreach (var (from, to, line) in page.Links)
            {
                var start = page.NodePositions[from];
                var delta = page.NodePositions[to] - start;
                line.rectTransform.anchoredPosition = start;
                line.rectTransform.sizeDelta = new Vector2(delta.magnitude, pathThickness);
                line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            if (marker.parent == page.Root && (walk == null || !walk.IsActive()))
            {
                marker.anchoredPosition = MarkerPosition(page, page.CurrentNode);
            }
            if (hasRotated)
            {
                ScrollTo(page, page.CurrentNode);
            }
        }

        /// <summary>Shows each stage button's locked state and rating and colours the paths that lead on from completed stages: at start-up, after RESET ALL, on a theme change and whenever the menu opens.</summary>
        private void RefreshStageButtons()
        {
            foreach (var page in pages)
            {
                for (var node = 0; node < page.Map.NodeCount; node++)
                {
                    var stage = page.Map.GetStage(node);
                    page.Items[node].SetSelectable(CanSelect(page.Group, stage));
                    page.Items[node].ShowRating(progress.GetRating(page.Group, stage));
                }
                foreach (var (from, _, line) in page.Links)
                {
                    line.color = theme.Get(progress.GetRating(page.Group, page.Map.GetStage(from)) > 0 ? openPath : lockedPath);
                }
            }
            UpdatePlayButton();
        }

        /// <summary>After RESET ALL, moves every marker back to its area's start or CONTINUE stage and refreshes the buttons.</summary>
        private void OnDataLoaded()
        {
            walk?.Kill();
            var (continueGroup, continueStage) = progress.GetContinueStage();
            foreach (var page in pages)
            {
                page.CurrentNode = page.Group == continueGroup && page.Map.TryGetNodeForStage(continueStage, out var node) ? node : 0;
            }
            RefreshStageButtons();
            if (pages.Length > 0)
            {
                LayoutPage(pages[currentGroup]);
            }
        }

        /// <summary>Starts the stage under the marker if it is tapped again, otherwise walks the marker there along the paths.</summary>
        private void OnNodeTapped(AreaPage page, int node)
        {
            if (walk != null && walk.IsActive())
            {
                return;
            }
            if (node == page.CurrentNode)
            {
                PlayCurrentStage();
                return;
            }
            var path = page.Map.FindPath(page.CurrentNode, node, step => CanSelect(page.Group, page.Map.GetStage(step)));
            if (path.Count == 0)
            {
                path.Add(node);
            }
            var hopSeconds = accessibility.MotionSeconds(HopSeconds);
            walk = DOTween.Sequence().SetLink(gameObject);
            foreach (var step in path)
            {
                var target = MarkerPosition(page, step);
                walk.Append(DOTween.To(() => marker.anchoredPosition, position => marker.anchoredPosition = position, target, hopSeconds).SetEase(Ease.InOutSine));
            }
            walk.OnComplete(() =>
            {
                // A sequence still reports IsActive() inside its own OnComplete, so clear it first or PLAY stays disabled.
                walk = null;
                page.CurrentNode = node;
                UpdatePlayButton();
            });
            UpdatePlayButton();
            ScrollTo(page, node);
        }

        /// <summary>Loads the stage under the marker, if it can be played.</summary>
        private void PlayCurrentStage()
        {
            if (pages.Length == 0)
            {
                return;
            }
            var page = pages[currentGroup];
            var stage = page.Map.GetStage(page.CurrentNode);
            if (CanSelect(page.Group, stage))
            {
                stageLoader.LoadStage(page.Group, stage);
            }
        }

        /// <summary>Labels PLAY with the stage under the marker and enables it when that stage can be played and the marker isn't walking.</summary>
        private void UpdatePlayButton()
        {
            if (pages.Length == 0)
            {
                playButton.interactable = false;
                return;
            }
            var page = pages[currentGroup];
            var stage = page.Map.GetStage(page.CurrentNode);
            var isWalking = walk != null && walk.IsActive();
            playButton.interactable = !isWalking && CanSelect(page.Group, stage);
            var stageName = StageName(page.Group, stage);
            playLabel.SetText(labelBuilder.Clear().Append(PlayText).Append(stageName));
        }

        /// <summary>Scrolls a map longer than the screen so a node is in the middle of the screen where possible. Sets the page's position directly: the ScrollRect's normalised position reads stale bounds in the frame the page is resized.</summary>
        private void ScrollTo(AreaPage page, int node)
        {
            var viewport = levelScroller.viewport.rect.size;
            var overflow = isPortraitLayout ? page.Root.rect.height - viewport.y : page.Root.rect.width - viewport.x;
            if (overflow <= 0)
            {
                return;
            }
            levelScroller.StopMovement();
            if (isPortraitLayout)
            {
                var centredDown = -page.NodePositions[node].y - viewport.y * 0.5f;
                page.Root.anchoredPosition = new Vector2(0, Mathf.Clamp(centredDown, 0, overflow));
                return;
            }
            var centred = page.NodePositions[node].x - viewport.x * 0.5f;
            page.Root.anchoredPosition = new Vector2(-Mathf.Clamp(centred, 0, overflow), 0);
        }

        /// <summary>Shows one area's map (wrapping around), with the marker on its current stage.</summary>
        private void ShowGroup(int group)
        {
            if (pages.Length == 0)
            {
                return;
            }
            walk?.Kill();
            currentGroup = (group % pages.Length + pages.Length) % pages.Length;
            for (var i = 0; i < pages.Length; i++)
            {
                pages[i].Root.gameObject.SetActive(i == currentGroup);
            }
            var page = pages[currentGroup];
            levelScroller.content = page.Root;
            levelScroller.StopMovement();
            marker.SetParent(page.Root, false);
            marker.SetAsLastSibling();
            LayoutPage(page);
            ScrollTo(page, page.CurrentNode);
            title.SetText(string.IsNullOrWhiteSpace(page.Map.AreaName) ? DefaultTitle : page.Map.AreaName.ToUpperInvariant());
            UpdatePlayButton();
        }

        /// <summary>Returns the area to open on: the one holding the CONTINUE stage.</summary>
        private int StartGroup()
        {
            return progress.GetContinueStage().Group;
        }

        /// <summary>Returns where the marker stands for a node: just above its stage button.</summary>
        private Vector2 MarkerPosition(AreaPage page, int node)
        {
            return page.NodePositions[node] + Vector2.up * (nodeSize * 0.5f + MarkerGap + marker.rect.height * marker.pivot.y);
        }

        private float MarkerSpace => MarkerGap + marker.rect.height;

        /// <summary>Returns a stage's display name, or "group-stage" when it has none.</summary>
        private string StageName(int group, int stage)
        {
            return progress.Catalogue.GetStageName(group, stage) ?? labelBuilder.Clear().Append(group).Append('-').Append(stage).ToString();
        }

        /// <summary>Returns whether a stage button is tappable: it needs a scene and, outside development builds, must be unlocked.</summary>
        private bool CanSelect(int group, int stage)
        {
            var catalogue = progress.Catalogue;
            if (stage < 0 || stage >= catalogue.GetStageCount(group) || !catalogue.HasScene(group, stage))
            {
                return false;
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return true;
#else
            return progress.IsUnlocked(group, stage);
#endif
        }

        /// <summary>One area's map page: its map, its stage buttons and paths, where each node sits and which node the marker is on.</summary>
        private sealed class AreaPage
        {
            public AreaPage(int group, StageMap map, bool isMapGenerated, RectTransform root)
            {
                Group = group;
                Map = map;
                IsMapGenerated = isMapGenerated;
                Root = root;
            }

            public int Group { get; }
            public StageMap Map { get; }
            public bool IsMapGenerated { get; }
            public RectTransform Root { get; }
            public StageListItem[] Items { get; set; }
            public (int From, int To, Image Line)[] Links { get; set; }
            public Vector2[] NodePositions { get; set; }
            public int CurrentNode { get; set; }
        }
    }
}
