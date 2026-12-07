# Forge Rhythm Design (Milestone 02)

This records the decisions behind the command-and-response forge that implements roadmap issues #1–#5. The code is the
source of truth for values; this file explains why they are what they are. Architecture is in [`../ARCHITECTURE.md`](../ARCHITECTURE.md).

## Phase 1: the beat clock and calibration

- **Clock.** Session time is the audio DSP clock (`AudioSettings.dspTime`). `FurnaceBeatClock` computes every beat from
  `startTime + beat × 60 / BPM`. Beats are never accumulated frame by frame, so frame rate and stalls cannot drift the grid.
  The meter is 4/4. A segment starts at a scheduled time `lead-in` seconds ahead (0.6 s in the run, 0.8 s in the tutorial),
  followed by a one-measure count-in.
- **Input timestamps.** Input System events carry realtime-since-startup stamps. `FurnaceForgeController` maps them to DSP
  time through an offset sampled every frame and smoothed. A jump of more than 50 ms resets the offset. Presses are queued
  and handed to the session before it advances, so each press is judged at the moment it happened, against the phrase it
  belongs to. If the DSP clock stops advancing (audio disabled), realtime is used instead. On-screen buttons report on
  pointer down.
- **Lookahead scheduling.** `FurnaceForgeAudio` schedules beat sounds with `PlayScheduled` 150 ms ahead. Any beat already in
  the past is skipped, never played late, so a stall cannot cause a burst of sounds. Scheduled-but-unstarted sounds are
  cancelled when the beat grid changes (pause, restart, next workpiece).
- **Calibration sign convention.** A *positive* offset means presses register *late*. The judge subtracts it once:
  `calibratedPress = press − offset`. The offset is applied in exactly one place (`FurnaceTimingJudge`). Raw calibration
  taps are measured without it.
- **Calibration method.** The player taps on a 100 BPM click 16 times. The estimate is the median; taps more than 120 ms
  from it are dropped, and the median of the rest is used (at least 4 taps). The result is clamped to ±250 ms. It can be
  nudged by ±5 ms and is saved in the existing settings (PlayerPrefs `InputOffsetMs`). A new offset only replaces the judge
  while nothing is being judged, so one phrase never mixes two calibrations.
- **Lifecycle.** Focus loss or application pause opens the pause menu. Pausing discards the unfinished command phrase. A
  phrase that was already judged and is waiting for its boundary is applied, since pausing is itself a boundary. Every
  resume starts a fresh count-in on a new beat grid. Combo and Fever are kept.
- **Diagnostics.** F3 shows the clock, beat, segment, BPM, offset and last error. It works in the editor and development
  builds only.

## Phase 2: command and response

- **Actions.** Heat, Strike, Turn and Quench are bound to D/F/J/K, the arrow keys (←↑↓→) and the gamepad West/North/South/East
  buttons. Each action is a Button action, so holding a key never repeats. Each action has its own color, its own initial,
  and its own synthesized sound. The phrase stays readable in grayscale and with the sound off.
- **Turn order.** Count-in (4 clicks) → (tutorial, first segment only: the forge demonstrates the phrase) → **Command** (the
  player plays the 4-action phrase, one action per beat) → **Response** (the forge answers the phrase) → Command → …
  Credit is given only during a command turn. A press late in a count-in or response that falls inside the next command's
  capture window counts toward that next command.
- **Capture.** A press is credited to the nearest beat. A tie goes to the earlier beat. The capture window is 250 ms, capped
  at half a beat. The first press on a position is final, and extra presses are counted but never re-judge it.
- **Tutorial.** Shown automatically until `TutorialCompleted` is saved on the account. It has an intro where the player tries
  each key, then a practice workpiece at 80 BPM (HSTQ, 2 successful phrases). It can be replayed from the pause menu and
  the start screen.

## Phase 3: judgment and progress

- **Timing windows** (inclusive, measured on calibrated time): Perfect ≤ 80 ms, Good ≤ 160 ms, otherwise Miss. A press with
  the wrong action is **Wrong Action**, whatever its timing. A phrase succeeds only when all four positions are Perfect or
  Good. The signed error of each press is kept and shown in milliseconds.
- **Data.** Recipes are rhythm phrases, not material recipes. They are data in `Config/FurnaceForgeConfig.asset` and
  validated through `FurnaceRhythmRecipe.TryCreate`. An invalid asset is reported in the console, and the built-in rules are
  used instead.
- **Progress.** Each phrase produces one structured `FurnacePhraseResult` with a stable phrase ID. Progress is applied at the
  next command boundary (the response boundary), once per phrase ID. It is capped at the workpiece requirement.
  `WorkpieceCompleted` is raised exactly once.

