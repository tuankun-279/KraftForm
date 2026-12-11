# Building KraftForm for Android

## Build menus

Unity menu: **Tools > KraftForm > Build**.

- **Android Dev APK**: development build, debug signing, Google's test ads, FPS readout. For quick device tests.
- **Android Release APK (phone test)**: the release game as an `.apk`, signed with the upload key, real AdMob ids, no dev overlay.
  Install on a phone with `adb install -r <file>.apk`. Never uninstall first: that deletes the player's save.
- **Android Release AAB**: the bundle for Play Console. The owner uploads it himself; building is not uploading.

## Save dialog

Every menu first opens a Save dialog.

- Suggested name: `<productName>-<version>-vc<versionCode>.aab`, or `...-dev.apk` / `...-release.apk`
  (example: `KraftForm-0.2.0-vc2.aab`). The name and folder can be changed.
- The folder is remembered per build type (AAB, dev APK, release APK) in EditorPrefs on this PC.
  The first time it is `Builds/Android` under the project.
- Cancel builds nothing and changes no setting.

## Version before a Play upload

Project Settings > Player > Other Settings > Identification:

- **Version** (versionName), for example `0.2.0`.
- **Bundle Version Code**: must be higher than every code already uploaded to Play. 0.1.0 was code 1, 0.2.0 is code 2.

## Signing (release APK and AAB)

Two ways, checked in this order. Passwords are never written to any file.

1. **In the open Editor.** Project Settings > Player > Android > Publishing Settings:
   - Custom Keystore on.
   - Browse to the keystore file (`<KEYSTORE_PATH>`).
   - Type the keystore password.
   - Pick the alias.
   - Type the key password.

   When all four are filled, the build uses them and leaves them there. Unity does not save the passwords to disk;
   they last for that Editor session.
2. **Otherwise: `signing.local.json`** at the project root (gitignored):

   ```json
   { "keystore": "<KEYSTORE_PATH with forward slashes>", "alias": "<KEY_ALIAS>" }
   ```

   The passwords go in the environment variables `KF_KEYSTORE_PASS` and `KF_KEY_PASS`, set in the owner's own terminal.
   After the build, the keystore path, alias and passwords are cleared from Player Settings so they never reach git.

## Real AdMob ids

`ads.local.json` at the project root (gitignored):

```json
{
  "appIdAndroid": "<ADMOB_APP_ID>",
  "interstitialAndroid": "<ADMOB_INTERSTITIAL_UNIT_ID>",
  "rewardedHintAndroid": "<ADMOB_REWARDED_UNIT_ID>"
}
```

- `rewardedHintAndroid` is optional. Without it the hint ad uses Google's test unit.
- Used by release builds only. The app id is written into
  `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`, and `Assets/Game/Resources/AdsConfig.asset`
  is created with test ads off. Both are put back after the build.
- Without the file, a release build keeps Google's test ads.
- Ads are also switched on or off remotely by the Firebase Remote Config key `ads_enabled`.

## Firebase config

`Assets/google-services.json` (gitignored).

## Headless build (PowerShell)

Unity must be closed for this project. Example:

```powershell
$env:KF_KEYSTORE_PASS = Read-Host "Keystore password"
$env:KF_KEY_PASS = Read-Host "Key password"
& "C:\Program Files\Unity\Hub\Editor\6000.0.76f1\Editor\Unity.exe" -batchmode -projectPath <PROJECT_PATH> -buildTarget Android -executeMethod KraftForm.EditorTools.AndroidBuild.ReleaseAabBatch -outputPath Builds/Android/KraftForm-0.2.0-vc2.aab -logFile Logs/release.log
```

Other methods:

- `KraftForm.EditorTools.AndroidBuild.ReleaseApkBatch`
- `KraftForm.EditorTools.AndroidBuild.DevApkBatch`

Without `-outputPath`, the file goes to `Builds/Android` with the suggested name.
Exit code 0 means success; read the log file for errors.

## Common errors

| Message or symptom | Fix |
|---|---|
| "signing.local.json is missing" or "keystore not found" | Fill the keystore in Publishing Settings, or create `signing.local.json` with the right path (forward slashes). |
| "set KF_KEYSTORE_PASS and KF_KEY_PASS" | Type the passwords in Publishing Settings, or set the two variables in the same terminal that runs Unity. |
| Headless build fails at once, project locked | Close the Unity Editor that has the project open. |
| Play rejects the upload: version code already used | Raise Bundle Version Code. |
| Play says the bundle is signed with the wrong key | Use the upload keystore and alias registered for the app in Play Console. |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` on the phone | The installed app was signed with another key (for example a dev APK). Only then uninstall, and only after the owner agrees, because uninstalling deletes the save. |
