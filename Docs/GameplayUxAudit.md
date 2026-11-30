# Gameplay UI/UX audit and plan (Day 1)

Audited 2026-11-30 against the running project (Play Mode captures in `Screenshots/audit/`), not against any spec.

## 1. Current gameplay UI assessment

- **Scene:** `FurnaceRhythmDay1.unity` holds only a camera, `FurnaceRhythmGame` and `FurnaceReturnToMenuController`. There is no EventSystem and no environment. `FurnaceRhythmPresenter` builds every visual at runtime in one Screen Space Overlay canvas (1920×1080, match 0.5).
- **Layout, top to bottom:** brand line, a 48 pt "FURNACE RHYTHM" title and subtitle; three rounded cards (score, streak, workpiece); a thin five-segment progress strip; the anvil; the phase line; a 1000×26 timing track; the judgment text; three small phase pills; two instruction lines. That is about 12 stacked rows centered on the screen, which reads like a web page.
- **Timing track:** a flat slate bar with a teal Good band and a cream Perfect core. The marker is a 10×64 cream rectangle with a faint trail. Approach feedback is a small alpha change. The marker turns orange inside the Good window and cyan *outside* it, so the colour cue is inverted against the cyan "target" language.
- **Workpiece:** the single concept PNG (anvil with baked billet) is the whole stage. The whole anvil bobs, squashes and rotates on impact, so a heavy anvil wobbles and the billet never changes. Heat, Hammer and Quench look the same apart from a soft glow tint.
- **Feedback:** 8 rectangle sparks, an impact ring, a full-screen flash of up to 20 % alpha, and a judgment label pop. MISS produces only a wobble and a coral text.
- **Results:** per-workpiece card (quality, points, three grade chips) and a shift card (rank, score, P/G/M counts, best streak). No per-workpiece breakdown, no buttons, and no score reveal. Space or click restarts at once, so a player still mashing Space as the shift ends skips the results.
- **Audio:** none in gameplay. The front end synthesizes UI ticks and an ambience loop in `FurnaceMenuAudio`. There are no audio files in the project.
- **Main menu (for consistency):** it already has a strong workshop scene (brick wall, furnace mouth, tool rack, chains, embers, workbench). But its nav is rounded, soft-gradient buttons with a filled orange PLAY. It also shows a "SHOP · SOON" entry that conflicts with the no-shop direction. Its visual language (dark workshop, chamfered metal) and the gameplay's (flat teal page, rounded cards) look like two different games.

## 2. Visual and UX problems

1. No environment. A flat `#1D3039` fill with two cyan rules gives no sense of a forge.
2. Hierarchy is inverted. The game title is the largest text on screen, while score and combo are 29 pt inside small cards.
3. The timing UI sits in the lower middle between text rows. The eye has to jump from the anvil to the track to the judgment text to the pills.
4. The target band has no housing, ticks or glow, and the Perfect core is low-contrast cream on teal. The marker has no glow.
5. The phases are unreadable without text: the glyphs are 4 px slivers, and a completed phase pill is cyan with cream text (low contrast).
6. Feedback strength barely differs between Perfect and Good. Miss has no warning moment.
7. The anvil animates instead of the billet, which is physically wrong.
8. The ready-state marker trail sticks out past the left edge of the track.
9. Overuse of rounded cards and thin accent lines, which the brief explicitly calls generic.
10. No replay or menu affordance on the results, the restart can be skipped by accident, and there is no per-workpiece history.
11. No gameplay audio at all.
12. Fixed-position layout. Everything is centre-anchored, so 16:10, 4:3 and ultrawide screens crop or float.

## 3. Assets worth keeping

- `hot_billet_anvil_concept.png`: strong silhouette, dark outline and palette match. Keep it, but split it into a static anvil and a separate billet sprite so only the billet reacts.
- The generated UI sprites in `Art/UI` (glow, ember, streak, ring, chamfer, rivet, vignette, brick, grain, stripes, arch, fades). They are the right level of restraint and are shared with the menu.
- The menu's ambient components (`FurnaceEmberField`, `FurnaceGlowPulse`, `FurnaceSparkBurst`) and its workshop composition approach.
- The palette (`FurnaceRhythmPalette`), the score count-up and overlay reveal timing, and the event-driven presenter structure.

## 4. Recommended layout and visual direction

```
┌──────────────────────────────────────────────────────────────────────┐
│ [SCORE 01240]        [■■■□□  WORKPIECE 3/5]        [COMBO x4  +30]  │  forged top bar, corner-anchored
│                                                                      │
│   tool rack / chains          furnace mouth glow →        furnace   │  dim workshop backdrop (scene)
│                         PERFECT +130                                 │  judgment pop, above the stage
│                    ~~ heat shimmer / steam ~~                        │
│                      [ billet ]  hammer ↓                            │
│                      [  anvil  ]                                     │  stage: anvil static, billet reacts
│                    ═════ workbench ═════                             │
│        (🔥 HEAT) ──── (🔨 HAMMER) ──── (💧 QUENCH)                    │  phase rail with glyphs
│   ╔════════════════════[ GOOD |PERFECT| GOOD ]═══════╗               │  housed timing track, glowing marker
│                  SPACE / CLICK  ·  ESC MENU                          │
└──────────────────────────────────────────────────────────────────────┘
```

- **Environment (scene-baked, shared with the menu builder):** brick wall, furnace on the right with live fire, tool rack, chains, floor, vignette, and drifting embers. Everything is dimmed so the HUD reads first.
- **Stage:** a static anvil on a workbench, with a separate billet sprite and a localized orange light. The billet's state comes from the phase:
  - **Heat:** the billet ramps from dull red to bright orange-white as the marker sweeps. The glow grows, embers rise and a shimmer wobbles above it.
  - **Hammer:** a hammer winds up in sync with the marker and slams on input. The impact squashes the billet, throws sparks and a ring, and shakes the stage, all scaled by grade.
  - **Quench:** cyan vapour idles, then a steam plume on input while the billet cools to steel and its glow fades.
