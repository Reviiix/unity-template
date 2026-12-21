# Architecture

## Boot sequence

`Assets/Scenes/Initialisation.unity` is the only scene in the build list. Its `GlobalGameManagers` object holds `GameInitialiser`, which runs before every other script (`[DefaultExecutionOrder(-1000)]`).

`GameInitialiser.Awake` (synchronous, in this order):

1. Sets the target frame rate and initialises DOTween.
2. Creates `SaveService` and reads the cached Remote Config values (`RemoteConfiguration.LoadCachedConfiguration`).
3. Creates `LocalisationService` (which starts loading the saved or device language) and the other plain C# services, registers the saveable ones with `SaveService` and registers everything with `ServiceLocator`.
4. `SaveService.Load()` hands the save file (or a new game) to every service.
5. Initialises the scene services in order: `ObjectPooler` (prewarms pools), `AudioManager` (takes pooled audio sources, wires click sounds), `UserInterfaceManager` (wires menus).
6. Counts the app open and starts the play-time clock.

Because all of this happens in `Awake`, every other component can resolve services in its own `Awake`/`OnEnable`.

`GameInitialiser.Start` (asynchronous) starts the background Remote Config fetch and analytics, and, once the language has loaded, runs the start-up popups. The SHARE USAGE DATA? question comes first, before anything else, if analytics is on and the player hasn't answered. Only once it is answered (or not needed) do the ads (with Apple's tracking prompt on iOS, and the answer as LevelPlay's GDPR consent and CCPA opt-out), the ad pass store and Play Games sign-in start. Then come the welcome popup until its one-off reward (1000 credits and 100 premium credits) is claimed, or otherwise the anniversary popup and then the daily bonus popup, one after another.

`OnApplicationPause(true)` and `OnApplicationQuit` save, because mobile operating systems kill backgrounded apps without warning.

`PersistObjects` keeps the `GlobalGameManagers` and `UserInterface` roots alive when a stage scene loads (stages load in Single mode).

## Services

| Service | Kind | Responsibility | Saves | Events |
|---|---|---|---|---|
| `SaveService` | C# | JSON save file, atomic writes, backup, reset | - | `DataLoaded` |
| `CreditsService` | C# | Credits and premium credits | balances | `BalanceChanged` |
| `FreeCreditsService` | C# | The Store's free credits: daily (once per calendar day) and hourly (once per interval); moving the clock back never pays early | last claim times | - |
| `AdsService` | C# | Rewarded ads through LevelPlay (Unity's ad mediation); off until `Assets/Settings/AdsSettings.asset` is enabled with keys; asks for App Tracking Transparency first on iOS; passes the SHARE USAGE DATA answer to LevelPlay as its GDPR consent and CCPA opt-out (`SetDataConsent`) | consent answer | `AvailabilityChanged`, `RewardPaid` |
| `AdPassService` | C# | The remove-ads pass (Unity IAP non-consumable): connects the store, fetches the product and past purchases, grants and confirms orders, restores on request; off until on sale in `AdsSettings` | via `AdsService` (`adsRemoved`) | `Changed` |
| `PlayGamesAchievements` | C# | Android only: signs in to Google Play Games and reports unlocked achievements that have a Google Play id; off until enabled on `GameInitialiser` | - | - |
| `ExperienceService` | C# | Experience and level (table precomputed once) | total experience | `ExperienceChanged`, `LevelChanged` |
| `ProgressService` | C# | Stage ratings, the exits each stage was finished through, unlocks, CONTINUE target, high score | ratings, exits, high score | `StageCompleted`, `ScoreSubmitted` |
| `EngagementService` | C# | App opens, play time, the welcome reward, daily bonus and streak, anniversaries | yes | - |
| `AchievementService` | C# | Permanent achievements; pays and announces every unlock, weekly ones included | unlocked ids | `AchievementUnlocked` |
| `WeeklyAchievementService` | C# | This week's achievements: chosen from the catalogue's weekly pool (by `ScheduledWeeklyAchievements` from the Remote Config schedule, topped up by `RotatingWeeklyAchievements`), the week's progress, and a fresh, all-locked set each Monday at midnight UTC (`AchievementWeeks`) | the week, its unlocks and progress | `WeekChanged` |
| `LocalisationService` | C# | The selected language (Unity Localization): picks the saved or device language, loads its Game table and fonts, gives code its texts (`Get`) and each text its language's font (`LanguageFont`) | language code | `Changed` |
| `AccessibilityService` | C# | Text size, bold text, high contrast, reduced motion; a new save starts from the device's settings | yes | `Changed` |
| `ScreenReaderService` | C# | VoiceOver and TalkBack: turns what is on screen into accessibility nodes while a screen reader is on | - | - |
| `AnalyticsService` | C# | Firebase Analytics events (screens, stages, scores, levels, achievements, currency), sent only after the player agrees to share usage data; ad-related consent always denied; switches Crashlytics crash reports on and off with the same answer (`CrashReporting`) | consent answer | `Changed` |
| `ThemeService` | C# | Light or dark theme and its colours, high-contrast palettes when that setting is on (see Look) | dark mode | `Changed` |
| `StageLoader` | C# | Fade, load a stage scene, fade back; tells analytics when stages start and end | - | - |
| `ObjectPooler` | MonoBehaviour | Pools of pre-instantiated prefabs (`PoolKey`) | - | - |
| `AudioManager` | MonoBehaviour | UI sounds, master volume and mute | volume, mute | `VolumeChanged` |
| `UserInterfaceManager` | MonoBehaviour | Menus, popups and queue, stage fade, Android back | - | - |
| `GameManager` | MonoBehaviour (stage scene) | Stage timer, score, pause | via ProgressService | - |

