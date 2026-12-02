# Firebase and AdMob

Values used here are in the VALUES table in [README.md](README.md): `<FIREBASE_PROJECT_ID>`, `<PACKAGE_ID>`,
`<BIGQUERY_DATASET>`, `<ADMOB_APP_ID>`, `<ADMOB_REWARDED_UNIT_ID>`.

## 1. Project and app (once per game)

1. Firebase console > Add project `<FIREBASE_PROJECT_ID>`. Turn Google Analytics on and link or create the Analytics
   account.
2. Project settings > Your apps > Add app > Android, package `<PACKAGE_ID>`. Add the SHA-1 and SHA-256 of the upload
   key, and later the Play App Signing key (Play Console > Setup > App signing).
3. Download `google-services.json` and put it at `Assets/google-services.json`. **Do not commit it**
   (`.gitignore` excludes it). Replace it when the app or SHA keys change.
4. On the PC run `Tools/GetGooglePackages.ps1` once so the Firebase packages that `Packages/manifest.json` references
   exist in `GooglePackages/`.

## 2. Analytics

- All events go through `GameAnalytics.Log(name, params)` (`Assets/Game/Scripts/Services/GameAnalytics.cs`). Events
  logged before Firebase is up wait in a queue. In the Editor they only print to the console.
- Set the **tracking event set** before the first build (see the list in `templates/new-game-checklist.md`). Add game
  events to the same class, nowhere else.
- To see event parameters in reports, register them as custom dimensions: Analytics > Custom definitions > Create
  custom dimension (event scope), one per parameter you want to filter on.
- Live check: Analytics > DebugView, after
  `adb shell setprop debug.firebase.analytics.app <PACKAGE_ID>`.
- Consent: Analytics reads the choice the player made in Google's consent form (UMP, see section 4).

## 3. Crashlytics and BigQuery

- Crashlytics starts with the package; the game sets custom keys for what the player was doing. After a release
  build, check Crashlytics > the new version appears with crash-free users.
- BigQuery export (optional, for your own queries): Project settings > Integrations > BigQuery > Link. The dataset
  `<BIGQUERY_DATASET>` appears after the first day of export. A read-only service account
  (`<STATS_SERVICE_ACCOUNT_KEY_PATH>`, role BigQuery Data Viewer and Job User) can query it; the key stays on the PC and
  its path is given to scripts in the `GCP_SA_KEY` environment variable.
- Editor and development builds are not counted as daily players (the check-in in `Ranks` is skipped there). Analytics
  from those builds still goes to DebugView only when you turn it on.

## 4. AdMob and consent

1. AdMob > Apps > Add app (Android), linked to the Firebase project. Note `<ADMOB_APP_ID>`.
2. Create one **rewarded** ad unit: `<ADMOB_REWARDED_UNIT_ID>`.
3. Enter the app id in Assets > Google Mobile Ads > Settings. Enter the unit id in the `AdsConfig` asset
   (a ScriptableObject named `AdsConfig` in a `Resources` folder; create it from the Create menu, see
   `AdsConfig.cs`). While its "Use Test Ads" flag is on, or a unit field is empty, the game uses Google's public test
   unit, so a build never shows real ads by accident. Turn the flag off only after the real unit ids are in.
   Assumption: the template ships one field per ad placement (hint, undo); fill the same rewarded unit in each, or
   create one unit per placement.
4. AdMob > Privacy & messaging: create the GDPR message and the US states regulations message and publish them. The
   game shows the form through `AdsGate` (UMP) before the first ad request and offers "Privacy options" in settings.
5. Add the app's `app-ads.txt` on the developer website if you have one, and wait for the review before expecting
   real ads.
6. Show real ads only on devices that are not yours; clicking your own ads can suspend the account. Use test devices.

## 5. Nothing to set up for leaderboards

Leaderboards run on Unity Gaming Services ([unity-dashboard.md](unity-dashboard.md)). Firebase stays for analytics,
crashes and the optional BigQuery export.
