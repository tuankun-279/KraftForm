# Templates

Files you copy or fill when you start a game from this template. None of them is code.

| File | What it is | What to do |
|---|---|---|
| `new-game-checklist.md` | Step-by-step list from "create repo from this template" to the first closed-testing release, including tracking, services, store listing, privacy and approvals | Work through it; tick the boxes in your copy |
| `PRIVACY-template.md` | Privacy policy with placeholders `<GAME_NAME>`, `<DEVELOPER_NAME>`, `<CONTACT_EMAIL>`, `<EFFECTIVE_DATE>`; lists Firebase Analytics, Crashlytics, AdMob with UMP consent, Unity Gaming Services, Google Play Games | Copy to `PRIVACY.md`, fill, delete unused sections, publish at a public URL, owner approves |
| `StoreListing/` | Play Store text templates and release notes (see its README) | Copy to `StoreListing/` in the game repo |
| `claude-settings.local.json` | Local Claude Code permissions for a game folder on the PC (pre-allows the computer-use access request). Contains no secrets and no machine paths | Copy to `.claude/settings.local.json`. That file is **not committed** (`.gitignore` excludes it) |

Related, outside this folder: `docs/console-setup/` (console guides, the VALUES table and the board templates).