Rules:
- Plain C# services get their dependencies through their constructor from `GameInitialiser`; only MonoBehaviours call `ServiceLocator.Get<T>()`.
- Views subscribe to service events in `OnEnable` and unsubscribe in `OnDisable`, and refresh on `SaveService.DataLoaded` (RESET ALL).
- No mutable static state outside `ServiceLocator`; `ServiceLocator.Reset` runs before every play session.

## Saving

- `SaveData` holds primitive fields only (`JsonUtility`): no properties, dictionaries, `DateTime` or nested arrays. Dates are stored as ticks and days as day numbers.
- Each `ISaveable` service reads its fields in `Load(SaveData)` and writes them in `Save(SaveData)`.
- Writes go to `save.json.tmp` and are swapped in with `File.Replace`, which keeps the previous file as `save.json.backup`. An unreadable file falls back to the backup, then to a new game.
- Nothing is saved before the first load, so quitting during boot never overwrites progress with defaults.
- Change rules: add fields freely; never rename or retype one; for a change in meaning, bump `SaveData.CurrentVersion` and migrate in `SaveService`, or in the owning service's `Load` when only its own fields change (version 2's `stageExits` is filled in from the ratings by `ProgressService.Load` for older saves).
- RESET ALL (`SaveService.DeleteAll`) deletes the files, hands every service a new game and raises `DataLoaded` so views refresh; Settings then calls `GameInitialiser.Restart`, which destroys the boot objects and loads `Initialisation.unity` again, so the game starts as a first launch (welcome popup included). `DataLoaded` is still what the cheat page's RESET PLAYER relies on.

## User interface

