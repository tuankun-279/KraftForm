# unity-mobile-game-template

A private GitHub template repo: a Unity **6000.0.76f1** mobile game skeleton, Android first. It holds the parts every
game of the studio needs, taken from Circuit Cube (a Unity puzzle game) and made generic in the namespace
`StudioTemplate`:

- theme (dark/light), responsive UI helpers and screen base classes
- localization (`Loc.T(key)`, English fallback)
- services: Firebase Analytics and Crashlytics, AdMob with UMP consent, Google Play Games sign-in and cloud save,
  Unity Gaming Services ranks with a daily-players count, in-app review and update prompts, haptics
- remote content download with cache and built-in fallback
- editor tools (build checks, atlas and UI import, screen sizes) and small tests
- tools for Firebase packages, Play uploads and the Cloud Code module
- docs and templates for the consoles, the store listing, the privacy policy and the first release

## Compile status

- 2026-11-28, Unity 6000.0.76f1 (Android target): the single-assembly version compiled with no errors and its 5
  EditMode tests passed. On the very first import, com.unity.2d.pixel-perfect may log converter errors once; they
  are gone after the editor reopens.
- 2026-12-01: the assemblies were split (Core, Services, UI, game, Editor, EditMode and PlayMode tests) and the port
  kit, save store, ad pacing, interstitials, Remote Config and project setup were added. **Not compiled yet**: the
  first open on the PC must compile with no errors and pass every test except `ProjectSettingsTests`, which passes
  after `Tools/StudioTemplate/Project/Apply Mobile Settings`.

## Remote Config keys

Game rules can change without an app update through Firebase Remote Config. The in-app defaults live in
`KraftServices.RemoteDefaults`. Values are read at start and again after each Remote Config fetch. Nothing changes
until a key is set in the console.

| Key | Type | Default | Range | What it does |
|---|---|---|---|---|
| `ads_enabled` | bool | false | - | Interstitial ads between levels on or off. |
| `ad_first_level` | int | 10 | never below 6 | First level after which an interstitial may show. |
| `ad_every_min` | int | 2 | - | Fewest eligible level ends between two interstitials. |
| `ad_every_max` | int | 3 | - | Most eligible level ends between two interstitials (random between min and max). |
| `ad_min_gap_sec` | int | 90 | - | Minimum seconds between two ads of any kind; also applies after a rewarded ad. |
| `ad_max_per_session` | int | 6 | - | Most interstitials per session. |
| `feature_hint_level` | int | 6 | 1..999 | Level the player must reach for the Hint button (the hand points at it once). |
| `feature_daily_level` | int | 7 | 1..999 | Level the player must reach for the daily challenge card and its streak on Home (hand once). |
| `hint_first_free` | bool | true | - | The player's first hint ever has no time penalty (the button reads "Hint (free)"). |
| `hint_penalty_sec` | number | 10 | 0..60 | Seconds added to the clock per hint. At 0 the button reads just "Hint" and no toast shows. Button and toast texts show the value. |
| `tutorial_enabled` | bool | true | - | The text-free level-1 guide for new players. When off, new players see the How to play screen before level 1 instead. |
| `hint_start` | int | 3 | 0..`hint_max` | Hints given once when the hint button unlocks (or on the update for a save already past it). |
| `hint_max` | int | 10 | 1..99 | Most hints a player can hold; rewards above it are lost. |
| `hint_ad_per_level` | int | 1 | 0..5 | Rewarded ads for a hint per level attempt when the player has none; 0 turns the ad off. |
| `streak_week_days` | int | 7 | 1..365 | Cycle days that are a multiple of this (below `streak_month_days`) give `streak_week_reward` hints: 7, 14, 21, 28 with defaults. |
| `streak_week_reward` | int | 1 | 0..10 | Hints on each week day of the cycle. |
| `streak_month_days` | int | 30 | 1..365 | Length of the streak cycle; its last day gives `streak_month_reward` hints (no week reward that day), then a new cycle starts (day 31 is cycle day 1). |
| `streak_month_reward` | int | 3 | 0..10 | Hints on the last day of each cycle. |
| `diff_step_levels` | int | 5 | 1..50 | Levels per difficulty tier on the ramp. Lower = harder sooner. |
| `diff_peak_tier` | int | 6 | 1..6 | Highest tier the ramp reaches (1 = easiest). The player's own offset may still go above it. |
| `diff_check_every` | int | 10 | 5..50, or 0 | Newly cleared levels between two difficulty checks; 0 turns the checks off and keeps the player's offset. |
| `diff_fast_ratio` | number | 0.75 | 0.1..1.5 | A check whose median time / expected time is below this, with few give-ups, makes the next levels one tier harder. Higher = more players move up. |
| `diff_slow_ratio` | number | 1.5 | 0.5..5, never below `diff_fast_ratio` | A check whose median is above this, or with many give-ups, makes the next levels one tier easier. |

