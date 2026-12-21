# Unity Template

A mobile game template: boot scene, main menu, overworld stage maps, statistics, settings, store, a daily bonus wheel, a welcome reward and anniversary popups, currencies, experience levels, achievements and a save system.

| | |
|---|---|
| Unity | 6000.3.28f1 (the build agent's editor; upgrade the template when that changes) |
| Platforms | iOS 15+ and Android 7.1+ (API 25), portrait and landscape (the game auto-rotates); WebGL for browser previews |
| Scripting | IL2CPP, ARM64 (Android), .NET Standard 2.1 |
| Packages | Addressables, Firebase App, Remote Config, Analytics and Crashlytics (in `Packages/Firebase`), Remote Config and Authentication (Unity Gaming Services), Ads Mediation (LevelPlay; ships off), In-App Purchasing (the remove-ads pass; ships off), Google Play Games (achievements; ships off), External Dependency Manager, TextMesh Pro (uGUI), 2D Sprite, Test Framework, DOTween (in `Assets/Plugins`), Unity Pipeline (Editor tooling for the `unity` command-line tool; not in players) |

## Getting started

Install [Git LFS](https://git-lfs.com) and run `git lfs install` once before cloning: images, audio, video, models and fonts that a game adds are stored in LFS. The template's own binaries stay ordinary git files, so copies of the template (GitHub's **Use this template** doesn't copy LFS objects) work; `.gitattributes` lists them. Clone with `git clone --recurse-submodules`, or run `git submodule update --init` in an existing clone, to get the coding standards in `unity-coding-standards/`. With access to the private Rainbow Folders repo, the Editor fetches the Project window's folder colours by itself the first time it opens the project (see Folder colours).

1. Open the project with Unity 6000.3.28f1.
2. Press **Play**. The game always starts from `Assets/Scenes/Initialisation.unity`, because that scene's `GameInitialiser` creates every service. You can switch this off under **Tools > Scenes > Always Play From Initialisation Scene**.
3. In the Editor, Addressables use the **Use Asset Database** play mode, so no content build is needed. To test real bundles, run **Window > Asset Management > Addressables > Groups > Build > New Build > Default Build Script**, then set **Play Mode Script** to **Use Existing Build**.

### Making a game from the template

Run **Tools > New Game Setup...**, type the game's name and press **Apply**. It does the following:

- sets the product name,
- sets the Android, iOS and Standalone identifiers to `com.Reviiix.<GameName>`,
- gives the game a new product GUID,
- optionally points the version text at the game's website.

Without the Editor window:

```bash
unity run . --no-tail -- -executeMethod UnityTemplate.EditorTools.NewGameSetup.ApplyFromCommandLine -gameName "My Game"
```

Add `-websiteUrl <url>` to set the link. To use Remote Config, also link the game to its own Unity Cloud project (see below).

### Device builds

- Player builds build the Addressables content first (**Build Addressables on Player Build** is on in the Addressables settings), so a plain build or `unity build` ships fresh bundles with no manual step.
- A **Development Build** turns on the cheat menu (bottom-right **CHEATS** button) and verbose `GameLog` messages. Release builds remove both. The cheat page adds experience, score and credits, resets the player, and unlocks any locked achievement (permanent, or one of this week's) picked from a dropdown, paying its reward; it lists none while **Achievements Enabled** is off.
- iOS: set your signing team in **Player Settings > iOS**. Android: set a keystore in **Player Settings > Android > Publishing Settings**.

### Browser preview (WebGL)

iOS and Android are the release targets; WebGL is for quick previews in a browser. Build with **File > Build Profiles > WebGL > Build**, or headlessly:

```bash
unity build . --profile WebGL -o Builds/WebGL
```

- The profile is `Assets/Settings/Build Profiles/WebGL.asset`: a release build of the boot scene, with **Code Optimization: Shorter Build Time** (`-O2` rather than Runtime Speed's `-O3`): about 3 minutes less per build for a `.wasm` about 1% bigger and possibly a little slower.
- The build is gzip-compressed (**Compression Format: Gzip**, **Decompression Fallback** off): about a third of the download of an uncompressed build. The server must send the `.wasm.gz`, `.js.gz` and `.data.gz` files with `Content-Encoding: gzip` and the type of what's inside (`application/wasm`, `application/javascript`, `application/octet-stream`), as Unity's own server for **Build And Run** and falcon's preview server do; on a plain static server the page fails with "Unable to parse ... .gz". Not Brotli: browsers only accept it over HTTPS.
- IL2CPP's **Code Generation** is **Optimize for code size and build time** for WebGL only (iOS and Android keep runtime speed): the `.wasm` is about a quarter smaller (galagaxia: 45.5 to 33.8 MB), a phone needs about 100 MB less memory to compile it, and the C++ compile uses 40–50% less CPU. Compare frame times against a speed build before blaming it for a slow preview.
- WebGL uses full exception support (**Enable Exceptions: Full Without Stacktrace**). With "explicitly thrown only", any null reference, even one that code catches, kills the page instead of being handled.
- **WebAssembly 2023** is on: native WebAssembly exceptions instead of JavaScript ones (a call inside a `try` costs about 4 ns instead of 44–81 ns) and a slightly smaller `.wasm`. It needs Safari or iOS 16.4 or newer, or a current Chrome, Edge or Firefox; older browsers can't open the preview.
- Addressables load from the page's own server. Unity refuses plain-HTTP downloads unless **Allow downloads over HTTP** permits them (only `localhost` is exempt), so a preview on a LAN address would load without popups or stages. `WebGLHttpDownloads` (Editor) allows HTTP for the length of each WebGL build only; Player Settings keep *Not allowed*, so iOS and Android builds don't gain cleartext or arbitrary-load permissions.
- **Managed Stripping Level** is **Medium** for WebGL (Low on iOS and Android), for a smaller build. It removes code only reached by reflection: if a preview misbehaves where the Editor doesn't (a missing type or method in the browser console, a setting that never loads), add the type to a `link.xml` in `Assets`, or mark it `[Preserve]`. The template's own saves and configuration use `JsonUtility`, which works with stripping.
- Remote Config and sign-in fail quietly in the browser when the project is unlinked or offline.

### Other desktop builds

Linux IL2CPP builds need `com.unity.toolchain.linux-x86_64-linux`, which the template leaves out: it adds about 300 MB to every clone's package cache. Add it in Package Manager before building for Linux.

### Firebase (Remote Config, Analytics and Crashlytics)

- The template ships Firebase App, Remote Config, Analytics and Crashlytics 14.2.0 in `Packages/Firebase`, plus `Assets/google-services.json` (Android) and `Assets/GoogleService-Info.plist` (iOS) for its own Firebase project, **Game Template** (`com.Reviiix.GameTemplate`). A build for a platform whose config file is missing warns. Each game uses its own project (see Common tasks).
- Firebase generates `Plugins/Android/FirebaseApp.androidlib` and `StreamingAssets/google-services-desktop.json` from the config file, Crashlytics generates `Plugins/Android/FirebaseCrashlytics.androidlib` (a build ID) on Android builds, and the dependency manager copies Firebase's Android libraries into `Assets/GeneratedLocalRepo` when it resolves; all four are git-ignored and come back on import or on the next Android build.
- **Remote Config** is the configuration source (`GameInitialiser` > **Remote Config Source**: Firebase). The parameter is `Configuration` (type JSON), holding the same JSON as below. Changes apply from the next launch, and Firebase fetches at most every 12 hours.
- **Analytics** collects nothing until the player agrees. Before anything else on the first launch (or the next launch, for saves from before analytics) the game asks SHARE USAGE DATA?, ahead of the welcome popup and before the ads, Apple's tracking prompt and Play Games sign-in start (YES or NO THANKS; Android back counts as no), and Settings has a SHARE USAGE DATA switch. Collection starts switched off in the Android manifest (`Plugins/Android/FirebaseAnalyticsConsent.androidlib`) and in the iOS Info.plist (`FirebaseBuildSettings`), so nothing is sent before the answer. Ad storage, ad user data, ad personalisation and advertising ID collection are always off in Firebase. LevelPlay ads take the same answer, so the question also asks to personalise ads: YES gives LevelPlay GDPR consent, and NO (or no answer, as when Firebase is off) withholds it and opts out of data sale under CCPA. It is set before LevelPlay starts, and a change in Settings applies to the next ad requested.
- Events (Google Analytics' recommended names): `screen_view` per menu, `level_start` and `level_end` per stage (`level_name` is `<group>-<stage>`), `post_score`, `level_up` (experience level), `unlock_achievement`, `earn_virtual_currency` and `spend_virtual_currency`. Firebase adds sessions and first opens itself, and in-app purchases on Android and iOS.
- The player's statistics go to Analytics as user properties, refreshed on every save and only re-sent when they change: `experience_level` (as shown in game), `total_experience`, `times_opened`, `play_time_minutes`, `high_score`, `stages_completed`, `stage_stars`, `achievements_unlocked`, `daily_streak`, `credits`, `premium_credits` and `ads_removed`. To use them in Analytics reports, register each once in the Firebase console (**Analytics > Custom definitions > Create custom dimension**, scope **User**, same name); Google Analytics allows 25 user-scoped dimensions. They are sent as text, so reports group by value rather than add them up.
- **Crashlytics** sends crash reports from Android and iOS devices, under the same SHARE USAGE DATA answer: collection starts switched off (the same manifest and Info.plist), and `AnalyticsService` turns it on only while the player shares usage data. Each report carries the recent analytics events as its log and the stage being played as the `stage` key (`<group>-<stage>`, or `none`). Crash reports from while the player isn't sharing are held on the device and then deleted once they say no (on the question, in Settings, and on every launch while it stays off), so switching sharing on later never sends them; Firebase's Unity API can't do this, so `CrashReporting.DeleteUnsentReports` calls the Android SDK directly and `Plugins/iOS/CrashReporting.mm` the iOS one. Uncaught C# exceptions arrive as non-fatal issues (the SDK's default); native crashes are fatal. `CrashReporting` does nothing in the Editor, on desktop and on WebGL.
- Crash reports need symbols to show readable stack traces. iOS uploads them itself (the SDK adds the step to the Xcode project). For Android (IL2CPP), tick **Create symbols.zip** in Build Settings before a release build, then upload the zip it writes next to the build with the [Firebase CLI](https://firebase.google.com/docs/cli): `firebase crashlytics:symbols:upload --app=<Android app ID> <build>.symbols.zip`. The app ID is `mobilesdk_app_id` in `google-services.json`. Do this for every build you release.
- To switch analytics off, untick **Analytics Enabled** on `GameInitialiser`: no question, no switch, no events and no crash reports.
- The Firebase API key in the config files is public by design (it ships in every build); it can't read or change the project. Restrict it in Google Cloud console (**APIs & Services > Credentials**) to the game's app (each platform has its own key: Android by package and SHA-1, iOS by bundle ID) and the Firebase APIs, and give it a daily quota. Rotating a key gains nothing, since every build carries its replacement; secret scanners such as GitGuardian flag these keys anyway, so mark such alerts as low risk. **App Check** doesn't help the template: it can't enforce Remote Config, Installations, Analytics or Crashlytics, only Firestore, Cloud Storage, Realtime Database, Authentication, Firebase AI Logic and Data Connect, so switch it on (Play Integrity on Android, App Attest on iOS) once a game adds one of those. Never put secrets in Remote Config: every player downloads it.
- Declare Firebase Analytics and Crashlytics in the App Store privacy details and the Play Data safety form (usage data, and crash logs and diagnostics, linked to an app instance ID, not used for tracking or ads).
- Without its config files Firebase stays off: no errors, no SHARE USAGE DATA? question, and the fallback configuration is used. Android, iOS and desktop builds warn when a file they need is missing (`FirebaseConfigCheck`).
- In the Editor and desktop builds, Firebase runs its desktop version (Google calls it beta, for development): Remote Config works, analytics events go nowhere, Crashlytics is off (it has no desktop version), and desktop builds don't ask SHARE USAGE DATA?. The Android key can't be used there, because it only accepts the Android app, so desktop has its own key in `StreamingAssets/firebase-desktop-key.json` (`apiKey`, plus the `packageName` it belongs to). Create it in Google Cloud console with no application restriction and only the Firebase Installations and Remote Config APIs; anyone can read it out of a desktop build, so it gets no other API. Without the file, Firebase stays off in the Editor and on desktop. WebGL has no Firebase; the fallback configuration is used.

### Unity Gaming Services (Remote Config)

- Used when **Remote Config Source** is Unity Remote Config.

- The template ships **unlinked** from Unity Cloud. Link each game to its own cloud project in **Edit > Project Settings > Services**; until then Remote Config logs a warning and the fallback configuration is used.
- At start-up the game reads the Remote Config values cached on the previous launch and fetches fresh ones in the background, so **dashboard changes apply from the next launch**. Offline or unlinked, the last fetched values stay; with none yet, the fallback configuration is used and a warning is logged.
- Signing in is anonymous, which creates one Unity player per install: mention this in the App Store and Play privacy declarations.
- The fetch uses the default `production` environment. If your dashboard only has other environments, the sign-in fails with "invalid environment name" (a warning, the game carries on): create a `production` environment or set one with `InitializationOptions.SetEnvironmentName` in `RemoteConfiguration.FetchForNextLaunchAsync`.
- The dashboard key is `Configuration` (type JSON). Field names must match `GameConfiguration`:

```json
{
  "Holiday": "None",
  "AmountOfExperienceLevels": 50,
  "WeeklyAchievements": {
    "weeks": [
      { "start": "2026-12-07", "ids": ["weekly-score-250", "weekly-play-30", "weekly-stages-3"] }
    ]
  }
}
```

`WeeklyAchievements` schedules weeks: `start` is the week's Monday (weeks run from midnight UTC on Monday) and `ids` are ids from the weekly pool in `AchievementCatalogue.asset`. A listed week takes its ids in order, skipping unknown or repeated ones, and tops up from the rotation; a week that isn't listed (or `"weeks": []`) uses the rotation, which gives every phone the same achievements each week. Like the rest of the configuration, a schedule change applies from the next launch, so schedule weeks at least a day ahead. Missing values keep the fallback's, and an invalid configuration is ignored.

#### Fallback configuration

`Assets/Settings/FallbackConfiguration.asset` (on `GameInitialiser` > **Fallback Configuration**) holds the values used until Remote Config has been fetched once: a first launch offline, or Remote Config unreachable or not set up. The Editor keeps it matching the live Remote Config: whenever it fetches a different configuration (every Play Mode session, from either source), `FallbackConfigurationSync` updates the asset and logs it, so commit the asset when it shows up as changed. To update it on demand use **Tools > Remote Config > Update Fallback From Firebase** (or **From Unity Remote Config**), or headlessly:

```bash
unity run . --no-tail -- -executeMethod UnityTemplate.EditorTools.FallbackConfigurationSync.UpdateFromCommandLine
```

Add `-source UnityRemoteConfig` for Unity Remote Config. Batch-mode test runs never change the asset.

## Project layout

```
Assets/
  Audio/                    UI sound effects
  Fonts/Inter/              Inter Regular and Semi Bold with their TMP font assets (SIL OFL licence included)
  Fonts/Noto/               Noto Sans SC, JP and KR (Chinese, Japanese and Korean) with Regular and Semi Bold TMP font assets (SIL OFL licence included)
  Localisation/             Localization settings, the ten languages (Locales/) and the Game and Fonts tables (Tables/); see Languages
  Graphics/                 Sprites and textures; Shapes/ holds the white shapes the UI is built from (mobile import settings: Tools > Apply Mobile Import Settings)
  Prefabs/                  Pooled objects, menu items, menus and popups
    UserInterface/Kit/      Button.prefab and its PrimaryButton, SecondaryButton, DangerButton and DangerOutlineButton variants; Switch.prefab
    UserInterface/Menus/    Menu.prefab (the canvas set-up every menu shares) and the five menus, all variants of it
    UserInterface/PopUps/   PopUp.prefab (the frame every popup shares) and the confirmation, accessibility and language popups, variants of it
    UserInterface/ConditionalMenus/
                            First-open, daily and anniversary popups (PopUp variants, Addressable)
  Scenes/                   Initialisation.unity (boot scene) and the stages: StageGroupOne/ (0-0(Tutorial) and blank 0-1 to 0-6),
                            StageGroupTwo/ (blank 1-0 to 1-6); the blank ones hold only a camera and a GameManager
  Settings/                 StageCatalogue, AchievementCatalogue and Themes/ (light and dark palettes): designer-editable data
  Scripts/
    Runtime/                UnityTemplate assembly, one folder per feature (namespace UnityTemplate.<Folder>)
    Editor/                 UnityTemplate.Editor assembly: Tools menu, play-mode start scene, import settings, build settings, Rainbow Folders fetch, language font atlases
    Tests/EditMode/         Service, save, scene-wiring and language tests
    Tests/PlayMode/         Smoke tests that boot the game and walk the menu loop
  Plugins/DOTween/          Tweening library (vendor code, do not edit)
  Plugins/Android/, iOS/    Android manifest additions and Gradle templates; native iOS code (crash reports, accessibility, tracking prompt)
  LevelPlay/, GooglePlayGames/
                            Settings the ads and Play Games packages keep in Assets
  Resources/                DOTween's settings and Unity IAP's billing mode
  AddressableAssetsData/    Addressables groups and settings
  Editor/RemoteConfig/      Remote Config editor data (this path is fixed by the package)
  Editor/FolderColours.asset
                            The Project window's folder colours (Rainbow Folders ruleset; see Folder colours)
scripts/fetch-rainbow-folders
                            Fetches Rainbow Folders from the private repo (see Folder colours); the Editor runs it when the package is missing
unity-coding-standards/     Git submodule: the coding standards every change follows (outside Assets, so Unity ignores it)
CLAUDE.md                   One-page map for coding agents (points into these docs)
.github/                    Workflows (Unity and Blender version tags; template origin tags in games), their scripts, and the Bug and Feature issue forms
```

How the code fits together (boot order, services, saves, popups) is described in [ARCHITECTURE.md](ARCHITECTURE.md).

### Folder colours

With [Rainbow Folders](https://assetstore.unity.com/packages/slug/143526) imported, the Project window colours each folder by the kind of thing it holds. A tinted row marks a top-level folder, and every folder inside it takes the same colour. Grey folders get no tint, so the project's own folders stand out.

| Colour | Holds | Folders |
|---|---|---|
| Blue | Code | `Scripts` (with its `Editor` and `Tests` folders), `Editor` |
| Green | What scenes are built from | `Scenes`, `Prefabs` |
| Orange | Art and sound | `Graphics`, `Fonts`, `Audio` |
| Purple | Data and settings | `Settings`, `AddressableAssetsData`, `Resources`, `StreamingAssets` |
| Dimmed grey, no tint | Other people's code and generated files: don't edit | `Plugins`, `TextMesh Pro`, `GooglePlayGames`, `LevelPlay`, `GeneratedLocalRepo` |

The rules are in `Assets/Editor/FolderColours.asset`. Rainbow Folders is a paid Asset Store package licensed per seat (one person, at most two computers), so it is git-ignored (`Assets/Plugins/Borodar/`) and kept in Leon's private `Reviiix/rainbow-folders` repo, without its sample ruleset, so the plugin finds `FolderColours` by itself. When the Editor opens the project without it, `RainbowFoldersFetcher` runs `scripts/fetch-rainbow-folders` in the background (once per Editor session, never in batch runs such as tests and builds), which clones that repo into `Assets/Plugins/Borodar` through the `github-reviiix` SSH alias where there is one; **Tools > Rainbow Folders > Fetch Or Update** (or the script from a terminal) fetches it or pulls the latest. Anyone without access gets one log line and plain folders, and nothing else changes. Rainbow Folders is Editor-only, so builds are the same either way. If you import Rainbow Folders from the Asset Store instead, delete its sample ruleset (`Assets/Plugins/Borodar/RainbowFolders/Editor/Data/RainbowFoldersRuleset.asset`) and pick `FolderColours` in **Edit > Project Settings > Rainbow Folders > Current Ruleset**. To colour a new top-level folder, select `FolderColours.asset` and add a Path rule with its kind's colour as the icon (Recursive on) and as the background; a new kind of content gets a new colour.

## Common tasks

| Task | How |
|---|---|
| Add a stage | Create the scene under `Assets/Scenes/...`, mark it Addressable (Scenes group), then drag it into a slot of `Assets/Settings/StageCatalogue.asset` and add a node for it to its area's map (see Edit an area's map). Empty slots show as locked stages. Append new stages: ratings are stored by position. Every node on the template's two maps already has a blank stage (0-1 to 0-6, 1-0 to 1-6: a camera and a `GameManager`), so a game can build its stages straight into those scenes. The stage loads on top of the boot scene, so give its camera no **AudioListener** (the boot scene's stays; a test checks this) and keep its own canvases' sort order below the BACK button's background canvas if BACK must stay tappable. |
| Name stages or unlock them all | In `StageCatalogue.asset`, fill a group's **Names** list (same order as its scenes; blank keeps the `group-stage` label), or tick **All Stages Unlocked** for a collection where nothing is rated. |
| Return from a stage | BACK (the on-screen button, which stays visible in stages, or Android back) calls `StageLoader.ReturnToMainMenu`: it fades out, unloads the stage and shows the main menu. Call it from your own stage UI, such as a pause or game-over screen, the same way. |
| Add a menu | Right-click `Prefabs/UserInterface/Menus/Menu.prefab` > **Create > Prefab Variant**, build the menu inside it and add a script that derives from `MenuBase` to its root. Put an instance under `UserInterface` in `Initialisation.unity`, then give `UserInterfaceManager` a field for it, add it to `allMenus` and initialise it in `Initialise`. |
| Add a popup | Right-click `Prefabs/UserInterface/PopUps/PopUp.prefab` > **Create > Prefab Variant**, move the variant to `Prefabs/UserInterface/ConditionalMenus` and build the popup inside `GRP_Content`. Add a script that derives from `PopUpWindow` to its root and set **Pop Up Menu** to `GRP_Content` and **Close Button** to `BTN_Close`. Mark it Addressable (ConditionalMenus group), give `UserInterfaceManager` an `AssetReferenceGameObject` field for it and open it with `OpenAddressablePopUpAsync`, as `ShowStartUpPopUpsAsync` does. |
| Add a button | Drag a variant from `Prefabs/UserInterface/Kit` into the menu or popup (`PrimaryButton` for the screen's main action, `SecondaryButton` for the rest, `DangerButton` or `DangerOutlineButton` for destructive actions), set its label and wire its `Button` in code. |
| Restyle or rebrand the UI | Colours, type and shapes follow one small design system described in [ARCHITECTURE.md](ARCHITECTURE.md#look). Change colours in `Assets/Settings/Themes/LightTheme.asset` and `DarkTheme.asset`, then run **Tools > Theme > Apply Light Theme To Prefabs And Scenes** so the prefabs and scenes show the new light colours (`SceneWiringTests` checks); button and switch styles live in the `Kit` prefabs. |
| Change a menu or popup | Open its prefab from `Prefabs/UserInterface/Menus`, `PopUps` or `ConditionalMenus`. What every menu or popup shares (canvas scaling, the popup panel and backdrop) lives in `Menu.prefab` or `PopUp.prefab`. A variant stores only what it changes, shown in bold in the Inspector. |
| Add a service | Write a plain C# class (implement `ISaveable` if it saves), create it and register it in `GameInitialiser.Awake`, then resolve it from MonoBehaviours with `ServiceLocator.Get<T>()` in `OnEnable`. |
| Save a new value | Add a field to `SaveData`, read it in the owning service's `Load` and write it in `Save`. Never rename or retype an existing field; bump `SaveData.CurrentVersion` and migrate if a field's meaning changes. |
| Pool a new object | Add an entry to `PoolKey` (append only) and a pool on the `ObjectPooler` in `Initialisation.unity`, then use `ObjectPooler.Get`/`Release`. |
| Change achievements | Edit `Assets/Settings/AchievementCatalogue.asset`: the permanent achievements, and the weekly pool (each with an id, title, goal, target and reward; ids are saved and used in the Remote Config schedule, so never change a released one) and how many a week takes. The feature ships on; untick **Achievements Enabled** on `GameInitialiser` to switch it off (the achievement lists, toasts and rewards then stop). Weekly achievements reset each Monday at midnight UTC, count only that week's progress, pay premium credits like permanent ones and are never sent to Play Games. A game feeds them by calling `ProgressService.SubmitScore` when a stage ends and `ProgressService.RecordRating` when a stage is completed; experience and play time are counted automatically. |
| Play a stage quickly | **Tools > Scenes > Play First Stage (Skip Start-Up Popups)**, or `StagePlayCheck.Play(group, stage)` from a script: boots the game, closes the start-up popups, loads the stage, and restores your save when you leave Play Mode. |
| Set the menu links | Fill in **Url** on the `OpenURLButton` of each link (the social and store buttons in `SettingsMenu.prefab`; the version text in `Initialisation.unity`, which New Game Setup can set). A link button with no URL hides itself, except the version text. In WebGL the link opens from the browser's own click, so pop-up blockers allow it, and a notice explains for 5 seconds that browsers may block the new tab (`UserInterfaceManager.ShowNotice` shows any short message the same way). |
| Change the welcome reward | Edit `WelcomeCredits` and `WelcomePremiumCredits` in `EngagementService`. The welcome popup shows on the first launch and again on later launches until CLAIM, X or Android back pays the reward once. |
| Change the accessibility options | The options live in `Prefabs/UserInterface/PopUps/AccessibilityPopUp.prefab` and `AccessibilityService`; high-contrast colours in `Assets/Settings/Themes/HighContrastLightTheme.asset` and `HighContrastDarkTheme.asset`. New text needs an `AccessibleText` component (a test checks), and new animations should use `AccessibilityService.MotionSeconds` so REDUCE MOTION skips them. |
| Make new UI readable by VoiceOver and TalkBack | Nothing to do for controls with a text label or a text just before them in their row. Give icon-only controls a `ScreenReaderLabel` (a test checks every control has a label). Use an empty `ScreenReaderLabel` to read a group of texts as one item, or implement `IScreenReaderLabelSource` for a label built at runtime. To check in the Editor, set `AssistiveSupport.screenReaderStatusOverride` to `ForceEnabled` in Play Mode and inspect `ScreenReaderService.Hierarchy`. |
| Change the free credits | Select `GlobalGameManagers` in `Initialisation.unity`: **Free credits (Store)** on `GameInitialiser` sets the daily and hourly amounts and the hours between hourly claims. The Store's rows are instances of `Prefabs/UserInterface/OfferRow.prefab` with a `FreeCreditsOffer`; add an offer by adding another row. |
| Fly coins for a new reward | After paying with `CreditsService.Add`, call `UserInterfaceManager.PlayRewardEffect(currency, amount, sourceRect)` with the button or text the reward came from. |
| Edit an area's map | Open its `StageMap` in `Assets/Settings/StageMaps/` (create one with **Create > Unity Template > Stage Map** and set it on the group in `StageCatalogue.asset`). Each node has a stage (its place in the group), a position from (0, 0) top left to (1, 1) bottom right, **Next** (the nodes it leads to when finished normally) and **Secret Next** (the nodes its secret exit leads to). Paths can branch, join up again and dead-end (a node with nothing next). **Exit Node** is the stage that opens the next area. To make a path turn, add a **Bends** entry with its two nodes and the corners in order, in the same 0 to 1 space; corners on a shared line make a junction. **Hide Locked Stages** (on for a new map; off on the template's two maps, so every stage shows from the start with locked ones faded) keeps stages and paths hidden until they open, and draws each newly opened path out to its stage the next time its area shows; the area's start stage always shows. To try locked stages while developing, tick **All Stages Unlocked** in `StageCatalogue.asset` (and untick it before a release). Maps are drawn left to right; in portrait the screen turns them a quarter clockwise, so they run top to bottom. |
| Give a stage a secret exit | List the nodes it opens under its node's **Secret Next** in the map, and when the player finds the secret, record the finish with `ProgressService.RecordRating(group, stage, rating, StageExit.Secret)`. The plain `RecordRating(group, stage, rating)` is a normal finish. Each exit is saved once taken, so the secret path stays open even if later finishes are normal. |
| Build with the ads, IAP and Play Games SDKs | Their Android libraries and iOS pods are resolved by Unity's External Dependency Manager (`com.unity.external-dependency-manager`) into `Assets/Plugins/Android/mainTemplate.gradle` (and a Podfile on iOS). Google's EDM4U, which the Play Games package depends on, stays installed but switched off by the stub in `Packages/com.google.external-dependency-manager`; never run both. LevelPlay's lists are in `Assets/LevelPlay/Editor/` (the SDK and the Unity Ads network); LevelPlay updates the SDK list to its newest version whenever the Editor opens, and **Ads Mediation > Network Manager** adds or removes networks. After adding a network or updating a package, run **Assets > External Dependency Manager > Android Resolver > Force Resolve**. Even while switched off, the SDKs add the AD_ID and BILLING permissions to the Android build, so answer Google Play's advertising ID and data safety forms accordingly, or remove the packages from a game that will never use them. |
| Switch on ads | Ads use LevelPlay (package `com.unity.services.levelplay`) and ship **off**. 1. In the [LevelPlay dashboard](https://platform.ironsrc.com/) add the app and a rewarded ad unit for each platform. 2. Fill in `Assets/Settings/AdsSettings.asset` (app keys, rewarded ad unit ids, reward credits, the iOS tracking prompt text) and tick **Ads Enabled**; the Store's WATCH AN AD row then appears. 3. Add ad networks with **Ads Mediation > Network Manager**; native dependencies are resolved by Unity's External Dependency Manager package, so decline any offer to import Mobile Dependency Resolver or to switch dependency manager. 4. In **Ads Mediation > Developer Settings > LevelPlay Mediation Settings** tick **Declare AD_ID Permission** (Android 13+). 5. GDPR consent and the CCPA opt-out already follow the SHARE USAGE DATA answer (`AdsService.SetDataConsent`); a child-directed game also needs `LevelPlayPrivacySettings.SetCOPPA(true)` before `AdsService.Initialise`. 6. Check on devices with the LevelPlay Test Suite before release. **Remove-ads pass** (Unity IAP, `com.unity.purchasing`): create a non-consumable product with the id in `AdsSettings` (`remove_ads` by default) in App Store Connect and Google Play Console, then tick **Remove Ads For Sale**; the Store then shows REMOVE ADS with the store's price, and RESTORE PURCHASES on iOS. Buying it hides the WATCH AN AD row and stops ads for good (saved, and restored from the store on a new device). Before release, add Google Play receipt validation (**Services > In-App Purchasing > Receipt Validation Obfuscator**). In the Editor, Unity IAP's fake store sells the pass for $0.01 through a Buy dialog. In the Editor, LevelPlay shows mock ads when the build target is Android or iOS. |
| Switch on Google Play Games achievements | Uses the Play Games plugin (`com.google.play.games`, from OpenUPM) and ships **off**. 1. In Google Play Console set up Play Games Services and create the achievements. 2. **Window > Google Play Games > Setup > Android setup** and paste the resources from the console. 3. Copy each achievement's id into **Google Play Id** in `Assets/Settings/AchievementCatalogue.asset`. 4. Tick **Play Games Enabled** on `GameInitialiser` (**Achievements Enabled** must stay ticked). On Android the game then signs in silently at start-up and mirrors every unlock (achievements without an id stay in the game only). |
| Set up Firebase for a game | New Game Setup deletes the template's Firebase config files. In the [Firebase console](https://console.firebase.google.com/) create the game's project, add its Android and iOS apps with the game's identifier, and put the downloaded `google-services.json` and `GoogleService-Info.plist` in `Assets`. Create a desktop API key (see Firebase below) and put it in `Assets/StreamingAssets/firebase-desktop-key.json` with the game's identifier as `packageName`. Then add the Remote Config parameter (see Firebase below). To update the SDK, change `Version` in `FirebaseInstaller` and run **Tools > Firebase > Install**. |
| Sign Android builds | Builds are signed with Leon's release keystore, `~/Developer/Leon/KeystoreSignatures/leon-higgin-release.keystore` (alias `leonhiggin`), kept outside the repo; Unity asks for its password, which the project doesn't store. A game for someone else picks its own in **Player Settings > Android > Publishing Settings**. Add each signing key's SHA-1 (and Google Play's app signing SHA-1) to the Firebase API key restriction. |
| Tune features | Select `GlobalGameManagers` in `Initialisation.unity`. `GameInitialiser` has **Remote Config Source** (Firebase or Unity Remote Config) and **Fallback Configuration**, the switches **Analytics Enabled**, **Achievements Enabled**, **Daily Bonus Enabled** and **Play Games Enabled**, **Target Frame Rate**, the Store's free credits, and **Ads Settings** (ads are switched on in that asset). |
| Import new sprites or sounds | Put them in `Assets/Graphics` or `Assets/Audio` and run **Tools > Apply Mobile Import Settings**. |
| Add or change text | Every word the player sees comes from the Game table in all ten languages; see Languages. |

## Languages

The game is in ten languages: English, Chinese (Simplified), Spanish, Portuguese (Brazil), French, German, Japanese, Russian, Korean and Italian. It uses Unity's Localization package (`com.unity.localization`). On a first launch it picks the device's language, or English when the device's isn't one of the ten; **Settings > LANGUAGE** changes it at any time, and the choice is saved (`SaveData.languageCode`). The start-up popups wait until the language has loaded.

Keep this up to date: **every new piece of text the player can see or hear needs a key in the Game table, with its text in all ten languages, in the same change.** The tests below fail otherwise.

**Where things are**

- `Assets/Localisation/Tables/` holds two tables. **Game** (a string table) has every text, keyed by screen, such as `Settings.Language` or `Store.WatchAdDescription`, with a comment on each key saying where it shows and what fills its `{0}` placeholders. **Fonts** (an asset table) names the fonts for Chinese, Japanese and Korean. Edit them in **Window > Asset Management > Localization Tables**.
- `LocalisationService` (registered by `GameInitialiser`) loads the selected language, saves the choice and raises `Changed` when the language changes. `TextKeys` holds the keys code uses.
- The language list is `LanguagePopUp.prefab` (a PopUp variant): it makes one button per language from two hidden templates, and shows each language's name in its own script and font.

**Adding text**

1. Add a key to the Game table in **Localization Tables**, fill in all ten languages, and write a comment for translators (where it shows, how long it may be, what `{0}` is). A text with a placeholder must be ticked **Smart** (`{0}`, or plurals such as `{0:plural:credit|credits}`; Russian takes three forms, `{0:plural:кредит|кредита|кредитов}`).
2. Then wire it up in one of two ways:
   - **Text that never changes** (titles, labels, button names): put a `LocalizeStringEvent` on the text's object, pick the Game table and the key, and add an **On Update String** entry that sets the text's `TextMeshProUGUI.text` (dynamic string), set to **Editor And Runtime**. Changing the language in **Window > Asset Management > Localization Scene Controls** then shows it in the Editor.
   - **Text code writes**: add the key to `TextKeys`, write it with `localisation.Get(TextKeys.MyKey, arguments)` and write it again on `LocalisationService.Changed`, as `MainMenu` does. Give the text a placeholder containing `ERROR` in the prefab (e.g. `LABEL ERROR`), so a missed write shows. Never write English straight into a text from code; a test looks for it.
   - **Spoken labels** (VoiceOver and TalkBack): set **Label Key** on the `ScreenReaderLabel` instead of **Label**.
   - **Data**: achievements read `Achievement.<Id>.Title` and `.Description`, a weekly achievement's **Title Key** and `WeeklyGoal.<Goal>`, and a stage map's **Area Name Key**; add those keys when you add an achievement, a goal or a map.
3. Run **Tools > Localisation > Rebuild Font Atlases**. The fonts are static (only the characters the texts use are baked in, which keeps Chinese, Japanese and Korean small), so a new character shows as a box until this runs. A test fails until it has.

Brand names, numbers and the stage names (`0-1`) stay as they are and need no key. Every text has a `LanguageFont` (added with `AccessibleText`), which swaps in the Noto font for Chinese, Japanese and Korean and keeps Inter for the rest.

**Adding a language**

1. In **Edit > Project Settings > Localization**, open **Locale Generator**, add the language, then add it to the Game table in **Localization Tables** and fill in every key.
2. If Inter doesn't cover its script (it covers Latin, Greek and Cyrillic), add a Noto Sans font for it under `Assets/Fonts/Noto/`, make Regular and Semi Bold TMP font assets from it, and add them to the Fonts table for that language under the keys `Regular` and `SemiBold`.
3. Run **Tools > Localisation > Rebuild Font Atlases**, then check every screen in the new language (look for overflow and boxes).

**Translations** were machine-written for the template; have a native speaker review each language before a game ships. What isn't translated: the app's name (set per platform in Player Settings), the iOS tracking prompt in `AdsSettings.asset`, and store product names (the stores supply those).

`LocalisationTests` check that every key has a text in every language, that texts with placeholders format, that every key the code, data, prefabs and boot scene use exists, and that the fonts hold every character. `SceneWiringTests` check that every UI text has a `LanguageFont` and is translated (a `LocalizeStringEvent` or an `ERROR` placeholder).

## Coding conventions

The full standards are in [unity-coding-standards/README.md](unity-coding-standards/README.md); the points below are how this project applies them.

- Services are plain C# classes registered in the `ServiceLocator` by `GameInitialiser`; no `static` managers and no `Singleton<T>`.
- One central initialiser: everything that needs set-up is called from `GameInitialiser.Awake`, in order.
- Object pooling for anything created repeatedly; prefabs for anything reused. Menus are variants of `Menu.prefab` and popups of `PopUp.prefab`, so shared set-up is edited once.
- Cache references and precompute at start-up rather than at runtime.
- New text uses Inter (the TMP default) at a size from the type scale, new shapes use the tinted sprites in `Graphics/Shapes`, and new buttons and switches are instances of the `Kit` prefabs.
- Every UI colour comes from the theme: add a `ThemedGraphic` naming its `ThemeColour` (and set the graphic to that token's light colour), or, in a script that sets colours, use a `ThemeColour` field resolved through `ThemeService`. Never hard-code a colour.
- Self-documenting names, a one-line `/// <summary>` on every class and method, few other comments.
- Private by default; `[SerializeField]` only for values designers tweak.
- Namespaces `UnityTemplate.<Folder>`; never name a type after its own namespace.
- `StringBuilder` or TMP `SetText` for text that changes at runtime.
- No player-facing words in code or prefabs except through the Game table (see Languages).
- Prefer `async`/`await` (Unity `Awaitable`) or DOTween to `Update` and coroutines. The one `Update` (in `UserInterfaceManager`: the Android back button and the menu render throttle) exists because the old Input Manager can only be polled.
- Every `async void` entry point catches and logs its exceptions; tweens use `SetLink(gameObject)`.
- Vocabulary: a **stage** is a playable scene; a **level** is an experience level.
- Keep **Reload Domain** on in Enter Play Mode Options: DOTween 1.2 and the Unity Services SDKs keep static state between play sessions.

## Tests

- **Window > General > Test Runner**: EditMode (services, saves, scene wiring, languages, the template's set-up) and PlayMode (boots the game and walks first launch, the daily wheel, the RESET ALL confirmation, the dark mode switch, changing the language and starting a stage). The PlayMode tests are in the `Smoke` category.
- Command line:
  - `unity test <project> --mode EditMode` takes seconds and loads no game; run it after every change.
  - `unity test <project> --mode PlayMode` boots the full game (about a minute, longer on software rendering); run it before a pull request. It backs up and restores your local save.

Manual checklist before a release: cold start, first open, daily wheel (spin and X), anniversary (Tools > Save Data tools), stage fade, RESET ALL, Android back button, airplane mode, the accessibility options with the device's own large text, bold text, Reduce Motion and Increase Contrast turned on before a first launch, every screen with VoiceOver (iOS) and TalkBack (Android), and every screen in German (the longest texts) and in Japanese, Chinese and Korean (fonts).

## Troubleshooting

| Problem | Fix |
|---|---|
| `No X is registered` | You pressed Play in another scene with the start-scene option off. Play from `Initialisation.unity`. |
| `InvalidKeyException` from Addressables | The asset is not marked Addressable, or the content build is stale: rebuild Addressables. |
| Remote Config warnings | Normal offline or when the project is not linked to Unity Cloud. |
| Missing Script after renaming a file | Rename C# files together with their `.meta` (in the Editor, or with `git mv` on both). |
| Plain folders in the Project window | Rainbow Folders isn't there: this machine has no access to the private repo, or the fetch failed (the Console has a `Rainbow Folders` line saying why). Run **Tools > Rainbow Folders > Fetch Or Update**, or see Folder colours. |
| DOTween's **Create ASMDEF** button | Not used: DOTween stays in `Assets/Plugins` (Assembly-CSharp-firstpass) and only its core API is used. |

## Git workflow

Git flow: branch from `develop` (`feature/...`, `bugfix/...`), one commit per change, and merge into `develop` when reviewed.

### Unity version tags

Every commit that changes the editor version in `ProjectSettings/ProjectVersion.txt` is tagged `unity/<version>` (for example `unity/6000.3.28f1`), so `git checkout unity/2022.3.16f1` returns to the project as it was on that editor.

- The **Unity version tags** GitHub Actions workflow (`.github/workflows/unity-version-tags.yml`) adds and pushes the tags whenever `develop` or `main` is pushed with an editor change; fetch them with `git fetch --tags`. The workflow asks for permission to push tags itself, so it needs no repository setting beyond GitHub Actions being enabled (the default).
- To tag by hand (no Actions, another clone, a rebase), run `.githooks/tag-unity-versions`; it scans every local branch and skips tags that already exist. Tags stay local until pushed with `git push --tags`.

### Blender version tags

Every commit that changes the Blender version the project's `.blend` files were saved with is tagged `blender/<version>` (for example `blender/5.2`), the same way. A `.blend` records only Blender's major and minor version, so the tag has no patch number; when the files disagree, the newest counts.

- The **Blender version tags** workflow (`.github/workflows/blender-version-tags.yml`) runs whenever `develop` or `main` is pushed with a changed `.blend`, and when the workflow or its script changes, so a game that already has `.blend` files gets its history tagged on the first push.
- To tag by hand, run `.githooks/tag-blender-versions` (it needs `zstd`); like the Unity script, it scans every local branch and skips existing tags. It reads compressed, plain and Git LFS `.blend` files and ignores `.blend1` backups.

No git hooks or `core.hooksPath` setting are needed: overriding `core.hooksPath` would switch off any hooks your machine already installs. If you set it for an earlier version of this template, undo it with `git config --unset core.hooksPath`.

### Template origin tags (games)

Every game made from this template (GitHub's **Use this template**, which `falcon-new-repo` also uses) gets a tag on its first commit naming the template commit it started from, for example `template/2026-11-21-d5efd2e`. Its annotation gives the full commit and how it was matched.

- The **Template origin tag** workflow (`.github/workflows/template-origin-tag.yml`, run by `.github/scripts/tag-template-origin`) adds it the first time a branch is pushed to the game. It finds the template commit with exactly the same files as the game's first commit, or, if that commit was changed, the template's last commit before the game was created. It does nothing in the template itself and nothing once the tag exists; it can also be started from the game's **Actions** tab.
- It needs the template to stay public (the game's workflow reads it without a token), and the game's organisation must let workflows push (`contents: write`).
- To see what changed in the template since a game started: `git log <the template commit>..main` in a clone of the template.
