# Furnace Rhythm Architecture

This document maps the project as it exists today and explains how its folders follow the conventions in [`RULES.md`](RULES.md). `RULES.md` is the source of truth for conventions; this file describes where the current implementation lives. For editor versions and first-run instructions, see [`SETUP.md`](SETUP.md). Update these documents when project conventions, architecture, or setup change.

## At a glance

```text
Player input
    ↓
FurnaceRhythmController ──updates──> FurnaceShift (Domain)
    │                                    │
    └── publishes snapshot ──> FurnaceRhythmEventBus ──> FurnaceRhythmPresenter
                                                               ↑
FurnaceRhythmGame (composition root) ── supplies tuning ───────┘
```

`FurnaceRhythmGame` wires the controller and presenter. The controller forwards input and elapsed time to the Unity-independent `FurnaceShift` rules, then publishes a display snapshot. The presenter listens for snapshots and builds and updates the HUD. `FurnaceRhythmTuning` supplies timing and art configuration.

## Front-end flow

```text
FurnaceRhythmLoading ──async──> FurnaceRhythmMainMenu ──PLAY / PROFILE──> Loading ──> FurnaceRhythmCharacter (index 2)
   (build index 0)                  (index 1)                                          │
                                                       no smith yet: Intro → Awakening → Result (name) → Profile
                                                       returning:    Profile (choose a smith from the slots)
FurnaceRhythmCharacter ──BEGIN SHIFT──> Loading ──> FurnaceRhythmForge (index 3)
FurnaceRhythmForge ──pause menu: MAIN MENU──> Main Menu
FurnaceRhythmDay1 (index 4) is the legacy single-button mode, kept unchanged but no longer reached from the menus.
```

### The forge (Milestone 02)

```text
Input System actions (D/F/J/K, arrows, gamepad face buttons; event timestamps)  +  on-screen action buttons (pointer down)
    ↓ queued, mapped onto the DSP clock
FurnaceForgeController (Behaviors) ──drives──> FurnaceForgeSession (Domain): count-in → [demonstration] → command ⇄ response
    │   grants cards: FurnaceCardRewards.GrantOnce → FurnacePlayerStore.Save → reveal
    └── publishes FurnaceForgeSnapshot + FurnaceForgeCue ──> FurnaceForgeEventBus ──> FurnaceForgePresenter (Presentation)
                                                                               └──> FurnaceForgeAudio (Audio, PlayScheduled)
FurnaceForgeGame (Runtime) maps FurnaceForgeConfig (Config asset) → FurnaceForgeRules, applies the race passive to points only.
```

The session is pure C#: `FurnaceBeatClock` computes beats from elapsed clock time, `FurnacePhraseCapture` assigns each press to the
nearest beat, `FurnaceTimingJudge` applies the calibration offset (the only place it is applied), `FurnaceComboTracker` runs Forge
Fever, and `FurnaceWorkpiece` applies progress once per phrase ID at the response boundary. The controller never decides a
judgment; the presenter and audio only read snapshots and cues. Decisions and conventions are in
[`Docs/ForgeRhythmDesign.md`](Docs/ForgeRhythmDesign.md). The scene is built by **Furnace Rhythm > Build Forge Scene**
(`FurnaceRhythmForgeSceneBuilder`), which also points the character and loading scenes at it without rebuilding them and creates
`Config/FurnaceForgeConfig.asset` only if it is missing.

### The workshop: mining, weapon crafting, the armory and the shop (Milestones 03–06)