- **HUD:** one forged top bar (chamfered metal, dark outline). Score sits top-left with a count-up and a pulse; workpiece progress sits centre-top as five ingot segments (forged, current, remaining) and shows the last workpiece's quality colour; combo sits top-right with streak, next-hit bonus, five pips and milestone pulses at 3 and 5.
- **Phase rail:** three glyph medallions (flame, hammer, droplet) linked by a rail. The current one is lit and enlarged, completed ones are capped with their grade colour, and upcoming ones are dim.
- **Timing track:** 1180×44 inside a riveted housing with tick marks, a Good band (teal) and a Perfect core (cyan). An approach glow builds before the band and a bright edge flare fires on entering Perfect. The marker is a glowing needle with a cap and a phase-coloured trail. Feedback sits above or around the track and never covers the band.
- **Judgments:**
  - PERFECT: cyan/cream flash, a large ring, many sparks, the strongest shake and sound.
  - GOOD: orange, a smaller ring, fewer sparks, a light shake.
  - MISS: a brief coral vignette pulse, a "MISSED" label, a dull thud, and the marker shaking in the track.
- **Results:** a panel with an animated score reveal, rank, P/G/M counts, best streak and five workpiece rows each with three grade chips (staggered card reveal). REPLAY (Space/Enter or click) and MAIN MENU (Esc or click) buttons. No shop and no currency.
- **Responsive:** Canvas Scaler with Expand at 1920×1080, and HUD groups anchored to the top and bottom edges so wider and taller aspects add space instead of cropping.

## 5. Implementation plan

1. **Art:** add `FurnaceGameplayArtGenerator` (Editor), which splits the concept PNG into `env_anvil_base.png` and `env_billet.png`. It removes the billet with a convex-hull mask and inpainting, and generates small glyph sprites (flame, hammer, droplet, hammer head). Add a `FurnaceRhythmArt` Config asset holding every sprite the presenter needs.
2. **Scene:** extend the Day 1 builder to bake the workshop backdrop with shared builder code, add an EventSystem, gameplay audio and the art asset, and set the Canvas Scaler to Expand.
3. **Presenter:** rework it into focused pieces: HUD bar, phase rail, timing track, forge stage (billet, hammer, steam, sparks, shake) and results. Timing and judgment logic are untouched; the views only read snapshots.
4. **Events/Behaviors:** add `FurnaceRhythmCommand` (Replay, MainMenu) on the event bus so result buttons never reference Behaviors. The controller adds a short post-result input lockout and ignores mouse clicks on the results screen; replay happens through Space or the button.
5. **Audio:** add `FurnaceGameplayAudio`, which listens to snapshots and plays optional assigned clips with synthesized fallbacks for approach, Perfect, Good, Miss, hammer, quench, workpiece complete and shift complete. It honours the menu volume settings and keeps every cue short so the beat stays audible.
6. **Verify:** compile with zero errors, run the Edit Mode tests, play a full shift with mixed grades, and check screenshots at 16:9 and other aspects.

## 6. Changes requested during implementation

These rule changes were asked for directly after the audit, so they go beyond the original "keep the timing logic" brief. The Perfect and Good windows, point values, combo bonus, workpiece quality and shift ranks are unchanged.

- **Moving target.** Each beat the band lands at a new spot (`FurnaceTargetRange`, tuning *Moving target*), at least `minimumTargetShift` away from the last one. It slides there in 0.18 s.
- **Reversible sweep.** Each beat has a `reverseChance` (default 0.5) of running right to left. A brief chevron ahead of the marker shows the direction. Judging is measured along the sweep, so the timing is identical in both directions.
- **Drifting target.** While the marker sweeps, the band wanders around its spot like a darting fish (`targetDriftAmplitude` 0.07, `targetDriftSpeed` 2.4 rad/s, always slower than the marker). A hit is judged against where the band is at that moment. Beginners get half the wander and the hardest level 1.5 times it.
- **Bounce.** Each beat has a `bounceChance` (default 0.35) that the marker bounces off the far end and sweeps back. That gives a second pass at the band, and the beat auto-misses only after the return pass. The bounce flashes the marker orange and shows the chevron again. A struggling player sees fewer bounces, and none at skill −1.
- **Adaptive difficulty.** After each workpiece the skill level moves by `adaptStep` × (Perfect − 2 × Miss) / 3. A clean run tightens both windows (to 0.6×) and speeds the sweep (to 0.72×); misses widen them (to 1.35×) and slow it (to 1.25×). A workpiece with a miss never makes it harder. The workpiece banner says FORGE HOTTER or FORGE EASED. Each new shift starts at the base difficulty.
- **Scattered judgments.** PERFECT, GOOD and MISS pop at random spots beside and above the anvil, tilted, and fly off as they fade. They never reach the phase rail or the timing lane.

Every option can be switched off on the `FurnaceRhythmTuning` asset to get the fixed, original behaviour back.
- **Leave confirmation.** Esc during a shift pauses it and asks LEAVE THE FORGE? with RESUME selected (Esc again also resumes). The frame the dialog closes is ignored, so the closing key or click is never read as a strike.
- **Editor Play starts at the loading screen.** `FurnacePlayFromBootScene` sets the play-mode start scene to `FurnaceRhythmLoading`. Before this, Play ran whichever scene was open, so with Day 1 open it skipped the menu.
