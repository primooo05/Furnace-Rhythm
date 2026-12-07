# Race, Awakening, Profile and Slot Design

Status: implemented. Since Milestone 07 every effect is live (see the final section).

## 1. Research summary (design research only)

Sources actually loaded on 2026-12-01: `https://forgewiki.org/wiki/The_Forge_wiki` (main page) and `https://forgewiki.org/wiki/Races`. The Wizard and Codes pages were not loaded. No page about character slots was found.

What those pages describe about the Roblox game *The Forge* (researched facts, paraphrased):

- Races act like classes. Each race has a rarity tier and one to six traits, and the race is a large part of a character's identity.
- Races are obtained through random rerolls, not chosen. The page lists per-race odds in seven tiers (Common, Uncommon, Rare, Epic, Legendary, Mythical, Relic). The single Common race is about 35%, the top tiers are fractions of a percent, and the listed odds do not sum exactly to 100%.
- Traits cover combat, defense, mobility, economy (luck, XP, shop discount) and mining/forging. Many races pair bonuses with drawbacks such as lower health or speed; some races have no listed drawback.
- Rerolls come from paid purchases or codes. The page does not describe the reveal animation, and luck buffs are stated not to affect race rolls.
- Nothing about character slots was found.

What Furnace Rhythm takes from this (design conclusions, our own): a single heavily weighted common race and steep odds make a rare result feel special; traits should be readable at a glance; and drawbacks keep rare races from being simply better. We deliberately **do not** copy the paid reroll loop, combat traits, any race names, descriptions, numbers or art. No odds here are taken from the wiki.

## 2. Roster

All names, lore and effects are original. Values are percentages unless marked as points or charges. "Active" effects change the current rhythm shift. The other effects (the last column, originally "dormant") apply in the workshop since Milestone 07: mining, crafting, selling and Forge Coins.

| # | ID | Name | Rarity | Weight | Identity | Active bonuses | Active drawbacks | Dormant (future systems) |
|---|---|---|---|---|---|---|---|---|
| 1 | `hearthkin` | Hearthkin | Common | 4600 | Forgiving village smiths | Good strikes +10% | Perfect strikes −4% | none |
| 2 | `cinderborn` | Cinderborn | Uncommon | 1300 | Heat-gifted | Heat strikes +15% | Quench strikes −10% | Material yield +5% |
| 3 | `gearwright` | Gearwright | Uncommon | 1300 | Precision craftsmen | Perfect strikes +8% | Good strikes −12% | Weapon quality +5%, Mining power −5% |
| 4 | `hammerjaw` | Hammerjaw | Rare | 600 | Heavy forging | Hammer strikes +18% | Heat −6%, Quench −6% | Mining power +15%, Sell value −5% |
| 5 | `deepdelver` | Deepdelver | Rare | 600 | Rare-material finders | 1 combo shield per shift | Combo bonus −12% | Ore discovery +12%, Rare ore +8%, Weapon quality −5% |
| 6 | `gildhand` | Gildhand | Rare | 600 | Weapon value and trade | Masterwork +30 pts | Good strikes −8% | Sell value +12%, Forge Coins +8%, Material yield −5% |
| 7 | `rimeborn` | Rimeborn | Epic | 400 | Cooling and finishing | Quench +18%, Masterwork +15 pts | Heat strikes −12% | Weapon quality +4% |
| 8 | `bellowsong` | Bellowsong | Epic | 400 | Rhythm and combo | Combo bonus +15%, combo cap +1 | Perfect −6%, Good −6% | Forge Coins +5% |
| 9 | `starforged` | Starforged | Legendary | 150 | High-risk masterworks | Perfect +6%, Masterwork +30 pts | Good strikes −18% | Rare ore +6%, Weapon quality +6%, Material yield −10% |
| 10 | `kilnspirit` | Kilnspirit | Mythic | 50 | Unique: the flame never dies | Misses still score 30 pts, Masterwork +20 pts | Perfect −8%, Combo bonus −10% | Material yield +8%, Sell value −8% |