```text
Forge start screen: MINE ROCKS / CRAFT A WEAPON / WEAPONS / SHOP ──FurnaceForgeCommand──> FurnaceForgeController ──Open──> FurnaceWorkshopController (Behaviors)
FurnaceWorkshopPresenter (Presentation) ──FurnaceWorkshopEventBus.Request──> FurnaceWorkshopController
    mine:  strike × hitsToBreak → FurnaceMining.Mine (rock −1, materials +N, all or nothing) → save → reveal
    craft: FurnaceCrafting.Check → confirm → FurnaceCrafting.Begin (materials → pending craft) → save → CraftStarted → forge run
           forge run finishes → FurnaceForgeController builds FurnaceRunPerformance → workshop.OnRunFinished:
           GrantRunReward + FurnaceCrafting.Complete (quality → rarity → weapon, once per craft ID) → forge saves → result page
    armory: FurnaceArmory.Equip / Unequip → save;  SELL → confirm → FurnaceArmory.Sell (weapon −1, unequip, wallet +price) → save
    shop:   BUY → confirm → FurnaceShop.Buy (re-price, validate, wallet −price, grant rock / material / hammer / slot) → save
            hammers: FurnaceShop.EquipHammer (owned only) → save
forge:  workpiece complete → FurnaceCoinRules.ForWorkpiece → FurnaceCardRewards.GrantOnce (card + coins, one ledger entry) → save
        equipped hammer's look → FurnaceForgeSnapshot (spark, tint, pitch) → FurnaceForgeStage / FurnaceForgeAudio (cosmetic)
main menu: FurnaceRedeemView ──FurnaceMenuEventBus.RequestRedeem──> FurnaceRedeemController
        → FurnaceRedeem.Redeem (find hash, once per smith: grant hammer / all hammers / coins + mark used) → save → PublishRedeem
race:   FurnaceForgeGame builds FurnaceRaceModifiers for the active smith → shift scoring, workshop.UseModifiers (mining / crafting / selling),
        controller.UseEconomy(economy, race Forge Coin Gain)
FurnaceForgeGame (Runtime) maps FurnaceWorkshopConfig (Config asset) → FurnaceWorkshopRules via FurnaceWorkshopConfigMapper.
```

All rules are in `Domain/Workshop`: materials and rocks (`FurnaceMaterials.cs`, `FurnaceRocks.cs`), quality (`FurnaceCraftQuality.cs`),
recipes and weapons (`FurnaceWeapons.cs`), crafting (`FurnaceWorkshop.cs`), the armory, wallet and sell prices (`FurnaceArmory.cs`), and the economy: hammers, coin rewards and the shop (`FurnaceEconomy.cs`), and redeem codes (`FurnaceRedeemCodes.cs`). Weapon recipes are *material* recipes and are kept
apart from the forge's rhythm recipes (`FurnaceRhythmRecipe`). Materials and unbroken rocks are stacks in the character's existing
`FurnaceInventory`; crafted weapons are unique items in `FurnaceCharacter.Weapons`, separate from cards. While the workshop is open
the forge reports `FurnaceForgeView.Workshop` and routes the action keys to it as strikes. Decisions and numbers are in
[`Docs/WorkshopDesign.md`](Docs/WorkshopDesign.md). The scene builder creates `Config/FurnaceWorkshopConfig.asset` only if it is missing.

The character scene holds the new-player intro, the race awakening and reveal, and the profile with character slots. `FurnaceCharacterController` (Behaviors) owns the flow and reads input. It rolls the race and saves it as a pending awakening before publishing anything on `FurnaceCharacterEventBus`, so the reveal views (`FurnaceRaceRevealView`, `FurnaceProfileView`, `FurnaceCharacterScreens`) only display a result that is already decided. Buttons reach the controller through `FurnaceCharacterCommandRelay`. `FurnaceCharacterSceneRoot` (Runtime) maps the `FurnaceRaceCatalog` and `FurnaceCharacterSlotConfig` assets to Domain rules. The account lives in the static `FurnacePlayerStore`, saved as JSON by `FurnaceJsonPlayerRepository`. In Day 1, `FurnaceRhythmGame` applies the active character's race through `FurnaceRaceModifiers.ForCharacter` and `FurnaceShiftScoring`, and `FurnaceShiftProgressRecorder` calls `FurnaceCharacter.RecordCompletedShift`, which updates that character's stats and forge experience (`FurnaceCharacterProgression`) before saving. See [`Docs/RaceSystemDesign.md`](Docs/RaceSystemDesign.md).

`FurnaceSceneLoader` is the single runtime scene loader (R-7.3). It stores the requested target, ignores repeated requests, and opens the loading scene. There, `FurnaceLoadingController` runs `SceneManager.LoadSceneAsync` with activation held. It publishes real progress on `FurnaceLoadingEventBus`, fails after a stall timeout or for a scene missing from the build, and offers Retry or Main Menu/Quit. `FurnaceLoadingView` draws the bar, which may lag real progress but never leads it.

