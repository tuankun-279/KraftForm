# New mode checklist

When a game mode (a set of levels, a shape, a category) gets its own leaderboard:

- [ ] Copy `templates/shape-board.lb` (descending, never reset) or `templates/weekly-board.lb` (ascending, resets on a
      schedule) to `Tools/CloudCode/Deploy/<board id>.lb`. Set `Name`. For a reset board set `ResetConfig.Start` to a
      **future** UTC time: UGS refuses a start in the past.
- [ ] Add the board id to the score code that builds it (the game's `Ranks` class and the matching endpoint in the
      `GameRanks` module), so the game and the module agree on the id.
- [ ] If the module checks the submitted run, add the rule for the new mode there. Players cannot post scores
      themselves (`Deploy/ranks.ac`); only the module does, with the service token.
- [ ] Deploy: `powershell -ExecutionPolicy Bypass -File Tools/CloudCode/deploy.ps1` (development environment first,
      then production).
- [ ] Play one winning run in a development build: the board gets a row and the Cloud Code logs show no error.
- [ ] Nothing to change in Play Console or Firebase. Add the new analytics events of the mode to the tracking set
      before the build, not after.
- [ ] If the mode shows scores or names to other players, check the Data safety answers and the privacy policy still
      match.