- Safety rules kept in code: the first ad level is never below 6 (`AdPacing.MinFirstLevel`), and the minimum gap also
  starts after a rewarded ad. Out-of-range values are clamped in Core `Tuning.From`; a NaN or infinite penalty falls
  back to 10 s.
- Save safety: lowering `feature_hint_level` or `feature_daily_level` for a player already past it opens the feature
  at once (Home updates without a restart) and sends `feature_unlocked` once. Raising it never locks a feature the
  player already has.
- The twelve keys added on 2026-12-08 (`feature_hint_level`, `feature_daily_level`, `hint_first_free`,
  `hint_penalty_sec`, `tutorial_enabled`, `hint_start`, `hint_max`, `hint_ad_per_level`, `streak_week_days`,
  `streak_week_reward`, `streak_month_days`, `streak_month_reward`) are not created in the Firebase console yet. The
  app uses its defaults until a key is added there (Firebase console > Remote Config > Add parameter, same name and
  type) and published.
- Difficulty (Core `Difficulty`, 2026-12-23): the tier of a level is the ramp plus a saved offset of the player, which
  moves by at most one tier per check. The tier is fixed when the level is first started, so a change in the console
  only affects levels the player has not opened yet. Saves from before this rule keep the tiers of the levels they had
  opened, and their next level is at most one tier harder. Replays and the daily never count. Each check logs
  `difficulty_check` (`level`, `delta`, `offset`, `tier_next`, `ratio`, `give_ups`). The five `diff_*` keys are not
  created in the Firebase console yet.
- Hint wallet: each hint costs one from the wallet, and the player gets `hint_start` hints once when the hint button
  unlocks. With 0 hints, tapping the button shows a rewarded ad (placement `hint`, at most `hint_ad_per_level` per
  level attempt) and the hint is used at once; if no ad can be shown, the hint is granted anyway and
  `ad_unavailable` is sent. Daily streak rewards follow a cycle of `streak_month_days` days (owner rule 2026-12-08): +`streak_week_reward` on cycle days 7, 14, 21, 28 and +`streak_month_reward` on day 30, then a new cycle starts; the `hint_max` cap is set by the key above.

## Use this template (GitHub)

1. Open this repo on GitHub > **Use this template** > **Create a new repository**.
2. Owner: your account. Name: the game name. Visibility: **Private**.
3. Clone the new repo to the PC, for example `D:\Projects\Own_Project\<Game>`.
4. Continue with first-time setup below, then `templates/new-game-checklist.md`.

## First-time setup on the PC

1. Install **Unity Hub** and Unity **6000.0.76f1** with Android Build Support (OpenJDK, Android SDK and NDK).
2. In the repo root run:
   `powershell -ExecutionPolicy Bypass -File Tools/GetGooglePackages.ps1`
   It downloads the Firebase `.tgz` packages into `GooglePackages/`, which `Packages/manifest.json` references.
   The Firebase `.tgz` packages (app, analytics, crashlytics, remote-config 14.1.0) must be in `GooglePackages/`
   before the first open, because `Packages/manifest.json` references them.
3. Open the project folder in Unity Hub. The first import takes a while; `Library/` is created locally.
4. Rename the namespace `StudioTemplate` and the asmdefs (see "Assemblies" below) to the game name. Use the IDE
   rename so references survive; asmdef references are by name, so rename them in every asmdef and asmref too.