In the main menu, buttons and sliders call behavior methods through persistent UnityEvents saved in the scene, so the Presentation assembly never references Behaviors. `FurnaceMainMenuController` starts a shift, opens the profile, opens the forge shop (SHOP sets a one-time `FurnaceForgeEntry` request and loads the forge, which opens its Shop page; a player with no smith goes to the character screen instead), or quits. `FurnaceMenuSmith` publishes the active smith's name, rank, coins and hammer color for `FurnaceMenuSmithView` (top-right badge); the redeem controller republishes it after a reward. `FurnaceSettingsController` validates values through the Domain `FurnaceSettings` type, persists them through `IFurnaceSettingsRepository` (PlayerPrefs implementation), and publishes `FurnaceSettingsSnapshot` on `FurnaceMenuEventBus`. `FurnaceSettingsView` and `FurnaceMenuAudio` listen to that bus. `FurnaceMenuScreens` handles panel switching and focus as view-only state. In Day 1, Esc or gamepad Start goes through `FurnaceReturnToMenuController`. During a shift it raises `RequestLeave`: `FurnaceRhythmController` pauses and the presenter's `FurnaceLeaveConfirmPanel` asks LEAVE THE FORGE? RESUME (or Esc again) raises `CancelLeave`; only a confirmed `ReturnToMenu` loads the menu through the same loader. On the results screen Esc leaves at once, since nothing can be lost. The controller sits under `--- Managers ---` and does not touch the shift. In the editor, `FurnacePlayFromBootScene` makes Play always start at the loading scene, whichever scene is open; turn it off from **Furnace Rhythm > Play From Loading Screen** to play the open scene directly.

## Current gameplay folders

```text
Assets/
├── _Project/
│   ├── Art/
│   │   ├── Gameplay/
│   │   └── UI/
│   ├── Audio/
│   ├── Behaviors/
│   ├── Config/
│   ├── Domain/
│   ├── Events/
│   ├── Presentation/
│   ├── Scenes/
│   └── Tests/
├── FurnaceRhythm/
│   ├── Editor/
│   ├── Runtime/
│   └── Scenes/
└── Scenes/
```

Unity `.meta` files sit beside their corresponding assets and should be committed with them.

### `Assets/_Project/`

This is the main home for the game's separated systems, matching the folder plan in `RULES.md`.

