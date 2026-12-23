# Parity with the HTML5 reference v9.1

The HTML5 file `Reference/html5/index.html` (v9.1) is the spec. Every difference between it and the Unity port must be an owner decision or a known bug, and is listed below with its date. The inventory lists each reference item, its Unity owner and the proof that it matches.

Proof is one of: a test name, a screenshot pair (`compare-<name>-1080x1920.png` in the owner's shots folder), or "device test 2026-12-03". An item with weaker proof says so ("code review").

## Inventory

### Rules and generation

| Item | Reference v9.1 | Unity owner | Proof |
|---|---|---|---|
| PRNG mulberry32, hash2 | core JS | Core `JsMath.Mulberry32`, `Hash` | `PuzzleGoldenTests.Prng_StreamsMatch`, `Hash2_Matches` |
| 33 fixed-orientation shapes | `RAW` | Core `Shapes` | `PuzzleGoldenTests` (build vectors) |
| 6 tiers, tierFor | `TIERS`, `tierFor` | Core `Rules` | `PuzzleGoldenTests.TierFor_Matches` |
| Level generator (3 silhouettes, shared pool), solution counter | `buildLevel`, `countSolutions` | Core `LevelGenerator` | `PuzzleGoldenTests` (54 build + 18 generate cases, count) |
| Daily level per local day | `generateDaily`, `dayKey` | Core `LevelGenerator.GenerateDaily`, `AppFlow.TodayKey` | `PuzzleGoldenTests.Daily_Matches` |
| Batch verdict | `judgeBatch` | Core `Adaptive`, `Progress.Judge` | `PuzzleGoldenTests.JudgeBatch_Matches`, `ProgressTests` |
| Difficulty of numbered levels (ramp, offset, check every 10 levels) | none (owner rule 2026-12-23; the reference's `tierFor` and `judgeBatch` stay for the golden vectors, the batch summary and older saves) | Core `Difficulty`, `Progress.OpenLevel` / `TierOf`, `Tuning` | `DifficultyTests`, `DifficultyPlayTests` |
| Stars | `rateOf` | Core `Progress.Rate` | `ProgressTests.Rate_MatchesTheReference` |
| Save v1 with .bak and .broken | `store`, `validSave`, `freshSave` | Core `Progress`, `SafeFileStore`; Game `SaveCodec`, `SaveService` | `ProgressTests.Json_RoundTrips_AndRejectsDamage`, `Service_RestoresFromTheBackup_OrResets_AndKeepsTheBrokenCopy` |

### Play

| Item | Reference v9.1 | Unity owner | Proof |
|---|---|---|---|
| Place, lift, swap, finished shapes return pieces | `place`, `lift`, `checkTargets` | Core `LevelSession` | `LevelSessionTests` |
| Clock starts at the first piece touch, pauses in background | `startClock`, `pause`, `visibilitychange` | Core `LevelSession.StartClock`, `PlayController` | `BoardInputTests.Press_StartsTheClock_BeforeAnyPlacement`, `PlaySceneTests.GoingToTheBackground_PausesTheClock_AndCoversTheBoard` |
| Hint +10 s, one at a time (still +10 s and one at a time; the button opens at level 6 and the first hint ever is free; owner rule 2026-12-08, differs from v9.1) | `hint`, `hintPending` | `LevelSession.UseHint`, `PlayController` | `LevelSessionTests`, `FeatureUnlockTests`, compare-play |
| Board layout, tray slots, zoom 1x-2x, snap (JS rounding) | `resize`, `applyZoom`, `zoomAt`, `snapAt` | Core `BoardLayout` | `BoardLayoutTests` |
| Drag, tap back, tray tap toast, 6 px threshold, touch lift 0.7 cell, pinch, wheel, double tap reset | pointer handlers | Core `BoardInput`, Game `PointerFeed` | `BoardInputTests`, `PlaySceneTests` (mouse play-through), device test 2026-12-03 |
| Board drawing (walls, dashed silhouettes with glyphs, lit shapes with flash, folded cells, hint outline, snap preview) | `draw()` | Game `BoardView` | compare-play-chips, compare-tutorial |
| Level 1 hand guide (no text since 2026-12-08, 3 steps; differs from v9.1) | `tutStart`, `tutSync`, `tutEnd` | `TutorialGuide` (Core), `PlayController`, `BoardView.DrawGuide` | `TutorialGuideTests`; compare-tutorial (now differs from the reference on purpose) |

### Screens and popups

| Item | Reference v9.1 | Unity owner | Proof |
|---|---|---|---|
| Home | `#home` | `HomeView`, `AppFlow.RenderHome` | compare-home |
| How to play | `#howto` | `HowtoView` | compare-howto |
| Play HUD (pause top-left, level, timer, chips, hint, toast) | `#play` | `PlayHud` | compare-play-chips |
| Pause, Leave level?, Give up confirm | `#pauseOv`, `#quitOv`, `#confirmOv` | `PopupView`, `AppFlow` | compare-pause, compare-quit, compare-giveup-confirm, `PlaySceneTests.GiveUp_AsksFirst_ThenReplaysTheSameLevel` |
| Clear popup (stars, cheer, time, new best, splits, paper triangle burst) | `#cele` | `ResultView` | compare-result |
| Settings (sound, vibration, language, reset with confirm) | `#settings`, `#resetOv` | `SettingsView` | compare-settings, compare-reset |
| Save notice | `#saveOv` | `PopupView` SaveNotice | compare-save-restored |
| Batch complete and make 20 levels | `#batch`, `openBatch` | `BatchView`, `AppFlow.OpenBatch` | compare-batch |
| Level map, crane flight, Replay/Next | `Map2` | Core `MapModel`, Game `MapController` | `MapModelTests` (regions match for 15 seeds), `PlaySceneTests.FirstClear_OpensTheMap_AndTheCraneFliesToTheNextLevel`, compare-map, compare-map-fly, `MapReplayTests` (Replay after a clear, disabled on a later visit and after a restart, node tap starts an old level), replay-on / replay-off screenshots in vi and en (Logs/replay-shots, 1080x1920 and 720x1600) |

### Transitions (owner pick E, 2026-12-07)

Six moments of the triangle-tile transition. Screenshots: Logs/transition-shots/<name>-mid and -end at 1080x1920 and 720x1600 (owner's PC, not in git).

| Moment | Reference v9.1 | Unity owner | Proof |
|---|---|---|---|
| Home -> Map (forward: the old screen's 224 tiles flip away from the tapped button, 400 ms each, wave 373 ms) | screen switches at once | `ScreenTransition`, `TriangleTilesGraphic`, Core `TriangleTiles` | `TransitionTests.EveryTransition_EndsOnTheTargetScreen_WithInputOn`, `TransitionCoreTests`, shots 1-home-to-map |
| Map -> Play (forward, from the Next button; the clock still starts at the first piece touch) | screen switches at once | `ScreenTransition`, `AppFlow.Go` | `TransitionTests.EveryTransition_EndsOnTheTargetScreen_WithInputOn`, shots 2-map-to-play |
| Pause open / close (diamond clip: point -> diamond -> card, 613 ms; close 320 ms back to the pause button; scrim fade 293 / 320 ms) | popIn 0.26 s | `PopupMotion`, `DiamondClipGraphic` | `TransitionTests.TileFrame_DoesNotAllocate`, shots 3-pause-open, 3-pause-close |
| Level clear (28 paper triangles `ui_tri_paper` in the six piece-colour roles burst from the board centre, 1067 ms; the result card opens with the diamond clip at the same time) | 16 paper bits, celeIn 0.35 s | `WinBurst`, `ResultView`, `PopupMotion` | `TransitionTests.LevelClear_ResultToMap_ThenTheCraneFlies`, shots 4-level-clear |
| Result -> Map (back: the new screen's tiles flip in from the screen centre over the old screen, 507 ms each; the crane takes off only after it ends) | screen switches at once | `ScreenTransition`, `MapController` hold | `TransitionTests.LevelClear_ResultToMap_ThenTheCraneFlies`, `PlaySceneTests.FirstClear_OpensTheMap_AndTheCraneFliesToTheNextLevel`, shots 5-result-to-map |
| Map -> Home (back, from the back button) | screen switches at once | `ScreenTransition` | `TransitionTests.EveryTransition_EndsOnTheTargetScreen_WithInputOn`, `TransitionTests.TwentyTransitions_ReleaseEveryTexture`, shots 6-map-to-home |

### Services

| Item | Reference v9.1 | Unity owner | Proof |
|---|---|---|---|
| Analytics events and parameters | `track()` | `KraftTrack` | code review (names match the `track()` calls) |
| Remote Config defaults | `RC` | `KraftServices.RemoteDefaults`, `Tuning` (Core) | `TuningTests`, `StagedUnlockTests` |
| Interstitial pacing (first level never below 6; a rewarded ad also starts the 90 s gap; skip reasons `off`, `cap`, `gap`, `after_rewarded`, `not_loaded`) | `Ads.afterClear` | Core `AdPacing` (`RewardedShown`), `AppFlow.AdAfterClear`, `ad_interstitial` and `ad_interstitial_skipped` events | `AdPacingTests` |
| Staged unlocks (hint at 6, daily at 7; the levels are Remote Config keys `feature_hint_level` / `feature_daily_level`) | none (studio rule 2026-12-08) | Core `Features`, `Progress.CheckUnlocks`, `AppFlow`, `PointerHand` | `FeatureUnlockTests`, `TuningTests` |
| Hint wallet: start hints, a rewarded ad at 0 hints (one per attempt), daily streak rewards by 30-day cycle (+1 on days 7, 14, 21, 28, +3 on day 30, then a new cycle), cap | none (owner rule 2026-12-08) | Core `HintWallet`, `Progress.Hints`, `PlayController.UseHint`, `AppFlow` | `HintWalletTests`, `HintWalletPlayTests` |
| Streak chip on Home and streak popup (owner pick N5 paper fan with the N1 30-day strip, 2026-12-08): a seven-pleat fan of this week (played red with a tick, missed short stub, today red edge, future kraft), the streak, today's state, "n/30 days" strip with the "+3" tag, next reward, hints held, one button; the fan opens after the first daily clear of the day | none (Unity only; the HTML5 reference keeps its old streak box) | Core `StreakCalendar`, `StreakChip`, `StreakPopup`, `FanPleat`, `AppFlow.OpenStreak`, `PlaySceneBuilder.Streak` | `StreakCalendarTests`, `StreakPopupPlayTests`, `PlayShotTests.Streak` |
| Sound cues | `sfx()` | `SfxBuilder` WAV assets, `Sfx` | code review |
| Haptics | `buzz()` | `Haptics` | device test 2026-12-03 |

### Texts

| Item | Reference v9.1 | Unity owner | Proof |
|---|---|---|---|
| All STR keys vi and en | `STR` | `KraftText` | `LocTests`; screenshots |

## Known differences (owner-approved)

| Date | Area | Reference v9.1 | Unity | Why |
|---|---|---|---|---|
| 2026-12-02 | Board zoom | One finger only drags pieces; panning needs two fingers. | When zoomed in (>1x), a one-finger drag that starts on empty board space pans the board after the 6 px threshold. A touch on a piece still drags it. Two fingers still pinch. Double tap still resets to 1x. At 1x nothing changes. | Owner (Tuan) found two-finger panning awkward on a phone. |
| 2026-12-03 | Pause > Give up and replay | Replays at once; the confirm card `#confirmOv` exists but is never opened. | Opens the confirm popup "Give up this level?". Give up and replay restarts the same level (give-up counted). Keep playing returns to the Pause card. | Owner (Tuan) asked for a confirmation popup. |
| 2026-12-03 | Settings | Shows "Progress is saved on this device only. Reinstalling loses it." under Reset progress | The line is not shown | Owner (Tuan) asked to remove it. |
| 2026-12-03 | Settings | no privacy options | A "Privacy options" button shows where Google's consent rules require it | Needed by the consent form (UMP). |
| 2026-12-07 | Screen and popup transitions | Screens switch at once; popups pop in (0.26 s); 16 paper bits on a clear | Triangle-tile screen transitions, diamond-clip popups and a 28-triangle burst on a clear (see "Transitions"). Input is blocked while one runs; a second tap is ignored. Full motion always, no reduced-motion variant. | Owner (Tuan) picked direction "E, triangle tiles". |
| 2026-12-07 | Map Replay button | Replay (last cleared level) always works on every map visit (`replayIdx = flyFrom != null ? flyFrom : save.unlocked - 1`). Labels "Replay Level {n}" / "Chơi lại Màn {n}" and "Next · Level {n}" / "Chơi tiếp · Màn {n}". | The map bottom bar keeps only Replay and Next. Replay works only on the map visit right after a clear (Result -> Map) and replays that level. On any later visit, and after an app restart, Replay stays in the same place but is disabled (alpha 0.5) and only Next works; old levels are replayed by tapping their node on the map. Session state only, nothing saved. Analytics unchanged. The labels are the action only, without the level number: "Replay" / "Chơi lại" and "Next" / "Chơi tiếp" (the "Make 20 new levels" label for a pending batch is unchanged). | Owner (Tuan) asked for it. |
| 2026-12-07 | First batch size | Every batch has 20 levels; a new player starts with levels 1-20. | The first batch has 50 levels; every later batch still has 20 and is made the same adaptive way after a batch is finished. Levels 1-20 are unchanged (same seeds and tiers, golden vectors untouched). Levels 21-50 keep climbing one tier every 7 levels, capped at tier 3 (Rules.FirstBatchPeakTier). The batch verdict covers all 50 levels and its give-up limits scale with the batch size (at most 5 for +1, 15 or more for -1, instead of 2 and 6 for 20 levels). The save stores the first batch size (firstBatch): an older save still in its first batch is topped up to 50 with progress and best times kept; an older save that already made a second batch keeps 20 so its later levels do not move. Proof: FirstBatchTests, ProgressTests.LastLevelOfABatch_EndsTheBatch_AndPlayWaitsForTheNextOne. | Owner (Tuan) asked for 50 base levels. |
| 2026-12-07 | Finished batch label | Home Play and map Next say "Make 20 new levels" / "Sinh 20 màn mới" when every level is cleared. | They say "Upcoming levels" / "Màn sắp tới". The button on the batch summary screen says the same (it then makes the next 20 levels as before), and the ribbon above the clouds on the map says "Ready to part the clouds: upcoming levels" / "Sẵn sàng vén mây: màn sắp tới" (the reference: "Ready to part the clouds: make 20 new levels" / "Sẵn sàng vén mây: tạo 20 màn mới"). Proof: MapReplayTests.FinishedBatch_ShowsUpcomingLevels_OnHomeAndMap, upcoming-levels and batch-summary screenshots in vi and en (Logs/replay-shots, 1080x1920 and 720x1600). | Owner (Tuan) asked for an "upcoming levels" style label. |
| 2026-12-08 | Level-1 guide | The level-1 guide uses three text cards and a "Start the clock" button. | The guide has no text: the three text cards and the "Start the clock" button are gone. Step 0: a hand and an outline glide the first piece. Step 1: the outline pulses on the remaining piece and its empty cells. Step 2: the pieces of the finished shape fly back to the tray and the hand drags one of them to shape 2. The clock starts at the next piece touch after the guide. | Studio FTUE rules (zero text inside the level); owner approved, studio rules locked 2026-12-08. |
| 2026-12-08 | Staged unlocks | The hint button and the daily challenge card and streak on Home are available from the start (assumption: the reference has no staged unlocks). | The hint button is hidden until level 6; a hand taps it once, and the first hint ever is free of the +10 s. The daily challenge card and the streak on Home are hidden until level 7; a hand taps it once. Saves that already passed those levels get them at once. | Studio FTUE rules (levels 1-5 core loop only); owner approved, studio rules locked 2026-12-08. |
| 2026-12-08 | Ads pacing and events | `Ads.afterClear` pacing without a floor for the first interstitial level and without a gap after a rewarded ad (assumption: inferred from the rules below). Events `ad_interstitial_show` and `ad_interstitial_unavailable`. | The interstitial first level is never below 6. A rewarded ad also starts the 90 s gap, so no interstitial follows right after a rewarded ad. Analytics `ad_interstitial` and `ad_interstitial_skipped` replace `ad_interstitial_show` and `ad_interstitial_unavailable`. | Studio ads pacing rules; owner approved, studio rules locked 2026-12-08. |
| 2026-12-23 | Difficulty | The tier follows the batch base and climbs every 7 levels; the player is judged only at the end of a batch, and a new batch can start a tier lower. | One ramp over all levels: one tier every 5 levels, up to the top tier at level 26. After every 10 newly cleared levels the player's times and give-ups move the next levels by at most one tier. All numbers are Remote Config keys (`diff_*`, see README). An opened level keeps its tier. The batch summary screen, seeds, daily level and golden vectors are unchanged. Proof: DifficultyTests, DifficultyPlayTests. | Players found the game too easy; owner (Tuan) approved 2026-12-23. |

## Known differences (technical, not visible as design changes)

- Layout scale: 1 CSS px = 3 canvas units (the canvas is 360 CSS px wide, a 1080 px phone at DPR 3), so sizes match the reference at 360 px wide.
- Semi-transparent scrims use higher alpha (pause 0.88 instead of 0.72, dim 0.69 instead of 0.5) because Unity blends UI in linear colour space; the result looks the same.
- On 4:3 screens the UI stays a centred phone-width column (template rule); the reference stretches to the window.
- Lexend has no check-mark glyph, so the finished-chip check is an icon.

## Art: everything is generated art (exceptions)

Every visible shape in the game is a sprite or texture made with the Codex CLI. The art pipeline is `ArtRef/prompts` plus `ArtRef/tools/cut_batch1.py`, `cut_batch2.py` and `cut_batch3.py`. No visual is drawn in code. The white shape kit comes from `ArtRef/prompts/raw16_shape_kit.txt`. It provides the plain sheet, rounded square, ring, bar, tape, strip, diamond, circle, triangle, corner, soft glow and folded tile. The UI uses it as the `kit_*` sprites in `Art/UI/Common`, tinted by the theme. The board uses it as one atlas, `Art/Board/shape_kit.png`. The board shader samples that atlas for every shape. Rounded and soft shapes are 9-sliced from the atlas, dashes repeat the bar, and folded tiles blend two colours by the tile's shading. The board is still one instanced draw call. The former code-drawn helper sprites `ui_rect`, `ui_half`, `ui_ring` and `ui_fold10` are deleted.

Allowed exceptions (no visible shape is drawn):

- Backdrops and scrims use `px_white` (`Art/UI/Common/px_white.png`), a tiny white sprite tinted by the theme. They are used only for plain full-screen fills: the popup overlay and pause background, the result scrim, the transparent hit area of the settings segment buttons, and the map viewport backdrop, which is hidden under the ground.
- Meshes that only carry generated textures: `MapGround` (`ground.png` tiled and tinted per region), `MapRibbon` (`road.png` and `water.png` along the road and rivers) and the `BoardBatch` unit quad (`shape_kit.png`, `grain_board.png`, `grain_kraft.png`). Their geometry is a plain strip or quad, and all they show is the generated art.
- Unity's UI Shadow and Outline effects copy the generated sprite they sit on, offset and tinted (card shadows, and the outlines of the How-to mini-board cells). They draw no new shape.
- `UIAssetImporter` reads a PNG only to measure its 9-slice border. It is not a visual.
- The transition meshes carry no art of their own: `TriangleTilesGraphic` cuts a screenshot of the game into triangles, and `DiamondClipGraphic` is an invisible mask shape for the popup card. The burst triangles are the generated sprite `ui_tri_paper` (`ArtRef/prompts/raw17_tri_paper.txt`, cut by `ArtRef/tools/cut_batch3.py`).

## Not ported yet

- Release signing and the store upload.
