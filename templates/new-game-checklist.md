# New game checklist

Copy this file into the new game's repo (or tick it in place) and work top to bottom. It runs from "create the repo
from this template" to the first closed-testing release. Console steps are in `docs/console-setup/`; the values you
collect go into the VALUES table kept **outside git** (`docs/console-setup/README.md`).

## 1. Repo and PC setup (Day 1, on the PC)

- [ ] GitHub: **Use this template** > new private repo `<game>`. Clone it to `D:\Projects\Own_Project\<Game>`.
- [ ] Read the studio skill `studio-skills-first` (account skill, or `tuankun-279/studio-skills`,
      `skills/studio-skills-first/SKILL.md`) and load the skills it names.
- [ ] Unity Hub: install Unity **6000.0.76f1** with Android Build Support (JDK, SDK, NDK). Open the folder.
- [ ] Run `powershell -ExecutionPolicy Bypass -File Tools/GetGooglePackages.ps1`, then open the project (Unity
      resolves `GooglePackages/*.tgz`).
- [ ] Rename the namespace `StudioTemplate` and the asmdefs (`StudioTemplate`, the test asmdef) to the game name.
      Rename with the IDE or Unity so GUID references survive; do not move assets in Explorer.
- [ ] Create the URP asset (Assets > Create > Rendering > URP Asset (with 2D Renderer), in `Assets/Game/Settings`),
      run **Tools/StudioTemplate/Project/Apply Mobile Settings**, restart the Editor if asked, and commit
      `ProjectSettings/`. `ProjectSettingsTests` must pass.
- [ ] Smart Merge set up on the PC (README, "Smart Merge").
- [ ] Player Settings: company, product name (`<PRODUCT_NAME>`), package id (`<PACKAGE_ID>`), Android only, IL2CPP,
      ARM64, minimum API level as the game needs, portrait/landscape as the game needs.
- [ ] Create the keystore (`<KEYSTORE_PATH>`) outside the repo; back it up; passwords are typed in Unity only.
- [ ] Copy `templates/claude-settings.local.json` to `.claude/settings.local.json` (not committed).
- [ ] Fill the first rows of the VALUES table (`<PACKAGE_ID>`, `<PRODUCT_NAME>`).
- [ ] Edit `CLAUDE.md`: game name, folder map additions, the game's own rules.
- [ ] Check that the Editor compiles with no errors and the EditMode and PlayMode tests pass (Window > General >
      Test Runner).
- [ ] Commit the rename as the first commit of the game.

## 2. Look and gameplay

- [ ] Mockups first (a Design canvas or cheap procedural demo); the owner approves before real art.
- [ ] Art from the studio art pipeline (skill `chatgpt-art-pipeline`), cut to match the mockup, imported with
      `UIAssetImporter`; build atlases with `AtlasBuilder`.
- [ ] UI in prefabs only (canvas 1080x1920, `SafeAreaFitter` root, `ResponsiveScaler`), colours from `GameTheme`
      (dark and light), TextMeshPro with the project font. Check 16:9, 20:9 and 4:3 (`ScreenSizes`).
- [ ] Texts through `Loc.T(key)`, with English as the fallback; register other languages with `Loc.Register`.
- [ ] Gameplay code: pure rules, generators and save format in `Assets/Game/Scripts/Core` (no UnityEngine, with
      EditMode tests); views, input and app flow in `Assets/Game/Scripts/Game`. Keep the generic services untouched
      where possible.
- [ ] Ported from an HTML5 prototype? Follow the studio skill `html5-to-unity-port` (golden vectors first, parity
      table, screen-by-screen screenshots against the prototype).
- [ ] Performance targets set in the game's plan (60 fps, no GC allocation per frame in play) and checked on a
      low-end phone.

## 3. Tracking (from build 1, not later)

Events can only be counted from the build that sends them. Do this before the first upload.

