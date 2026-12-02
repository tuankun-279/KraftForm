# Play upload (Android Publisher API)

`upload_play.py` uploads a signed `.aab` to a Google Play testing track and rolls it out with the release notes in
`StoreListing/release_notes.txt`. Browser tools cannot attach a 100 MB bundle to Play Console, so releases go through
this script.

```
py -3.12 Tools/PlayUpload/upload_play.py Builds/<name>.aab                  # closed testing (alpha), rolled out
py -3.12 Tools/PlayUpload/upload_play.py Builds/<name>.aab --draft          # leave it as a draft to check in Play Console
py -3.12 Tools/PlayUpload/upload_play.py Builds/<name>.aab --track internal
py -3.12 Tools/PlayUpload/upload_play.py Builds/<name>.aab --package <PACKAGE_ID>
```

- Tracks: `internal`, `alpha` (Closed testing - Alpha, the default), `beta` (open testing). `production` is refused
  unless `--allow-production` is given, and production needs the owner's approval anyway.
- The version code must be higher than every code uploaded before (Player Settings > Android > Bundle Version Code).
- Release notes: `<en-US>`-style blocks, 500 characters at most each (`templates/StoreListing/release_notes.txt`).
- The service account key path comes from the environment variable `PLAY_SERVICE_ACCOUNT_JSON`
  (`<UPLOAD_SERVICE_ACCOUNT_KEY_PATH>`). Set `PLAY_SERVICE_ACCOUNT_JSON` once in the PC's user environment.
  TODO: check that the script's `PACKAGE` and default key path were made generic in this template (the code is edited
  separately); if not, always pass `--package <PACKAGE_ID>` and set the variable.
- The script only uploads. The first bundle of a new app is uploaded by hand in Play Console.

## One-time setup (the owner does this; no key ever goes into the repo)

1. Google Cloud Console (project `<GCP_PROJECT_ID>`, the one linked to Play Console, or a new one): APIs & Services >
   Library > **Google Play Android Developer API** > Enable.
2. IAM & Admin > Service Accounts > Create, e.g. `play-upload`. No Cloud roles needed. Keys > Add key > JSON.
   Save it outside the repo and set `PLAY_SERVICE_ACCOUNT_JSON` to its path.
3. Play Console > Users and permissions > Invite new users: the service account email
   (`play-upload@<GCP_PROJECT_ID>.iam.gserviceaccount.com`). App permissions: `<PRODUCT_NAME>` with **Release apps to
   testing tracks** (add "Release to production" only if production uploads are wanted). Send the invite.
4. On the PC: `py -3.12 -m pip install --user google-api-python-client google-auth`.

Check: `py -3.12 Tools/PlayUpload/upload_play.py <aab> --draft` should print the edit, the upload progress and
"committed"; the draft then shows in Play Console under the track.