## Phase 4: combo, Forge Fever and feedback

- **Combo** counts consecutive successful phrases. **Forge Fever** starts on the 5th consecutive success. That threshold
  phrase earns normal progress, and every later success while Fever lasts earns ×1.5, rounded and capped. Any failed phrase
  ends Fever and resets the combo.
- **Feedback.**
  - The banner states the turn: COUNT-IN n, WATCH THE FORGE, YOUR COMMAND, THE FORGE ANSWERS.
  - The current beat's slot lights up.
  - Each position shows its judgment, the pressed action and the error in ms.
  - Judgment popups appear, and a press that is not credited shows "OFF BEAT".
  - Fever is a five-pip meter plus an edge glow that pulses on the beat.
- **Volumes.** Master, music and effects come from the existing settings.
- **Reduced effects** is a toggle in the pause menu, saved in settings. It turns off the screen flash and vignette, the
  slot pulse, the popup motion and the Fever pulse.

## Phase 5: five workpieces and cards

| # | Recipe | Phrase | Needed | BPM | Cue speed | Odds C/U/R/E/L/M (%) |
|---|---|---|---|---|---|---|
| 1 | Billet Draw | Heat Strike Strike Quench | 300 | 92 | 1.0× | 55/30/10/4/1/0 |
| 2 | Edge Fold | Heat Strike Turn Strike | 400 | 98 | 1.5× | 45/32/15/6/2/0 |
| 3 | Tang Set | Strike Turn Strike Quench | 400 | 104 | 2.0× | 20/25/32/15/6/2 |
| 4 | Spine Temper | Heat Turn Strike Quench | 500 | 110 | 2.5× | 15/22/35/18/7/3 |
| 5 | Masterwork Seal | Turn Strike Heat Quench | 500 | 116 | 3.0× | 4/8/16/22/30/20 |

- **Cue speed is not tempo.** Cue speed only changes how fast cue markers fall toward their slot (230 px/s × cue speed).
  The beat grid and the timing windows depend only on BPM.
- **Odds.** Stages 1–2 favour Common, stages 3–4 favour Rare, and stage 5 favours Legend and Mythic. Every table totals
  100%. The rarity is rolled first, then a card of that rarity is picked uniformly.
- **Catalog.** There are 85 original cards: 20 Common, 20 Uncommon, 15 Rare, 15 Epic, 10 Legend and 5 Mythic. Card emblems
  are drawn procedurally from each card's motif and rarity. No assets, names or branding are taken from any other game.
- **Grant once.** A completed workpiece grants through `FurnaceCardRewards.GrantOnce`, keyed `runId#workpieceIndex`. The
  card and its ledger entry are added together and **saved before the reveal**. If the save fails, the reveal waits for
  up to three attempts, then shows with a warning while saving keeps retrying. The reveal needs an acknowledgement, which
  is locked for 0.8 s so a beat press cannot skip it. Restarting a run keeps cards already granted.
- **Recovery.** An unacknowledged card (the game closed during a reveal) is shown again the next time the forge opens,
  marked RECOVERED. It is never granted twice.
- **Run summary** shows the five cards, score, phrases, judgments, best combo, Fever count and forge XP.

## Race passives (Milestone 01 compatibility)

A race changes **points only**, never timing windows, progress or success. The existing race passive is defined over three
forging phases. The forge maps Heat to phase 0, Strike and Turn ("working the metal") to phase 1, and Quench to phase 2.
Combo shields keep the *point* streak through a miss; they never save a phrase or its combo.

## Saves

Save version 3 adds per-character `Cards` and `Rewards` (the ledger, at most 500 entries) and account `TutorialCompleted`.
Version 1 and 2 saves load with empty collections, and nothing is reset. Invalid entries are dropped with a warning.
Version 4 adds crafted weapons, the pending craft and the starter-kit flag. Version 5 adds each character's Forge Coins. Version 6 adds owned hammers and the coins each reward paid. Version 7 adds the redeem codes each character has used.
See [`WorkshopDesign.md`](WorkshopDesign.md).

## Workshop (Milestones 03 and 04)

The start screen also opens the workshop, with MINE ROCKS and CRAFT A WEAPON. A crafting shift is this same five-workpiece
run. Its rhythm result sets the weapon's quality, and every finished shift grants rocks. See [`WorkshopDesign.md`](WorkshopDesign.md).

## Known limitations

- The collection screen (all 85 cards, owned ones drawn and counted, unfound ones shown as "?" in their rarity color) opens
  from the forge's start screen, pause menu and run summary. It is not yet on the character profile screen.
- Every sound is a synthesized placeholder.
- The screen has a fixed layout: one 1920×1080 design that scales to fit, with no layout made separately for touch.