5. Create the URP asset: Assets > Create > Rendering > URP Asset (with 2D Renderer), saved in
   `Assets/Game/Settings`. Then run **Tools/StudioTemplate/Project/Apply Mobile Settings** (IL2CPP, ARM64, API 24+,
   portrait, Linear, Force Text, input handling, render pipeline in Graphics and every Quality level). Restart the
   Editor if it asks, run the tests, and commit `ProjectSettings/`.
6. Set up Smart Merge once per PC (see "Smart Merge" below).
7. Player Settings: company name, product name, package id (`<PACKAGE_ID>`). Create the keystore outside the repo.
8. Fill the VALUES table in `docs/console-setup/README.md` in a copy **kept outside git**, as you create each service.
9. Copy `templates/claude-settings.local.json` to `.claude/settings.local.json` (not committed).
10. Edit `CLAUDE.md` for the game.

## Assemblies

| Assembly | Folder | What may go in |
|---|---|---|
| `StudioTemplate.Core` | `Assets/Game/Scripts/Core` | Pure C#, `noEngineReferences`: rules, generators, solvers, PRNG, save format, pacing. No `UnityEngine`. Fast EditMode tests. |
| `StudioTemplate.Services` | `Services`, plus `Data` and `Localization` through `.asmref` | Platform services (Firebase, AdMob, Play, UGS), `RemoteContent`, `Loc`, `AppLifecycle`. References Core. |
| `StudioTemplate.UI` | `UI`, plus `Theme` through `.asmref` | Theme, screens, `LocText`, `Tweener`, safe area. References Core and Services. |
| `StudioTemplate` | `Assets/Game/Scripts/Game` (and any other folder without its own asmdef) | The game: app flow, board view, input. References all three. |
| `StudioTemplate.Editor` | `Assets/Game/Editor` | Editor tools and build checks. |
| `StudioTemplate.Tests.Editor` / `.Tests.PlayMode` | `Assets/Game/Tests/Editor`, `Assets/Game/Tests/PlayMode` | Tests. |

Rule: dependencies only point down (game → UI → Services → Core). If Core needs something from Unity, pass it in
(a path, a time, a random value) instead of referencing Unity.

## HTML5 port kit (Core)

The studio prototypes games in HTML5 first. A port must give the same levels, random streams and scores, so these
helpers cover the places where JavaScript and C# differ (golden vectors from Node in `JsMathTests`):