Passive names: Hearth Patience, Ember Blood, Fine Gauge, Anvil Shoulders, Lamp of the Deep, Gilded Eye, Rime Touch, Bellows Chorus, Star-Metal Pulse, Rekindle.

Kilnspirit's passive (a Miss still scores) is the only race-unique mechanic; no other race scores on a Miss.

## 3. Probabilities

Weights total 10,000, so weight / 100 is the percent chance.

| Tier | Races | Each | Tier total |
|---|---|---|---|
| Common | 1 | 46.0% | 46.0% |
| Uncommon | 2 | 13.0% | 26.0% |
| Rare | 3 | 6.0% | 18.0% |
| Epic | 2 | 4.0% | 8.0% |
| Legendary | 1 | 1.5% | 1.5% |
| Mythic | 1 | 0.5% | 0.5% |

Weights live on each race definition asset (`Assets/_Project/Config/Races/`), never in the reveal UI. Changing a weight changes the odds without code changes; a weight of 0 removes a race from rolls.

## 4. Balance

Scoring today: Perfect 100, Good 60, combo +10 per consecutive hit capped at +50, 15 strikes per shift. A Monte Carlo of the real scoring rule (the same formula as `FurnaceShiftScoring`) over three skill profiles gives each race's expected shift score relative to no race:

| Race | Novice (30/45/25) | Average (55/35/10) | Expert (85/13/2) |
|---|---|---|---|
| Hearthkin | +2.1% | −0.1% | −2.0% |
| Cinderborn | +1.3% | +1.2% | +1.2% |
| Gearwright | −1.0% | +1.9% | +4.5% |
| Hammerjaw | +1.5% | +1.4% | +1.4% |
| Deepdelver | +1.0% | +0.4% | −2.3% |
| Gildhand | −2.8% | −0.1% | +4.2% |
| Rimeborn | +1.9% | +2.3% | +3.8% |
| Bellowsong | ≈0% | ≈+3% | ≈+5% |
| Starforged | −4.0% | +1.1% | +7.6% |
| Kilnspirit | +5.4% | −2.9% | −4.5% |

(Profiles are Perfect/Good/Miss percentages. Bellowsong values are for its final combo +15%.)

Rules enforced by Edit Mode tests on the default roster:

- Every race has at least one active bonus and at least one drawback, so no race is strictly better than another and none is useless today.
- Every race stays within ±8% of the no-race score for each profile, so rarity buys a different play style, not raw power.
- Timing windows are never changed by a race. The Perfect window, Good window, sweep speed and adaptive difficulty are untouched.
- All values are on the race assets and can be tuned without code. Values outside safe limits are clamped by `FurnaceRaceModifiers` (percent −50..+50, points 0..200, charges 0..3).

## 5. Reveal flow

Main Menu → PLAY (no character yet) → **Intro** (race sets your forging traits; you do not choose) → **Awakening** (the result is rolled and saved as a pending awakening *before* any animation) → **Reveal** (portraits cycle and slow down onto the saved result; rarity drives the flash colour, spark count, shake and glow) → **Result** (portrait, name, rarity, lore, passive, bonuses, drawbacks, name field) → **Profile** → BEGIN SHIFT → Day 1.

If the game closes mid-reveal, the pending result is reloaded; it is never rolled again. A reveal that was already shown once can be skipped; the first reveal plays in full (about 3.5 s).

## 6. Portraits

No image-generation tool was available, so portraits are procedural placeholders drawn in code by `FurnaceRacePortraitGenerator` (256×256, transparent background, same head-and-shoulders framing). Each race has its own silhouette, head features and colour identity. Rarity is shown by separate frame sprites, never by recolouring the portrait. Final painted portraits should replace the PNGs under the same file names; specs are in `Assets/_Project/Art/ASSETS.md`.

## 7. Characters and slots

