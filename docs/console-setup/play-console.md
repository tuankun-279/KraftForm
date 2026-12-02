# Google Play Console

App: `<PRODUCT_NAME>` (`<PACKAGE_ID>`). The owner signs in; nothing here needs a password typed by anyone else.
Values are in the VALUES table in [README.md](README.md).

## 1. Create the app (once)

1. Play Console > Create app: name `<PRODUCT_NAME>`, default language English, type Game, Free.
2. Set up the app: Dashboard > "Set up your app" lists the required forms (privacy policy URL, ads declaration, app
   access, content rating, target audience, Data safety, store listing).
3. Play App Signing: accept it on the first upload. Copy the SHA-1 and SHA-256 of both the upload key and the app
   signing key (Setup > App signing) into Firebase and the Play Games Android credential.
4. Create the upload keystore (`<KEYSTORE_PATH>`) before the first build and back it up outside the repo.

## 2. Play Games Services

1. Play Console > Grow users > Play Games Services > Setup and management > Configuration. Create the project;
   its id is `<PLAY_GAMES_APP_ID>`.
2. Add an **Android** credential for the app (`<PACKAGE_ID>`) with the SHA-1 of the signing key (add the upload key
   too, for sideloaded test builds).
3. Saved games: **on** (cloud save, `Assets/Game/Scripts/Services/CloudSave.cs`).
4. Leaderboards and achievements here are **not used**: boards run on Unity Gaming Services.
5. In Unity: Window > Google Play Games > Setup > Android setup. Enter `<PLAY_GAMES_APP_ID>` and the web client id
   (section 3), then Setup.

## 3. Game server credential (for Unity Gaming Services sign-in)

1. Configuration > Credentials > **Add credential** > type **Game server**.
2. It asks for an OAuth client: create one in the linked Google Cloud project (`<GCP_PROJECT_ID>`), type
   **Web application** (no redirect URIs needed), then pick it and save the credential.
3. Copy the **client id** (`<PLAY_GAMES_WEB_CLIENT_ID>`) into:
   - Unity Editor: Window > Google Play Games > Setup > Android setup > **Web client ID**, then Setup (writes
     `mWebClientId` in `PlayGamesSettings.asset`; commit it, it is not secret).
   - Unity Cloud Dashboard > Player Authentication > Identity providers > Google Play Games: client id.
4. The **client secret** goes only into the Unity Cloud Dashboard field, typed by the owner. Never in git or chat.
5. **Publish** the Play Games configuration changes (Play Games Services > Publishing > Publish), or only testers
   can sign in. The first publish needs Properties filled: description, category, icon 512x512 and feature graphic
   1024x500.
6. `PlayGamesBuildCheck` (`Assets/Game/Editor`) refuses a build while the web client id is empty. Without the id a
   player signed in to Play Games never signs in to Unity Gaming Services: no leaderboards and no daily count.
   Circuit Cube shipped one build like that.

## 4. Data safety form (whenever data use changes)

App content > Data safety. Required for closed, open and production tracks; only apps on internal testing alone are
exempt. Keep it in step with the privacy policy (`templates/PRIVACY-template.md`).

Play's terms: *collected* = leaves the device, SDKs included; *shared* = goes to a third party that is not a service
provider acting for the developer. Treat Unity Gaming Services, Firebase and Play Games as service providers (confirm
that reading yourself); AdMob says itself that it collects **and shares**. Encrypted in transit: yes. A way to
request deletion: yes (the privacy policy, a contact address).

Starting draft for a game with the template's services. Adjust to what the build really does, then enter it.

| Data type | Source | Collected | Shared | Required or optional | Purposes |
|---|---|---|---|---|---|
| Personal info > User IDs | UGS player id, Play Games account | yes | no | required (anonymous id without Play Games) | App functionality, Analytics (daily player count) |
| Location > Approximate location | IP address: AdMob, Firebase Analytics | yes | yes (AdMob) | required | Advertising, Analytics, Fraud prevention |
| App activity > App interactions | AdMob, Firebase Analytics, daily check-in | yes | yes (AdMob) | required | Advertising, Analytics, Fraud prevention |
| App activity > Other user-generated content | player name on the boards | yes | no | optional (a name is generated) | App functionality |
| App activity > Other actions | taps, scores, saved progress | yes | no | required | App functionality |
| App info and performance > Crash logs | Crashlytics | yes | no | required | Analytics |
| App info and performance > Diagnostics | Crashlytics, AdMob | yes | yes (AdMob) | required | Analytics, Advertising, Fraud prevention |
| Device or other IDs | AdMob (advertising id, app set id), Firebase instance and installation ids | yes | yes (AdMob) | required | Advertising, Analytics, Fraud prevention |

- If the build contains the AdMob SDK it declares the AD_ID permission, so declare the advertising id even when
  ads are switched off remotely.
- Names, ranks and scores shown to other players on boards: declared as collected, not shared (Play's page does not say
  how public display counts).
- Daily check-in: no arguments are sent; the server stores one entry per player per day.
- Declare "none" for in-app purchases, Unity Analytics, Unity Ads and Cloud Diagnostics only if they are really off.
- Not checked here: Google's own data page for Analytics and Unity's for UGS. Read them before you submit.
- Remove rows for services the game does not use (no leaderboards: drop the name and score rows; no ads: drop the
  AdMob sharing).

## 5. Release

- The version code goes up in Player Settings for every upload (Play refuses a code it has seen, even from a draft).
- Build the signed AAB on the PC, then upload it:
  `py -3.12 Tools/PlayUpload/upload_play.py Builds/<name>.aab` (default track: Closed testing - Alpha, rolled out;
  `--draft` to check it in Play Console first). Release notes come from `StoreListing/release_notes.txt`. One-time
  setup of the upload account: [Tools/PlayUpload/README.md](../../Tools/PlayUpload/README.md).
- The first bundle of a new app is uploaded by the owner in the Play Console, because the API cannot create the app.
  Assumption: later bundles go through the script.
- Moving a code already in Play to another track is done in Play Console (Promote release) or with a track update
  through the API; `upload_play.py` uploads only.
- Bundles over 10 MB cannot be attached by browser automation tools: drag them in by hand or use the script.
- Production needs the owner's approval for every release.

### Pre-launch checks Play shows

- No deobfuscation file: fine if the game does not use R8/ProGuard.
- Native code without debug symbols and `android.hardware.screen.portrait` declared as required (keeps a game off
  Chromebooks, Play Games on PC and XR): `AndroidReleaseFixes` (`Assets/Game/Editor`) makes the feature
  `required=false` and puts the symbols into the bundle. Check both on the first bundle.

### Release log (keep it per game)

| Date | Track | Release (version name, code) | Notes |
|---|---|---|---|
| TODO | | | |
