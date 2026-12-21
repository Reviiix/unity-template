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
using UnityTemplate.Localisation;
using UnityTemplate.Progression;
using UnityTemplate.Theming;
using UnityTemplate.UserInterface.Kit;
using UnityTemplate.Utilities;

namespace UnityTemplate.UserInterface.MainMenus.StageSelection
{
    /// <summary>The stage selection screen: one map per area (stage group) with paths between its stages, running across the screen in landscape and down it in portrait. A marker walks along the open paths (round their bends) to the tapped stage; tapping the stage it stands on, or PLAY, starts it. On maps that hide locked stages, each path opened since an area last showed draws itself out to its stage the next time that area shows (in the same session; after a restart the map simply shows its current state). PREV and NEXT change area.</summary>
    public class StageSelectionMenu : MenuBase
    {
        private const float HopSeconds = 0.22f;
        private const float RevealDelaySeconds = 0.3f;
        private const float RevealSeconds = 0.45f;
        private const float PopSeconds = 0.25f;
        private const float MarkerGap = 12f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static readonly bool CanJumpToUnreachableStages = true;
#else
        private static readonly bool CanJumpToUnreachableStages = false;
#endif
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
        private Sequence reveal;
        private ProgressService progress;
        private SaveService saveService;
        private ThemeService theme;
        private AccessibilityService accessibility;
        private StageLoader stageLoader;
        private LocalisationService localisation;

        /// <summary>Stops listening for RESET ALL, theme and language changes, and releases the stage item prefab and any generated maps when the menu is destroyed.</summary>
        private void OnDestroy()
        {
            if (saveService != null) saveService.DataLoaded -= OnDataLoaded;
            if (theme != null) theme.Changed -= RefreshStageButtons;
            if (localisation != null) localisation.Changed -= RefreshTexts;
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
            localisation = ServiceLocator.Get<LocalisationService>();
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
            localisation.Changed += RefreshTexts;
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
            LayoutPage(pages[currentGroup]);
            RefreshMap(true);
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
                    map = StageMap.CreateStraightLine(string.Empty, catalogue.GetStageCount(group));
                }
                var root = (RectTransform)Instantiate(levelItemParent, levelItemParent.parent);
                root.name = labelBuilder.Clear().Append("GRP_Area").Append(group).ToString();
                var page = new AreaPage(group, map, isMapGenerated, root);
                BuildPaths(page);
                BuildNodes(page, itemPrefab);
                page.CurrentNode = group == continueGroup && map.TryGetNodeForStage(continueStage, out var node) ? node : map.FindStartNode();
                pages[group] = page;
            }