| Folder | What belongs here | Current contents |
|---|---|---|
| `Domain/` | Unity-independent game rules and state | `FurnaceShift`, settings, snapshots, state, and timing grades; `FurnaceTargetRange` (optional moving target: each beat draws its target from a seeded range measured along the sweep may reverse the sweep to run right to left, and can drift while the marker moves, being judged where it is at the press; it can also bounce, so the marker sweeps back for a second pass (`MarkerReturning`, `Bounces`); the snapshot gives the on-screen `TargetCenter`, `TravelTarget`, and `MarkerPosition`); `FurnaceAdaptiveDifficulty` (optional: after each workpiece, (Perfect - 2 x Miss) / 3 moves a skill level that shrinks or widens both windows and speeds or slows the sweep; points per hit are unchanged); `FurnaceSettings` (validated player options) and `IFurnaceSettingsRepository`. Its assembly has **No Engine References** enabled. |
| `Behaviors/` | Thin Unity controllers, lifecycle, and input | `FurnaceRhythmController`; reads Space/left-click and forwards time and actions to the domain. Front end: `FurnaceSceneLoader`, `FurnaceLoadingController`, `FurnaceMainMenuController`, `FurnaceSettingsController`, `FurnacePlayerPrefsSettingsRepository`, `FurnaceApplication`, and `FurnaceReturnToMenuController` (Esc from Day 1 back to the menu). |
| `Events/` | Data and messages between systems | Snapshot and grade/run-state data plus `FurnaceRhythmEventBus`, which also carries `FurnaceRhythmCommand` (Replay, ReturnToMenu) from the results screen to the controllers; front-end `FurnaceLoadingEventBus` and `FurnaceMenuEventBus` with their snapshot and cue types. The buses use C# events, which R-3.7 allows. |
| `Presentation/` | HUD, visuals, and display-only behavior | `FurnaceRhythmPresenter` orchestrates the gameplay views from event snapshots; `FurnaceRhythmPalette` holds presentation colors. `Gameplay/` holds the views it ticks: `FurnaceHudBar` (score, workpieces, combo), `FurnacePhaseRail`, `FurnaceTimingTrack`, `FurnaceForgeStage` (billet, hammer, steam, sparks), `FurnaceJudgmentPopup`, `FurnaceShiftResultsPanel`, pooled `FurnaceUiParticles`, and the `FurnaceUi` helpers. `Menu/` holds the front-end views, button feedback, panel transitions, and ambient effects (embers, sparks, glow, float). |
| `Audio/` | Sound reacting to events | `FurnaceMenuAudio` plays UI cues and furnace ambience from `FurnaceMenuEventBus` and applies volume settings; `FurnaceSynthesizedClips` generates placeholder clips. `FurnaceGameplayAudio` voices the shift from snapshots (approach tick, phase action, grade accent, workpiece and shift cues) with optional assigned clips and `FurnaceGameplayClips` placeholders. |
| `Config/` | Tunable data assets | `FurnaceRhythmTuning` ScriptableObject and its configured asset, including timing values, the moving-target range, and the billet sprite reference; `FurnaceRhythmArt` holds the gameplay stage and icon sprites. |
| `Art/` | Imported game art and its asset record/import settings | `hot_billet_anvil_concept.png`, `ASSETS.md`, and `hot_billet_sprite.preset`. `Gameplay/` holds the stage sprites cut from the concept and the phase icons; `UI/` holds generated menu sprites and TMP title materials, imported with their own settings (the billet preset is not applied there). |
| `Scenes/` | Scene composition and serialized references | `FurnaceRhythmLoading.unity` (entry point), `FurnaceRhythmMainMenu.unity`, and `FurnaceRhythmDay1.unity`, in that Build Settings order. |
| `Tests/` | Edit Mode tests for pure domain behavior | `FurnaceShiftTests.cs`; the assembly references the Domain assembly. |

The `Economy/`, `Combat/`, nested art-category, and `Art/Atlases/` subfolders shown in `RULES.md` are organizational options for future growth; they are not present because the current prototype is small and has no such systems yet. `Audio/` holds front-end and gameplay sound; there is no AudioMixer yet (R-6.3), so volume is applied per source and through `AudioListener.volume`.

### `Assets/FurnaceRhythm/`

This is a second game-specific tree that currently contains composition and Unity Editor tooling:

| Folder | Current role |
|---|---|
| `Runtime/` | `FurnaceRhythmGame`, the composition-root `MonoBehaviour` that creates/configures the controller and presenter, plus a runtime palette definition. |
| `Editor/` | `FurnaceRhythmDayOneSceneBuilder` creates the playable scene, tuning asset, and sprite preset; `FurnaceRhythmFrontEndSceneBuilder` (with `FurnaceMenuArtGenerator` and `FurnaceMenuUiFactory`) creates the loading and main menu scenes and their UI art; `FurnaceRhythmSpriteImportPostprocessor` applies art import settings. Editor-only assembly. |
| `Scenes/` | A second copy of `FurnaceRhythmDay1.unity`. |

The builder writes the canonical Day 1 scene to `Assets/_Project/Scenes/FurnaceRhythmDay1.unity` and puts it first in Build Settings. The separate `Assets/FurnaceRhythm/Scenes/FurnaceRhythmDay1.unity` is also currently enabled in Build Settings, as is `Assets/Scenes/SampleScene.unity`. Keep this duplication in mind when changing scenes; new gameplay scenes belong in `Assets/_Project/Scenes/` under R-7.1.

The builder's old art location, `Assets/FurnaceRhythm/Art/`, is not present. The sample art and asset register are now in `Assets/_Project/Art/`.

### Other project-owned folders