- Each menu (`MainMenu`, `StageSelectionMenu`, `StatisticsMenu`, `SettingsMenu`, `StoreMenu`) is a `MenuBase` component on the root canvas of its own prefab in `Prefabs/UserInterface/Menus`. Every menu prefab is a variant of `Menu.prefab`, which holds the canvas set-up they share: overlay canvas, Scale With Screen Size at 1600×900 with Expand, and a graphic raycaster. Each variant overrides only what differs from the base, such as its name and whether its canvas starts enabled.
- `UserInterfaceManager` references the menu instances in `Initialisation.unity` and initialises them in a fixed order; showing a menu enables its canvas and hides the others.
- Popups derive from `PopUpWindow` and move through Hidden, Opening, Open and Closing. They slide in from the left with DOTween (`Ease.OutExpo`, 0.87 s, from `Screen.width * 2 + 500` units off-screen), which matches the original frame-based movement at 30 fps. On closing, the dimmed backdrop (each popup's `dimmedBackground`) fades out first (0.15 s) and only then does the panel slide away; the popup's transparent root keeps blocking taps until the slide ends.
- Three ways to close a popup, matching the original game: `CloseImmediately` (vanish with the menu whoosh; daily CLAIM, anniversary CLAIM), `CloseWithSlide` (slide out silently; every X button and the welcome CLAIM), `CloseWithSlide(playSound: true)` (confirmation YES/NO).
- Every popup prefab is a variant of `Prefabs/UserInterface/PopUps/PopUp.prefab`, the shared frame: a dimmed backdrop and a rounded surface-coloured panel with a title and a round close button. `ConfirmationPopUp.prefab` removes the title and close button (it shows its own question with NO and YES); like every popup, its backdrop dims and blocks taps on the menus behind it.
- Conditional popups are Addressable prefabs instantiated with `Addressables.InstantiateAsync` and released with `ReleaseInstance` after closing. The confirmation popup is an instance of `ConfirmationPopUp.prefab` in the scene and is reused.
- Canvas sort orders: background and the unused in-stage HUD 0, menus 1 (set on `Menu.prefab`), the unused pause and game-over screens 2 and 4, popups 5, confirmation, achievement toast and cheats 10, reward coins 15, notices 20, stage fade 100.
- `MenuRenderThrottle` saves battery in the menus: once nothing has been touched, moved or tweened for 2 s it renders only every 4th frame (`OnDemandRendering.renderFrameInterval`). Any input or playing tween, and every frame inside a stage, renders at the full rate. Scripts still update every frame, so timers and logic are unaffected; an animation that isn't a DOTween tween must keep the frame rate up itself.
- Stage selection is an overworld map per area (catalogue group): a `StageMap` asset (`Assets/Settings/StageMaps/`, linked from the group in `StageCatalogue`) places each stage on the map and lists the stages it leads to through its normal exit (`next`) and its secret exit (`secretNext`), so paths can branch, dead-end and join up again, and optional `bends` make a path turn corners. A path opens once its stage is finished through the path's exit (`ProgressService.RecordRating` with a `StageExit`, saved per stage as `SaveData.stageExits`); a stage unlocks once any path into it is open; an area's start opens once the previous area's exit stage (`StageMap.exitNode`, by default the last node) is completed. With `hideLockedStages` (the default for a new map; the template's two maps turn it off so every stage shows), `StageSelectionMenu` shows only open stages and paths (and each area's start) and, when the menu shows, draws each newly opened path out to its stage and pops the stage in, on the area on screen at once and on another area when it is next shown (instant when motion is off; kept in memory only, so a restart just shows the current state). The marker walks only along open paths, round their bends (one hop per stage, instant when motion is off); tapping the stage under the marker, or PLAY, starts it. In the Editor and development builds a tap on a stage it can't reach jumps there. Maps wider than the screen scroll sideways; an area without a map gets a straight line.
- Android back closes the top popup like its X button (the confirmation answers NO), returns from a sub-menu or a stage to the main menu, and does nothing on the main menu.
- Stages load additively on top of `Initialisation.unity` and become the active scene; `StageLoader` keeps the scene handle, switches the boot camera off while the stage's own camera draws, and `ReturnToMainMenu` unloads the stage and restores the menus. During a stage `UserInterfaceManager` hides every menu and the backdrop but keeps the BACK button, so there is always a way out.
- Timings preserved from the original: currency and wheel roll-ups 3.37 s, linear (101 frames at 30 fps); experience bar 3 s, OutQuad; daily wheel 7 s, InOutQuart; stage fade 1 s out and 1 s in, linear.

## Look

The UI follows one small design system with a light and a dark theme, so a game made from the template can be restyled or rebranded in a few places.

Every colour is a `ThemeColour`. `Assets/Settings/Themes/LightTheme.asset` and `DarkTheme.asset` (`ThemePalette`, assigned on `GameInitialiser`) hold each theme's value; edit them to rebrand.

| Token | Light | Dark | Used for |
|---|---|---|---|
| Background | `#EBEDF0` | `#0E1013` | Behind the content card |
| Surface | `#F5F6F8` | `#181B20` | Content card, popup panels, the main menu's credit chips |
| Raised | `#F9FAFB` | `#2C313A` | The selected tab on a tab bar |
| Muted | `#E8EAEE` | `#22262D` | Secondary buttons, rows, tab bars, stage tiles, the store's credit chips |
| Border | `#DCE0E5` | `#30353E` | Progress tracks, outlines, dividers, the wheel's lines |
| Track | `#C9CED6` | `#3A404A` | The volume slider track, switches when off |
| TextPrimary, TextSecondary, TextTertiary | `#15171C`, `#5C6370`, `#636A77` | `#F1F2F4`, `#A3A9B4`, `#8C929D` | Primary, secondary and caption text |
| Accent | `#3B5FD9` | `#5B7FF0` | Primary buttons, progress, earned stars, switches when on, the wheel pointer |
| OnAccent | `#FFFFFF` | `#FFFFFF` | Text on the accent or danger colour, the switch knob |
| AccentSoft | `#DBE5FC` | `#24305A` | Unlocked achievement rows |
| Danger | `#D63B3F` | `#EF5B5E` | RESET ALL, YES on the confirmation, the cheats label |
| Dim | `#0E1014` at 58% | `#000000` at 62% | The overlay behind popups, the pause screen and the cheat page |
| StarUnearned | `#80868F` | `#6B717C` | Unearned stars (3:1 on the stage tile) |
| Coin, PremiumCoin | `#E8A700`, `#7C4DFF` | `#FFC43D`, `#A78BFA` | Reward coins and stars flying to the balance chips |

- Theming: `ThemeService` holds the current theme (saved as `SaveData.darkMode`; the **DARK MODE** switch in Settings flips it) and raises `Changed`. A `ThemedGraphic` on an Image, RawImage or text names its token and recolours it on every change; scripts that set colours themselves (statistics tabs, stage stars, achievement rows, the switch) hold `ThemeColour` fields and resolve them through `ThemeService`. A graphic has one or the other, never both. In the Editor, graphics show their light colour (a test checks this).
- Accessibility: Settings > ACCESSIBILITY opens `AccessibilityPopUp` (a scene instance, reused like the confirmation) with TEXT SIZE (100%, 115%, 130%), BOLD TEXT, HIGH CONTRAST and REDUCE MOTION. `AccessibilityService` saves them; a save without them (a new game, RESET ALL, an older save) starts from the device: Unity's `AccessibilitySettings` gives the font scale and bold text, and `SystemAccessibility` reads Reduce Motion and Increase Contrast on iOS (`Plugins/iOS/SystemAccessibility.mm`) and Remove animations and high-contrast text on Android. Every text carries `AccessibleText`, which lets it grow up to the chosen scale where its box has room (TMP auto-size between its designed size and the scaled size, so it never shrinks or overflows more than before) and adds bold. High contrast swaps in `HighContrastLightTheme.asset` and `HighContrastDarkTheme.asset`. Settings also has an EFFECTS switch (on by default, saved as `SaveData.effectsOff`); turning it off does everything REDUCE MOTION does and also stops effects such as flying coins (`AccessibilityService.IsMotionOff` covers both). With reduced motion or effects off, popups appear in place, roll-ups and the experience bar jump to their value, the daily wheel turns straight to its result and switches flip without sliding; fades stay. A new animation should take its length from `AccessibilityService.MotionSeconds`.
- Screen readers: while VoiceOver or TalkBack is on, `ScreenReaderService` gives Unity's `AssistiveSupport` an accessibility hierarchy of what is on screen, so players swipe between items and double-tap to use them. `UserInterfaceManager` reports each screen: the top popup on its own (so focus can't wander behind it), or else BACK, the visible menu and the version text. One frame later the service turns every visible control into a node (button, switch or slider, with disabled and selected states, and swipe up or down to move a slider) and every other text into a static text or heading, then sorts them into reading order (rows from the top, left to right). A control's label is its own text, else the text just before it in its row (as "DARK MODE" names its switch), else a `ScreenReaderLabel` (icon buttons such as close, mute and the social links). An `IScreenReaderLabelSource` speaks for a whole object (stage tiles say "Stage 1-2, 2 of 3 stars", the experience display says the level), an empty `ScreenReaderLabel` reads its texts as one item, and `IScreenReaderSelection` marks the current tab or segment as selected. Labels are cleaned of rich text and symbols and ALL CAPS is read as words. Notices and the daily wheel's win are announced. Frames follow the controls live, so slides and layout changes need no rebuild.
- Layout: one spacing unit of 40 (reference units at 1600×900) everywhere: from the screen sides to the content card, from the card to its contents, and between buttons in a row. Menus lay out their contents with layout groups and flexible spacers, so rows of buttons share the card's width and blocks spread over its height at any screen shape (21:9, phones, 16:9, 4:3). Rows that must not shrink (settings rows, buttons) set a `LayoutElement` minimum height.
- Rotation: the game auto-rotates between portrait and landscape. Both orientations use the same canvas scale, so text keeps its size and layouts adapt instead. `AdaptiveGridLayoutGroup` (in the Kit scripts) gives a row of buttons one column count in landscape and another in portrait: the main menu's four buttons become two rows of two, and the settings actions stack. `FitInsideParent` on `PopUp.prefab`'s panel scales a popup down evenly when it is wider or taller than the screen. `ShrinkToFitHeight` does the same for a stretched menu layout that is taller than its card (the settings menu on a landscape phone), widening it so it still fills the card. The stage map turns a quarter clockwise in portrait and scrolls down. Labels that can run out of room (tabs, offer rows, the area title) use TextMeshPro auto-size. Check new UI in both orientations.
- Type: Inter Semi Bold for the game title (up to 128, shrinking to fit), screen titles (52), popup titles (42), buttons (34) and small uppercase labels (26, letter-spaced); Inter Regular for body text (30-34) and captions (26). Sizes are canvas units on the 1600x900 reference; nothing is smaller than 26, about 11 pt on a phone.
- Shapes: white sprites in `Assets/Graphics/Shapes` (rounded rectangle and outline, circle, soft shadow, triangle, star), tinted per use. The rounded rectangle is 9-sliced, so one sprite gives any corner radius: set the Image's Pixels Per Unit Multiplier to 64 divided by the radius (buttons 24, cards 32, popups 36, rows 20).
- Reward coins: `UserInterfaceManager.PlayRewardEffect(currency, amount, source)` makes `CoinEffects` burst pooled coins (credits, `Coin.png`) or stars (premium credits) out of the source rect and fly them in an arc into the balance chip of whichever `CreditsDisplay` is showing, each landing with a rising ding and a chip bounce. Nothing spawns when no balance chip is on screen or when EFFECTS is off or REDUCE MOTION is on. The welcome, daily, anniversary and Store rewards and achievement toasts call it after paying.
- Kit: `Prefabs/UserInterface/Kit` holds `Button.prefab` (shape, label, press and disabled tints) with its variants, and `Switch.prefab` (an on/off `Toggle` with `ToggleSwitch`). Changing a kit prefab changes every instance.
- The daily wheel texture (`Assets/Graphics/Wheel.png`) is white lines and ring on transparent, tinted by the wheel's RawImage, with no numbers; `SpinningWheel` writes each segment's value on its label at start-up, so changing a prize is a change to its segment value.

