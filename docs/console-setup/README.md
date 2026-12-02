# Console setup (Play Console, Unity Cloud, Firebase, AdMob)

Per-game setup guides for every outside console the game depends on, and templates for the files that come back
into the repo. Use them when a game is set up for the first time, when a board or mode is added, or when you check
why a service is off. Circuit Cube is the worked example these guides come from.

**No secrets go in this folder or anywhere in git.** Client secrets, service-account keys, keystores and passwords are
typed by the owner in the console or kept on the PC.

## VALUES table (fill per game)

Copy this table to a file **outside git**, in a private folder outside every git repo (the same one that holds the keystore and service-account keys), and fill it as you
create each service. Every guide in this folder uses the placeholders in the first column. Only the rows marked
"no" in the last column are safe to commit; this template commits none of the filled values.

| Value | Where it comes from | Where it goes in the project | Secret? |
|---|---|---|---|
| `<PACKAGE_ID>` | You choose it (reverse-domain, lower case). Cannot change after the first Play upload. | Player Settings > Android > Package Name; the same id in the Firebase Android app, the Play Console app and `upload_play.py --package` | no, but keep the filled copy outside git |
| `<PRODUCT_NAME>` | You choose it. The name shown under the icon. | Player Settings > Product Name; Play Console app name; `docs/`, `templates/StoreListing/` | no |
| `<UGS_PROJECT_ID>` | Unity Cloud Dashboard > project settings, or Unity Editor > Project Settings > Services after linking | `ProjectSettings/ProjectSettings.asset` (`cloudProjectId`, written by linking); `ugs config set project-id` | no, but keep outside git |
| `<UGS_ENV_ID_DEVELOPMENT>` | Unity Cloud Dashboard > Settings > Environments, environment `development` | Editor and development builds use it through the Unity Services environment name `development`; `ugs config set environment-name development` | no, but keep outside git |
| `<UGS_ENV_ID_PRODUCTION>` | Same page, environment `production` | Play installs use it; `ugs config set environment-name production` | no, but keep outside git |
| `<FIREBASE_PROJECT_ID>` | Firebase console > Project settings | Inside `Assets/google-services.json` (downloaded from Firebase, not committed) | no, but keep outside git |
| `<GCP_PROJECT_ID>` | Google Cloud Console project linked to Play Console and Firebase (often the same as the Firebase project) | OAuth client for Play Games; service accounts; BigQuery | no, but keep outside git |
| `<BIGQUERY_DATASET>` | Firebase > Project settings > Integrations > BigQuery (Analytics export dataset, once linked) | Your own analytics queries; the stats service account reads it | no, but keep outside git |
| `<ADMOB_APP_ID>` | AdMob > Apps > App settings | Assets > Google Mobile Ads > Settings (stored in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`), Android app id | no, but keep outside git |
| `<ADMOB_REWARDED_UNIT_ID>` | AdMob > Apps > Ad units > rewarded | The `AdsConfig` asset (named `AdsConfig`, in a `Resources` folder); the code uses Google's test unit until "Use Test Ads" is off and the unit is filled | no, but keep outside git |
| `<PLAY_GAMES_APP_ID>` | Play Console > Play Games Services > Configuration (project id) | `Assets/GooglePlayGames/Resources/PlayGamesSettings.asset` (`mAppId`) | no |
| `<PLAY_GAMES_WEB_CLIENT_ID>` | Google Cloud Console > OAuth client of type Web application, picked in the Play Games "Game server" credential | Same asset (`mWebClientId`) and `ProjectSettings/GooglePlayGameSettings.txt`; also the UGS Google Play Games identity provider. `PlayGamesBuildCheck` refuses a build while it is empty | the id: no. The matching client secret: **yes**, never leaves the Unity Dashboard field |
| `<UPLOAD_SERVICE_ACCOUNT_KEY_PATH>` | Google Cloud > IAM > Service accounts > Keys > JSON, for the Play upload account | Environment variable `PLAY_SERVICE_ACCOUNT_JSON` read by `Tools/PlayUpload/upload_play.py` | **yes** (the key file); the path is a PC detail, keep it outside git |
| `<STATS_SERVICE_ACCOUNT_KEY_PATH>` | Google Cloud > IAM > Service accounts > Keys > JSON, for the read-only stats account (BigQuery viewer) | Environment variable `GCP_SA_KEY` read by your stats scripts | **yes** |
| `<CONTENT_BASE_URL>` | Where the game's content manifest is hosted (a GitHub raw URL, a CDN, or a bucket) | The scene field that feeds `RemoteContent.Sync`; the Cloud Code module `GameRanks` if it reads the same content | no |
| `<KEYSTORE_PATH>` | The Android upload keystore you create once per game (Unity Player Settings > Publishing Settings > Keystore Manager) | Player Settings > Publishing Settings. Passwords are typed in Unity, never saved in the project | **yes** (the keystore and its passwords); back it up |

Update the filled copy whenever a value changes.

## Guides

| Console | Page | Used for |
|---|---|---|
| Google Play Console | [play-console.md](play-console.md) | App, Play Games sign-in, cloud save, the "Game server" credential for UGS, Data safety, releases |
| Unity Cloud Dashboard | [unity-dashboard.md](unity-dashboard.md) | Authentication, Leaderboards, Cloud Code, Cloud Save, access control, environments |
| Firebase and AdMob | [firebase.md](firebase.md) | Analytics, Crashlytics, BigQuery export, AdMob and consent |

## Templates

- [templates/weekly-board.lb](templates/weekly-board.lb): a weekly board (ascending, keep best, Thursday reset).
- [templates/shape-board.lb](templates/shape-board.lb): a descending board that never resets. Copy to
  `Tools/CloudCode/Deploy/<board id>.lb` when a board is added.
- [templates/access-policy.ac](templates/access-policy.ac): players may not post scores themselves.
- [templates/new-mode-checklist.md](templates/new-mode-checklist.md): everything to touch when a game mode with its
  own board is added.

The first-day to first-release steps are in `templates/new-game-checklist.md` at the repo root of this template.