- `ArtSource/` is outside `Assets/` and stores the original artwork, provenance, and source notes, as required by R-5.9 and R-5.10.
- `Docs/` contains supporting project documents, including the implementation plan.
- `Assets/_Recovery/` contains Unity scene recovery data. It is recovery material, not part of the playable scene architecture.
- `Assets/Scenes/` contains Unity's `SampleScene.unity`; it remains enabled alongside the Day 1 scenes in Build Settings.
- `Assets/Settings/`, `Assets/TextMesh Pro/`, and `Assets/Welcome/` hold Unity/render-pipeline, TextMesh Pro, and template/sample support assets respectively. Keep game-specific code and art in the mapped game folders above.

## Assembly dependencies

References in the `.asmdef` files enforce most of the boundaries described by `RULES.md`:

```text
FurnaceRhythm.Runtime (composition root)
 ├── FurnaceRhythm.Audio      (to add FurnaceForgeAudio when a scene lacks it)
 ├── FurnaceRhythm.Behaviors ──> FurnaceRhythm.Domain
 │                             └─> FurnaceRhythm.Events
 ├── FurnaceRhythm.Config
 ├── FurnaceRhythm.Domain
 └── FurnaceRhythm.Presentation ──> FurnaceRhythm.Events
                                  └─> FurnaceRhythm.Config

FurnaceRhythm.Audio ──> FurnaceRhythm.Events

FurnaceRhythm.Editor ──> Runtime, Config, Presentation, Behaviors, Events, Audio, Unity Editor APIs
FurnaceRhythm.Tests  ──> Domain (Edit Mode)
```

- `Domain` has no project-assembly references and no Unity engine references.
- `Events` is also Unity-independent in the current implementation; it carries plain data and a C# event boundary.
- `Behaviors` depends on the domain rules and event boundary. The domain does not know about the controller.
- `Presentation` depends on events and configuration, and does not reference `Domain` or `Behaviors` directly.
- `Config` uses Unity asset types to expose tuning and the art reference; game rules consume copied values as `FurnaceShiftSettings`.
- `Runtime` is the composition root. It is the intentional place that knows both controller and presenter so it can wire them together.
- `Tests` references only `Domain`, keeping domain tests independent of Unity runtime assemblies.

## Where new work goes

Use `RULES.md` for the full requirements. The short folder guide is:

| If you are adding... | Put it in... |
|---|---|
| Scoring, timing, quality, or other game rules | `Assets/_Project/Domain/` as plain C# |
| Input handling or a thin Unity lifecycle controller | `Assets/_Project/Behaviors/` |
| Cross-system snapshot or message data | `Assets/_Project/Events/` |
| HUD, effects, and other displayed feedback | `Assets/_Project/Presentation/` |
| Balance/tuning values or references to art assets | `Assets/_Project/Config/` |
| Imported sprites, atlas assets, and asset register | `Assets/_Project/Art/` |
| Scene composition and serialized object wiring | `Assets/_Project/Scenes/` |
| Edit Mode tests for domain rules | `Assets/_Project/Tests/` |
| Import/build menu tooling | `Assets/FurnaceRhythm/Editor/` (Editor-only assembly) |

Keep scene files focused on composition, keep each code folder's assembly references explicit, and include Unity `.meta` files in changes. Raw originals and provenance stay in `ArtSource/`; imported, game-ready art stays under `Assets/_Project/Art/`.

## Current structural follow-ups

These describe the existing layout; they do not change the project by themselves:

1. There are two Day 1 scene assets and a template `SampleScene`, all enabled in Build Settings. The scene builder treats the `_Project/Scenes` copy as canonical.
2. The composition root and Editor tooling live under `Assets/FurnaceRhythm/`, while the domain, controller, presentation, config, art, and tests live under `Assets/_Project/`.
3. Palette code exists in both `Assets/FurnaceRhythm/Runtime/` and `Assets/_Project/Presentation/`.
4. The rules describe future art-category folders that do not exist yet; add them only when those concerns are introduced. Gameplay and forge sounds are synthesized placeholders (`FurnaceGameplayClips`); assign recorded clips on the audio components to replace them.
5. The Day 1 single-button mode (`FurnaceShift`, `FurnaceRhythmController`, `FurnaceRhythmPresenter`) is kept as a legacy mode; the forge replaced it as the shift. Remove it only by a deliberate decision.

When moving or consolidating Unity assets, do so through the Unity Project window so references and `.meta` GUIDs stay intact, as required by R-10.1.