            if (pages.Length > 0)
            {
                marker.SetParent(pages[0].Root, false);
            }
            Destroy(levelItemParent.gameObject);
            RefreshMap(false);
        }

        /// <summary>Adds a rounded line under the nodes for every path on the area's map, through either exit: one line piece per straight stretch between its bends.</summary>
        private void BuildPaths(AreaPage page)
        {
            var layer = new GameObject("GRP_Paths", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(page.Root, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            var links = new System.Collections.Generic.List<MapLink>();
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                AddLinks(page, layer, links, node, StageExit.Normal);
                AddLinks(page, layer, links, node, StageExit.Secret);
            }
            page.Links = links.ToArray();
        }

        /// <summary>Adds the line pieces for each path leaving a node through one exit.</summary>
        private void AddLinks(AreaPage page, Transform layer, System.Collections.Generic.List<MapLink> links, int node, StageExit exit)
        {
            foreach (var next in page.Map.GetNext(node, exit))
            {
                var bends = page.Map.GetBends(node, next);
                var pieces = new Image[bends.Count + 1];
                for (var i = 0; i < pieces.Length; i++)
                {
                    var line = new GameObject("IMG_Path", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    line.transform.SetParent(layer, false);
                    line.sprite = pathSprite;
                    line.type = Image.Type.Sliced;
                    line.pixelsPerUnitMultiplier = 64f / (pathThickness * 0.5f);
                    line.raycastTarget = false;
                    line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0, 1);
                    line.rectTransform.pivot = new Vector2(0, 0.5f);
                    pieces[i] = line;
                }
                links.Add(new MapLink(node, next, pieces, new Vector2[pieces.Length + 1]));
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
            page.IsNodeShown = new bool[page.Map.NodeCount];
            Array.Fill(page.IsNodeShown, true);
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
            foreach (var link in page.Links)
            {
                var bends = page.Map.GetBends(link.From, link.To);
                link.Points[0] = page.NodePositions[link.From];
                for (var i = 0; i < bends.Count; i++)
                {
                    link.Points[i + 1] = StageMapLayout.NodePoint(bends[i], size, nodeSize, MarkerSpace, isPortrait);
                }
                link.Points[link.Points.Length - 1] = page.NodePositions[link.To];
                DrawLink(link);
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

        /// <summary>Recolours paths and stage buttons after a theme change, leaving what is shown (and any reveal still to play) alone.</summary>
        private void RefreshStageButtons()
        {
            foreach (var page in pages)
            {
                ShowStageStates(page);
            }
        }

        /// <summary>Brings every area's map up to date with progress. With animate (when the menu shows), stages and paths that opened since an area last showed are revealed in turn: now on the area on screen, and on any other area when it is next shown. Without it everything snaps to its state, as at start-up and after RESET ALL.</summary>
        private void RefreshMap(bool animate)
        {
            reveal?.Kill(true);
            reveal = null;
            foreach (var page in pages)
            {
                if (animate && page.Group != currentGroup)
                {
                    ShowStageStates(page);
                    page.HasPendingReveal = true;
                    continue;
                }
                RefreshPage(page, animate);
            }
            UpdateMarker();
            UpdatePlayButton();
        }

        /// <summary>Shows each stage button's locked state and rating and colours the paths: open ones lead on from a stage finished through their exit. Open paths are drawn over locked ones where they share a stretch.</summary>
        private void ShowStageStates(AreaPage page)
        {
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                var stage = page.Map.GetStage(node);
                page.Items[node].SetSelectable(CanSelect(page.Group, stage));
                page.Items[node].ShowRating(progress.GetRating(page.Group, stage));
            }
            foreach (var link in page.Links)
            {
                var isOpen = IsLinkOpen(page, link.From, link.To);
                var colour = theme.Get(isOpen ? openPath : lockedPath);
                foreach (var piece in link.Pieces)
                {
                    piece.color = colour;
                    if (isOpen)
                    {
                        piece.transform.SetAsLastSibling();
                    }
                }
            }
        }

        /// <summary>Shows or hides one area's stages and paths for maps that hide locked ones, revealing newly opened ones in turn when animate is set.</summary>
        private void RefreshPage(AreaPage page, bool animate)
        {
            page.HasPendingReveal = false;
            ShowStageStates(page);
            foreach (var link in page.Links)
            {
                var isShown = !page.Map.HideLockedStages || IsLinkOpen(page, link.From, link.To);
                if (isShown && !link.IsShown && animate)
                {
                    QueueReveal(page, link);
                    continue;
                }
                link.IsShown = isShown;
                link.Reveal = isShown ? 1f : 0f;
                DrawLink(link);
            }
            for (var node = 0; node < page.Map.NodeCount; node++)
            {
                var isShown = IsNodeShown(page, node);
                if (isShown == page.IsNodeShown[node])
                {
                    continue;
                }
                if (isShown && animate)
                {
                    QueuePop(page, node);
                    continue;
                }
                ShowNode(page, node, isShown);
            }
        }

        /// <summary>Adds a path drawing itself out from its first stage to the reveal sequence, then pops in its second stage if that is newly shown too.</summary>
        private void QueueReveal(AreaPage page, MapLink link)
        {
            StartReveal();
            link.IsShown = true;
            link.Reveal = 0f;
            DrawLink(link);
            reveal.Append(DOTween.To(() => link.Reveal, value =>
            {
                link.Reveal = value;
                DrawLink(link);
            }, 1f, accessibility.MotionSeconds(RevealSeconds)).SetEase(Ease.Linear));
            if (!page.IsNodeShown[link.To] && IsNodeShown(page, link.To))
            {
                QueuePop(page, link.To);
            }
        }

        /// <summary>Adds a stage growing into view to the reveal sequence.</summary>
        private void QueuePop(AreaPage page, int node)
        {
            if (page.IsNodeShown[node])
            {
                return;
            }
            StartReveal();
            ShowNode(page, node, true);
            var item = page.Items[node].transform;
            item.localScale = Vector3.zero;
            reveal.Append(item.DOScale(1f, accessibility.MotionSeconds(PopSeconds)).SetEase(Ease.OutBack));
        }

        /// <summary>Starts the reveal sequence on first use, after a short pause so the menu has appeared.</summary>
        private void StartReveal()
        {
            if (reveal != null)
            {
                return;
            }
            reveal = DOTween.Sequence().SetLink(gameObject).AppendInterval(accessibility.MotionSeconds(RevealDelaySeconds));
        }

        /// <summary>Shows or hides a stage button, keeping its full size when shown.</summary>
        private static void ShowNode(AreaPage page, int node, bool isShown)
        {
            page.IsNodeShown[node] = isShown;
            var item = page.Items[node];
            item.gameObject.SetActive(isShown);
            item.transform.localScale = Vector3.one;
        }

        /// <summary>Lays a path's pieces along its points, drawing only the first part of it while it is being revealed.</summary>
        private void DrawLink(MapLink link)
        {
            var total = 0f;
            for (var i = 0; i < link.Pieces.Length; i++)
            {
                total += Vector2.Distance(link.Points[i], link.Points[i + 1]);
            }
            var remaining = total * link.Reveal;
            for (var i = 0; i < link.Pieces.Length; i++)
            {
                var start = link.Points[i];
                var delta = link.Points[i + 1] - start;
                var length = Mathf.Min(delta.magnitude, remaining);
                remaining -= length;
                var piece = link.Pieces[i];
                piece.enabled = length > 0f;
                piece.rectTransform.anchoredPosition = start;
                piece.rectTransform.sizeDelta = new Vector2(length, pathThickness);
                piece.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
        }

        /// <summary>True when the path between two nodes is open: its first stage was finished through the path's exit, or completed at all on an area without a map (which unlocks in order), or the catalogue unlocks everything.</summary>
        private bool IsLinkOpen(AreaPage page, int from, int to)
        {
            if (progress.Catalogue.AllStagesUnlocked)
            {
                return true;
            }
            if (page.IsMapGenerated)
            {
                return progress.GetRating(page.Group, page.Map.GetStage(from)) > 0;
            }
            return page.Map.IsPathOpen(from, to, (node, exit) => progress.HasTakenExit(page.Group, page.Map.GetStage(node), exit));
        }

        /// <summary>True when a stage shows on its map: always on maps that show locked stages, otherwise once it is unlocked or completed. An area's start stage always shows, faded while the area is locked, so a locked area isn't empty.</summary>
        private bool IsNodeShown(AreaPage page, int node)
        {
            var stage = page.Map.GetStage(node);
            return !page.Map.HideLockedStages || page.Map.IsStartNode(node) || progress.IsUnlocked(page.Group, stage) || progress.GetRating(page.Group, stage) > 0;
        }

        /// <summary>After RESET ALL, moves every marker back to its area's start or CONTINUE stage and refreshes the buttons.</summary>
        private void OnDataLoaded()
        {
            walk?.Kill();
            reveal?.Kill(true);
            var (continueGroup, continueStage) = progress.GetContinueStage();
            foreach (var page in pages)
            {
                page.CurrentNode = page.Group == continueGroup && page.Map.TryGetNodeForStage(continueStage, out var node) ? node : page.Map.FindStartNode();
            }
            RefreshMap(false);
            if (pages.Length > 0)
            {
                LayoutPage(pages[currentGroup]);
            }
        }

        /// <summary>Starts the stage under the marker if it is tapped again, otherwise walks the marker there along open paths, round their bends. A stage it can't walk to is ignored, except in the Editor and development builds, where the marker jumps there for testing.</summary>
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
            var start = page.CurrentNode;
            var path = page.Map.FindPath(start, node, (from, to) => IsLinkOpen(page, from, to));
            if (path.Count == 0 && !CanJumpToUnreachableStages)
            {
                return;
            }
            var hopSeconds = accessibility.MotionSeconds(HopSeconds);
            walk = DOTween.Sequence().SetLink(gameObject);
            if (path.Count == 0)
            {
                AppendStep(MarkerPosition(page, node), hopSeconds);
            }
            var previous = start;
            foreach (var step in path)
            {
                AppendHop(page, previous, step, hopSeconds);
                previous = step;
            }
            walk.OnComplete(() =>
            {
                // DOTween still counts the walk as active inside its own OnComplete, which would leave PLAY off.
                walk = null;
                page.CurrentNode = node;
                marker.anchoredPosition = MarkerPosition(page, node);
                UpdatePlayButton();
            });
            UpdatePlayButton();
            ScrollTo(page, node);
        }

        /// <summary>Adds one hop between neighbouring stages to the walk, following the path's bends (backwards when walking against the path); the hop takes the same time however many bends it has.</summary>
        private void AppendHop(AreaPage page, int from, int to, float hopSeconds)
        {
            var link = FindLink(page, from, to);
            var isForward = link.From == from;
            var length = 0f;
            for (var i = 0; i < link.Pieces.Length; i++)
            {
                length += Vector2.Distance(link.Points[i], link.Points[i + 1]);
            }
            for (var i = 1; i < link.Points.Length; i++)
            {
                var pointIndex = isForward ? i : link.Points.Length - 1 - i;
                var pieceLength = Vector2.Distance(link.Points[isForward ? i - 1 : pointIndex + 1], link.Points[pointIndex]);
                var seconds = length > 0f ? hopSeconds * pieceLength / length : hopSeconds;
                AppendStep(link.Points[pointIndex] + MarkerOffset, seconds);
            }
        }

        /// <summary>Adds one straight move of the marker to the walk.</summary>
        private void AppendStep(Vector2 target, float seconds)
        {
            walk.Append(DOTween.To(() => marker.anchoredPosition, position => marker.anchoredPosition = position, target, seconds).SetEase(Ease.Linear));
        }

        /// <summary>Returns the path between two neighbouring nodes, whichever way it runs.</summary>
        private static MapLink FindLink(AreaPage page, int first, int second)
        {
            foreach (var link in page.Links)
            {
                if ((link.From == first && link.To == second) || (link.From == second && link.To == first))
                {
                    return link;
                }
            }
            throw new ArgumentException("No path joins nodes " + first + " and " + second + ".");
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
            playLabel.SetText(localisation.Get(TextKeys.PlayStage, stageName));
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

        /// <summary>Hides the marker while the stage it stands on is hidden (until its reveal), so it never floats over an empty spot.</summary>
        private void UpdateMarker()
        {
            if (pages.Length > 0)
            {
                var page = pages[currentGroup];
                marker.gameObject.SetActive(page.IsNodeShown[page.CurrentNode]);
            }
        }

        /// <summary>Shows one area's map (wrapping around), with the marker on its current stage, and plays any reveal waiting for it.</summary>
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
            if (page.HasPendingReveal)
            {
                reveal?.Kill(true);
                reveal = null;
                RefreshPage(page, true);
            }
            UpdateMarker();
            ScrollTo(page, page.CurrentNode);
            title.SetText(AreaTitle(page));
            UpdatePlayButton();
        }

        /// <summary>Rewrites the area title and the PLAY label in the newly selected language.</summary>
        private void RefreshTexts()
        {
            if (pages.Length == 0)
            {
                return;
            }
            title.SetText(AreaTitle(pages[currentGroup]));
            UpdatePlayButton();
        }

        /// <summary>Returns the title for an area in the selected language: its map's name in capitals, AREA and its number for a generated map, else STAGE SELECTION.</summary>
        private string AreaTitle(AreaPage page)
        {
            if (!string.IsNullOrWhiteSpace(page.Map.AreaNameKey))
            {
                return localisation.Get(page.Map.AreaNameKey).ToUpper(localisation.Language.Identifier.CultureInfo);
            }
            return page.IsMapGenerated ? localisation.Get(TextKeys.AreaNumber, page.Group + 1) : localisation.Get(TextKeys.StageSelectionTitle);
        }

        /// <summary>Returns the area to open on: the one holding the CONTINUE stage.</summary>
        private int StartGroup()
        {
            return progress.GetContinueStage().Group;
        }

        /// <summary>Returns where the marker stands for a node: just above its stage button.</summary>
        private Vector2 MarkerPosition(AreaPage page, int node)
        {
            return page.NodePositions[node] + MarkerOffset;
        }

        private Vector2 MarkerOffset => Vector2.up * (nodeSize * 0.5f + MarkerGap + marker.rect.height * marker.pivot.y);

        private float MarkerSpace => MarkerGap + marker.rect.height;

        /// <summary>Returns a stage's display name, or "group-stage" when it has none.</summary>
        private string StageName(int group, int stage)
        {
            return progress.Catalogue.GetStageName(group, stage) ?? labelBuilder.Clear().Append(group).Append('-').Append(stage).ToString();
        }

        /// <summary>Returns whether a stage button is tappable: it needs a scene and, outside development builds, must be unlocked. Maps that hide locked stages still hide them in development builds; tick All Stages Unlocked on the catalogue to try every stage.</summary>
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
            public MapLink[] Links { get; set; }
            public bool[] IsNodeShown { get; set; }
            public Vector2[] NodePositions { get; set; }
            public int CurrentNode { get; set; }
            public bool HasPendingReveal { get; set; }
        }

        /// <summary>One path on a map page: the nodes it joins in the map's direction, its line pieces and the points they run between (the two stages and its bends), and how much of it is drawn.</summary>
        private sealed class MapLink
        {
            public MapLink(int from, int to, Image[] pieces, Vector2[] points)
            {
                From = from;
                To = to;
                Pieces = pieces;
                Points = points;
            }

            public int From { get; }
            public int To { get; }
            public Image[] Pieces { get; }
            public Vector2[] Points { get; }
            public bool IsShown { get; set; }
            public float Reveal { get; set; }
        }
    }
}