- `JsMath`: `Imul`, `Ushr` (`>>>`), `ToUint32`, `Round` (JS rounds .5 up; C# `Math.Round` rounds to even),
  `FloorDiv` (C# `/` truncates negatives), `PosMod`.
- `Mulberry32`: the prototypes' seeded generator, bit for bit.
- `StableSort`: JS `sort` is stable, C# `List.Sort` is not.
- `OrderedSet<T>`: JS `Set` iterates in insertion order, `HashSet` does not.
- `SafeFileStore`: main + backup + `.broken` save, the same flow as the prototypes' localStorage save.
- `AdPacing`: interstitial frequency rules (first level, never below 6, every N–M, 90 s minimum gap shared with rewarded ads, session cap).
  `OnEligibleEnd` returns a decision with the skip reason (`off`, `cap`, `gap`, `after_rewarded`).

The full method is the studio skill `html5-to-unity-port`.

## Smart Merge

`.gitattributes` sends scenes, prefabs and assets to Unity's YAML merge tool. Once per PC:

```
git config --global merge.unityyamlmerge.name "Unity SmartMerge"
git config --global merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.0.76f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config --global merge.unityyamlmerge.recursive binary
```

## Folder map

| Path | What |
|---|---|
| `Assets/Game/Scripts/Theme` | `Theme`, `GameTheme`, `SystemTheme`, `ThemeRole`, `ThemeSprite` |
| `Assets/Game/Scripts/UI` | `SafeAreaFitter`, `ResponsiveScaler`, `UIRoot`, `UIScreen`, `Tweener`, `LocText` |
| `Assets/Game/Scripts/Localization` | `Loc` (`Loc.T(key)`, `Loc.Register(lang, table)`, English fallback) |
| `Assets/Game/Scripts/Core` | `JsMath`, `Mulberry32`, `StableSort`, `OrderedSet`, `SafeFileStore`, `AdPacing` (pure C#) |
| `Assets/Game/Scripts/Services` | `AppLifecycle` (60 fps, background events), `Haptics`, `AppReview`, `AppUpdates`, `CrashReports`, `GameAnalytics` (queues events before Firebase starts, echoes to the Editor console), `RemoteFlags` (Firebase Remote Config with defaults), `AdsConfig`, `AdsGate` (UMP consent), `RewardedAds`, `InterstitialAds`, `CloudSave`, `Ranks` |
| `Assets/Game/Scripts/Game` | The game assembly (`GameInfo` placeholder) |
| `Assets/Game/Scripts/Data` | `RemoteContent`: manifest and content download, cache, built-in fallback |
| `Assets/Game/Editor` | `ProjectSetup` (mobile project settings and their check), `PlayGamesBuildCheck` (refuses a build with an empty Play Games web client id), `AndroidReleaseFixes`, `AtlasBuilder`, `UIAssetImporter`, `ScreenSizes` |
| `Assets/Game/Tests/Editor`, `Tests/PlayMode` | EditMode tests (Core vectors, save store, ad pacing, Loc, Tweener, Remote Config defaults, Remote Config tuning, project settings) and a PlayMode smoke test |
| `Tools/GetGooglePackages.ps1` | Downloads the Firebase packages into `GooglePackages/` |
| `Tools/PlayUpload` | `upload_play.py` and its README |
| `Tools/CloudCode` | Module `GameRanks`, `deploy.ps1`, `Deploy/daily_players.lb`, `Deploy/ranks.ac` |
| `docs/console-setup` | Play Console, Unity Dashboard, Firebase/AdMob guides, VALUES table, board templates |
| `templates` | New-game checklist, privacy policy, store listing, local Claude settings (see `templates/README.md`) |

## How `Ranks` behaves

- Signs in to Unity Gaming Services anonymously first, then links Google Play Games.
- Calls the Cloud Code module `GameRanks`. `CheckIn` counts the player once per launch on the `daily_players` board.
- `CheckIn` is skipped in the Editor and in development builds, so they never count as daily players.
- Editor and development builds use the UGS environment `development`; installs from Play use `production`.

## Unity MCP

`com.coplaydev.unity-mcp` is pinned to tag **v10.3.0** (2026-12-02). Keep the MCP server that the Claude app runs at the
same version; upgrade both together by changing the `#v...` tag in `Packages/manifest.json`.

## Not included

- `Library/` and other Unity-generated folders (Unity makes them on first open).
- Art: sprites, fonts, icons, store graphics. Make them per game.
- Gameplay: the template has no game, scenes or levels.
- `google-services.json` and `GoogleService-Info.plist`: download from Firebase; never commit.
- Keystores, passwords, service-account keys and the filled VALUES table: never in git.
- The Firebase `.tgz` packages: `Tools/GetGooglePackages.ps1` downloads them.

## Related repos

- [tuankun-279/studio-skills](https://github.com/tuankun-279/studio-skills): the studio's Claude skills. Read
  `skills/studio-skills-first` first.
- [tuankun-279/level-lab-kit](https://github.com/tuankun-279/level-lab-kit): the level design tool kit.

## Tóm tắt (Tiếng Việt)

- Đây là repo mẫu riêng tư cho game mobile Unity 6000.0.76f1, ưu tiên Android, lấy từ Circuit Cube và làm chung (namespace `StudioTemplate`).
- Dùng: GitHub > Use this template > tạo repo private, chạy `Tools/GetGooglePackages.ps1`, mở bằng Unity Hub, đổi tên namespace và asmdef theo tên game.
- Điền bảng VALUES trong `docs/console-setup/README.md` ở một bản nằm ngoài git; không đưa khóa, keystore, `google-services.json` vào git.
- Không có sẵn: Library, art, gameplay. Bản tách assembly ngày 01/12 chưa được biên dịch: lần mở đầu tiên trên PC phải biên dịch sạch và qua test.
- Sau khi mở: tạo URP Asset (with 2D Renderer), chạy Tools/StudioTemplate/Project/Apply Mobile Settings, commit ProjectSettings/.
- Làm theo `templates/new-game-checklist.md` đến bản closed testing đầu tiên.