- [ ] Player-tracking event set logged through `GameAnalytics.Log`. Assumption: the set below is the minimum; keep
      the names stable across games so reports can be reused.
  - [ ] session and install: Firebase's automatic `first_open` and `session_start`, plus an app-version user property
  - [ ] progression: `level_start`, `level_complete`, `level_restart` (parameters: level id, moves, seconds)
  - [ ] help use: hint and undo (or the game's equivalents) with the level id
  - [ ] ads: rewarded ad offered, shown, completed, failed (placement)
  - [ ] sign-in: `cloud_signin`, `cloud_pull`, `ranks_signin`
  - [ ] first-time funnel steps (tutorial started, tutorial finished)
- [ ] **Daily players from build 1**: `Ranks` signs in anonymously, links Play Games, and calls the Cloud Code
      endpoint `CheckIn` once per launch. The board `daily_players` counts unique players per day. The check is
      skipped in the Editor and development builds, so test runs never count.
- [ ] Register the event parameters as custom dimensions in Firebase (Analytics > Custom definitions).
- [ ] Check events live in DebugView on a phone before the release build.
- [ ] Crashlytics shows the first version after the first run of the release build.

## 4. Services (fill the VALUES table as you go)

- [ ] Google Cloud project (`<GCP_PROJECT_ID>`) and Play Console app (`docs/console-setup/play-console.md`).
- [ ] Firebase project (`<FIREBASE_PROJECT_ID>`): Analytics, Crashlytics, optional BigQuery export
      (`<BIGQUERY_DATASET>`). Put `google-services.json` at `Assets/` (not committed). See `firebase.md`.
- [ ] AdMob app and rewarded unit (`<ADMOB_APP_ID>`, `<ADMOB_REWARDED_UNIT_ID>`); AdMob Privacy & messaging (UMP)
      published. Keep "Use Test Ads" on until the real ids are in.
- [ ] Play Games Services project (`<PLAY_GAMES_APP_ID>`): Android credential, Game server credential
      (`<PLAY_GAMES_WEB_CLIENT_ID>`), published. `PlayGamesBuildCheck` refuses a build without the web client id.
- [ ] Unity Gaming Services (`<UGS_PROJECT_ID>`, environments `development` and `production`): Authentication
      with Google Play Games, Leaderboards, Cloud Code, access policy (players cannot post scores).
      `docs/console-setup/unity-dashboard.md`.
- [ ] Deploy `Tools/CloudCode/deploy.ps1` to `development`, test, then `production`.
- [ ] Play upload service account (`<UPLOAD_SERVICE_ACCOUNT_KEY_PATH>`): `Tools/PlayUpload/README.md`.
- [ ] Optional stats service account (`<STATS_SERVICE_ACCOUNT_KEY_PATH>`, env var `GCP_SA_KEY`).
- [ ] Remote content (`<CONTENT_BASE_URL>`): host the manifest, point the scene field at it, keep a built-in fallback.
- [ ] Confirm `git status` shows no key, keystore, `google-services.json` or filled VALUES table.

## 5. Store listing, privacy and compliance

- [ ] Privacy policy: copy `templates/PRIVACY-template.md`, fill the placeholders, publish it at a public URL
      (GitHub Pages or the repo's rendered file), add the URL to Play Console.
- [ ] Store listing text: `templates/StoreListing/listing-en.md` (title up to 30 characters, short description up to
      80, full description up to 4000). Other languages as separate files.
- [ ] Graphics: icon 512x512, feature graphic 1024x500, at least 2 phone screenshots (take them from a phone or the
      PC), checked against `templates/StoreListing/README.md`.
- [ ] Release notes in `StoreListing/release_notes.txt` (500 characters per language at most).
- [ ] Play Console forms: ads declaration, app access, content rating, target audience, Data safety (draft in
      `play-console.md`; remove rows for services the game does not use), government and financial-feature
      declarations as shown.
- [ ] Data safety answers match the privacy policy and the actual SDKs in the build.

## 6. Approvals (the owner decides each one)

- [ ] Plan approved before code; mockup approved before art.
- [ ] No release build until the art for that stage is final, unless the owner asks.
- [ ] Owner approves the privacy policy text and the Data safety answers before they are submitted.
- [ ] Owner approves each publish: Play Games configuration, store listing, every track release.
- [ ] Production is never rolled out without a written yes from the owner.

## 7. First closed-testing release

- [ ] Version code above any earlier upload; version name set.
- [ ] Release AAB signed with the keystore, built on the PC (development build off, ads test flag as agreed).
- [ ] Check the bundle: portrait feature `required=false`, symbols included (`AndroidReleaseFixes`).
- [ ] First upload by hand in Play Console (internal testing); later uploads:
      `py -3.12 Tools/PlayUpload/upload_play.py Builds/<name>.aab` (add `--draft` to review first).
- [ ] Testers added (an email list or a Google group) on the closed track; opt-in link sent.
- [ ] Phone test of the build from Play: sign-in, cloud save, leaderboards, rewarded ad, first launch counted in
      `daily_players`, events in Firebase, Crashlytics version listed.
- [ ] Log the release in `play-console.md` (release log table).
- [ ] iOS (later): on the Mac, pull the branch, open the Unity-exported Xcode project, archive, upload to App Store
      Connect. No game edits on the Mac.
