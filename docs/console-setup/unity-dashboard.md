# Unity Cloud Dashboard (Unity Gaming Services)

Dashboard: https://cloud.unity.com. Values are in the VALUES table in [README.md](README.md):
`<UGS_PROJECT_ID>`, `<UGS_ENV_ID_DEVELOPMENT>`, `<UGS_ENV_ID_PRODUCTION>`, `<PLAY_GAMES_WEB_CLIENT_ID>`.

## Environments

Use two environments: `development` and `production`.

- The Editor and development builds use `development`; installs from Play use `production` (the `Ranks` class picks it
  from the build type).
- The development environment has its own players, boards and Cloud Save data, so test runs never mix with real
  players.
- Deploy to `development` first, test, then deploy the same files to `production`.
- The Editor and development builds never call the daily check-in, so they never count as daily players.

## 1. Project and link (once)

1. Create the project for `<PRODUCT_NAME>` (or pick the existing one). Create the environment `development` next to
   the default `production`.
2. Unity Editor: Edit > Project Settings > Services: sign in, **Link** to that project. Note the project id in your
   VALUES table.
3. Package Manager: `com.unity.services.authentication`, `com.unity.services.leaderboards`,
   `com.unity.services.cloudcode` (they bring `com.unity.services.core`) are already in
   `Packages/manifest.json`. Check the versions when you start a game.

## 2. Player Authentication

- Identity providers > **Google Play Games**: client id (`<PLAY_GAMES_WEB_CLIENT_ID>`) and secret of the Play Console
  "Game server" credential ([play-console.md](play-console.md)). The owner types the secret.
- Anonymous sign-in stays on: the game signs in anonymously first, then links Play Games when the player signs in
  there.
- Player names: on (the game sets them through `Ranks`).

## 3. Leaderboards, Cloud Code, Cloud Save, access control

All of it is in files under `Tools/CloudCode/Deploy` and goes up in one command (see
[Tools/CloudCode/README.md](../../Tools/CloudCode/README.md)):

```
npm i -g ugs
ugs login                      # owner signs in, or a service account key kept on the PC only
ugs config set project-id <UGS_PROJECT_ID>
ugs config set environment-name development     # then production
powershell -ExecutionPolicy Bypass -File Tools/CloudCode/deploy.ps1
```

Service account for `ugs login` (Unity Cloud > Administration > Service Accounts > New, e.g. `<game>-deploy`),
Manage project roles on the game's project:

- Admin: Project Resource Policy Editor, Player Resource Policy Editor, Unity Environments Viewer.
- LiveOps: Cloud Code Editor, Leaderboards Admin, Cloud Save Editor.
- DevOps: none.

Then Add key; the owner runs `ugs login` > Service Account and pastes the key on the PC (never in git or chat). Delete
the key when deploys are done; make a new one next time.

What the template deploys:

- Module `GameRanks` (needs the .NET 6 SDK on the machine that deploys).
- Board `daily_players` (`Deploy/daily_players.lb`): unique players per day, reset daily, archived.
- Policy `ranks.ac`: players cannot post scores; only the module does, with the service token.
- Cloud Save needs no setup; the module may write protected player data.

Add the game's own boards from `templates/` ([new-mode-checklist.md](templates/new-mode-checklist.md)).

Edit `Deploy/daily_players.lb` before the first deploy: set `ResetConfig.Start` to a **future** UTC time that is
midnight of the day you want to count in. The `Schedule` cron runs in UTC; the template value resets once a day.
Assumption: pick the reset hour that matches the timezone of your main audience.

## 4. Check after deploying

- Leaderboards page lists the boards with the right sort and reset.
- Cloud Code > Modules shows `GameRanks` with its endpoints (`CheckIn` and the game's own).
- Run a development build on a test phone: Cloud Code logs show no error, and a play session creates entries only in
  the environment you expect.
- Free tier and prices: https://unity.com/products/gaming-services/pricing (check before the player count grows).

## 5. Players today

`daily_players` holds one entry per player who opened the game today: Dashboard > Leaderboards > `daily_players`,
number of entries. Past days are kept as archived versions of the board (Archive on). Only players on a build with the
check-in and a network connection are counted; a reinstall without Play Games makes a new anonymous player.