## Addressables

| Group | Contents | Owner of the handle |
|---|---|---|
| ConditionalMenus | First-open, daily and anniversary popups | `UserInterfaceManager` (instantiate/release per popup) |
| Prefabs | Stage list item | `StageSelectionMenu` (loaded once at start-up and released in its `OnDestroy`; the stage buttons use the prefab's sprites and font until then) |
| Scenes | Stage scenes | Addressables (Single-mode scene load) |
| Achievements | Achievement icons | `AchievementItemBase` (released when the row or toast is destroyed) |
| Localization-* | The Game and Fonts tables per language, and the Noto fonts (created and named by the Localization package) | The Localization package (tables are preloaded with the language) |

Pooled prefabs (`AudioSourceForPool`, `AchievementPopUp`, `RewardCoin`) and the achievement list item are always in memory, so they are referenced directly instead of through Addressables.

## Assemblies

| Assembly | Folder | References |
|---|---|---|
| `UnityTemplate` | `Scripts/Runtime` | Addressables, ResourceManager, TextMeshPro, UnityEngine.UI, Localization, Services Core/Authentication/Remote Config (DOTween is auto-referenced) |
| `UnityTemplate.Editor` | `Scripts/Editor` | UnityTemplate, TextMeshPro, Localization and its Editor assembly (Editor only) |
| `UnityTemplate.Tests.EditMode` | `Scripts/Tests/EditMode` | UnityTemplate, UnityTemplate.Editor, Test Runner, Addressables Editor, TextMeshPro, Localization and its Editor assembly |
| `UnityTemplate.Tests.PlayMode` | `Scripts/Tests/PlayMode` | UnityTemplate, Test Runner, UnityEngine.UI, TextMeshPro, Localization |

When code needs a new package, add its assembly to the `references` list of the asmdef.

## Decisions

- Kept the menu loop exactly as it was: no in-stage HUD, pause or game-over screens (the canvases remain in the scene, unused, for future gameplay), but a stage can now be left with BACK.
- Menus and popups are prefab variants of two bases, `Menu.prefab` and `PopUp.prefab`, so set-up they share is edited once and the scene holds only their instances.
- The UI uses one light palette with a single accent, Inter, and shapes drawn from a few tinted sprites, so a game can rebrand by changing a handful of prefabs (see Look).
- Languages swap whole fonts through the Fonts asset table (Noto Sans SC, JP or KR for Chinese, Japanese and Korean; Inter for the rest) rather than TMP fallback fonts, and every font atlas is static and holds only the characters the Game table uses (**Tools > Localisation > Rebuild Font Atlases**), so builds don't carry dynamic CJK fonts and a missing glyph is caught by a test instead of at runtime. Each CJK font is a variable font; its Regular and Semi Bold assets pick the weight through the font asset's face index.
- Remote Config changes apply from the next launch, so nothing changes mid-session and boot never waits for the network. The source is Firebase Remote Config in the template, or Unity Remote Config (`GameInitialiser.remoteConfigSource`); both deliver the same `Configuration` JSON, which `RemoteConfiguration.Parse` lays over the fallback configuration (`FallbackConfiguration` asset, kept in step with the live Remote Config by the Editor).
- Firebase is shipped in the template (`Packages/Firebase`, about 65 MB, as plain git objects because template copies can't use LFS), so every game starts with Remote Config, Analytics and Crashlytics working once it adds its own config files. **Tools > Firebase > Install** downloads the packages again, e.g. after changing the version. The `FIREBASE_APP`, `FIREBASE_REMOTE_CONFIG`, `FIREBASE_ANALYTICS` and `FIREBASE_CRASHLYTICS` version defines (on the `UnityTemplate` assembly) switch the Firebase code on only when each package is present, so a game can remove Firebase from the manifest and still compile. `FirebaseStartup` runs Firebase's dependency check once per launch for both.
- Analytics asks for consent rather than collecting by default (UK and EU rules); the question reuses `ConfirmationPopUp`, whose texts `SetQuestion` changes for one opening.
- Animations are time-based and pinned to what devices showed at the original 30 fps, now running at 60 fps.
- Ratings are stored by stage position: append stages to the catalogue rather than inserting them.
- `[FormerlySerializedAs]` attributes stay on renamed fields until every scene and prefab has been re-saved in the Editor (`AssetDatabase.ForceReserializeAssets`).
