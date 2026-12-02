# Cloud Code module `GameRanks` and board files (Unity Gaming Services)

The game never writes a score itself. It sends the result of a run to the Cloud Code module `GameRanks`, which checks
it with the game's rules and posts the score to a leaderboard with the service token. Players cannot post scores
themselves: `Deploy/ranks.ac` denies it.

## What is here

| Path | What |
|---|---|
| `GameRanks/` | The C# module (`GameRanks.csproj`, `GameRanks.sln`, `Ranks.cs`). Needs the .NET 6 SDK |
| `Deploy/ranks.ac` | Access policy `PlayersCannotPostScores` |
| `Deploy/daily_players.lb` | Board of unique players per day, reset daily, archived |
| `Deploy/GameRanks.ccmr` | Module reference for `ugs deploy` from the Unity editor |
| `deploy.ps1` | Builds the module, packs it, and runs `ugs deploy` with the module and `Deploy/` |

Board templates for the game's own modes are in `docs/console-setup/templates/`
(`new-mode-checklist.md` lists every file to touch).

## Endpoints

Called from the game's `Ranks` class with `CallModuleEndpointAsync("GameRanks", ...)`.

- `CheckIn()`: no arguments. The game calls it once per launch after sign-in (and again if it stays open past the
  daily reset). It posts 1 for the player on `daily_players` and answers the number of unique players today. The game
  skips it in the Editor and in development builds, so they never count as daily players.
- Score endpoints for the game's own modes: TODO per game. Each takes the run (for example the taps and the time),
  replays or validates it on the server, keeps the player's best in protected Cloud Save data, posts the score and
  answers a `RankReply`. Add the board file and the id in `Ranks` and in the module together.

If the module reads published content (for example to check a level), point its content base URL at
`<CONTENT_BASE_URL>`. Assumption: set this constant in `GameRanks/Ranks.cs` per game.

## Environments

- Editor and development builds use the UGS environment `development` (`<UGS_ENV_ID_DEVELOPMENT>`); Play installs use
  `production` (`<UGS_ENV_ID_PRODUCTION>`). Deploy to `development` first.

## Deploy

1. Unity Cloud Dashboard: project `<UGS_PROJECT_ID>` linked to the Unity project; Authentication (Google Play Games
   provider with the Play Console "Game server" credential), Leaderboards and Cloud Code turned on
   ([../../docs/console-setup/unity-dashboard.md](../../docs/console-setup/unity-dashboard.md)).
2. Install the UGS CLI: `npm i -g ugs`. Then:
   ```
   ugs login
   ugs config set project-id <UGS_PROJECT_ID>
   ugs config set environment-name development
   ```
3. Run the script (PowerShell, from the repo root):
   ```
   powershell -ExecutionPolicy Bypass -File Tools/CloudCode/deploy.ps1
   ```
   It publishes the module (`GameRanks.csproj`, .NET 6 SDK), zips it into `Build/GameRanks.ccm` and runs `ugs deploy`
   with it and `Deploy/`. The CLI on its own does not build the `.ccmr` reference outside the Unity editor ("No content
   deployed"), hence the script.
4. Switch the environment (`ugs config set environment-name production`) and run the script again.

Notes:

- UGS refuses a board whose `ResetConfig.Start` is already in the past. The script leaves such a file out (the board
  already exists and keeps its schedule). A new board always needs a future `Start`.
- Edit `Deploy/daily_players.lb` before the first deploy: set `Start` to a future UTC time at the reset hour you want.
- Keep service-account keys for `ugs login` outside the repo and delete them after the deploy.
- `Build/`, `bin/` and `obj/` are not committed.

## Players today

`daily_players` counts every player who opened the game today, within seconds. To see it: Unity Cloud Dashboard >
Leaderboards > `daily_players`: the number of entries is today's unique players. Past days are kept as archived
versions of the board (Archive on). Only players on a build with the check-in and a network connection are counted; a
reinstall without Play Games makes a new anonymous player.