- An **account** holds slots, characters, the active character ID and an optional pending awakening.
- A **slot** has an index, a locked/unlocked state, an unlock method (`Default` or `Purchase` for later) and a placeholder cost; it holds at most one character ID.
- A **character** has a stable GUID, name, race ID, creation time, equipped weapon and hammer IDs, an inventory (item ID → count), stats, and progression (forge experience and rank). Everything that belongs to one smith lives on the character, so switching the active character cannot mix data.
- Slot definitions and capacity come from `FurnaceCharacterSlotConfig`. New definitions are appended to existing saves as locked slots; a slot holding a character is never removed.
- There is no shop, no purchase UI and no currency. `FurnacePlayerAccount.UnlockSlot` exists for a future purchase flow.

- **Progression** (`FurnaceCharacterProgression`): a completed shift is worth 10 XP plus 1 XP per 10 points of score. Rank *r* is reached at 250 × (*r*−1) × *r* / 2 total XP (rank 2 at 250, rank 3 at 750, rank 4 at 1,500), up to rank 50. Rank unlocks nothing yet; it is shown on the profile. `FurnaceCharacter.RecordCompletedShift` is the one call that updates stats and experience together.
- **Journey**: PLAY always opens the character screen. A player with no character gets the intro, awakening and naming exactly once; a returning player lands on the profile, picks a smith from the slots, then BEGIN SHIFT.

## 8. Persistence

Settings stay in PlayerPrefs. Progression is a single JSON document (`JsonUtility`, no BinaryFormatter) at `Application.persistentDataPath/furnace_player.json`, written to a temp file and then swapped in, with the previous file kept as `.bak`. Format version 2 adds `Experience` per character; version 1 saves load with zero experience and are rewritten as version 2 on the next save (a version 1 build refuses a version 2 save rather than dropping data). Loading validates every field; a file that cannot be read is moved aside as `.corrupt` (never overwritten or deleted) and reported in the console before a fresh account starts.

## 9. Modifier integration for future systems

Consumers get a character's set from one place, `FurnaceRaceModifiers.ForCharacter(character, roster)` (no modifiers for a missing character or a race absent from the catalog), then read `.Value(FurnaceModifierType.RareOreChance)`, `.Multiplier(...)` for percent types, or `.Whole(...)` for points, charges and steps. No consumer checks a race name. Consumers: `FurnaceShiftScoring.FromModifiers` (the shift), `FurnaceMining.HitsFor` / `FurnaceMining.Mine` (mining), `FurnaceCrafting.QualityFor` (crafting), `FurnaceSellRules.PriceOf` / `FurnaceArmory.Sell` (selling) and `FurnaceCoinRules.ForWorkpiece` (coins). The forge scene root (`FurnaceForgeGame`) builds the set once for the active smith and hands it to the forge and workshop controllers.

## 10. What is live

Live now: rolling, the reveal, claiming and naming, the profile, slot display and switching, race scoring in Day 1 (Perfect/Good, the per-phase bonuses, combo bonus and cap, the combo shield, miss points and the Masterwork bonus), and per-character stats recorded after each order and shift.

Workshop effects, live since Milestone 07 (the profile notes where each applies):

| Effect | Applies as |
|---|---|
| Mining power | Strikes to break a rock are divided by (1 + power%), rounded, at least 1. Hammerjaw +15%: Ancient Rock 7 → 6 strikes. |
| Ore discovery | That percent is the chance of one bonus draw per rock. |
| Rare ore chance | Rare-or-better materials in a rock's drop table weigh (1 + chance%) as much. |
| Material yield | Each drop is scaled; the fraction becomes one more unit by chance. A drop is never below 1. |
| Weapon quality | The rhythm quality is scaled before rarity and failure are decided, kept within 0–100. |
| Weapon sell value | The sell price (shown and paid) is scaled. |
| Forge Coins | Added to the hammer's coin bonus on a shift's running total; the race part is capped at ±50%. |

Random numbers are only drawn for effects a race has, so a race without workshop effects mines exactly as before.

Scenes: `FurnaceRhythmCharacter` is built by **Furnace Rhythm > Build Character Scene**. That also runs as part of **Build Front-End Scenes**, which adds the PROFILE button to the main menu, puts the scene in Build Settings and gives Day 1 the race catalog. The race assets come from **Furnace Rhythm > Build Race Catalog**, which only creates missing assets and keeps designer edits.
