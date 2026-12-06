# Workshop Design: Mining and Weapon Crafting (Milestones 03 and 04)

This records the decisions behind mining (roadmap Milestone 03) and weapon crafting (Milestone 04). The code is the source of
truth for values. The built-in values are in `Domain/Workshop/FurnaceDefaultWorkshop.cs`, and the game uses
`Config/FurnaceWorkshopConfig.asset`, which starts as a copy of them. Architecture is in [`../ARCHITECTURE.md`](../ARCHITECTURE.md).
Every material, rock and weapon name is original to this project. No asset, name or branding is taken from any other game.

## The loop

1. Every character receives a one-time **starter kit**: 3 Rusty, 1 Crystal and 1 Ancient Rock, plus 2 Iron. The kit is recorded
   in the save, so it is never given twice.
2. **Mine**: the player picks a rock, strikes it with D/F/J/K (or the STRIKE button) until it breaks, and sees the materials it drops.
3. **Craft**: the player picks a weapon recipe, sees what it needs against what they own, and confirms. The materials are used,
   and a normal five-workpiece forge shift starts, labelled with the weapon's name.
4. When the shift ends, the rhythm result sets the weapon's quality and rarity. The weapon is shown, then the usual shift summary.
5. **Every finished shift**, crafted or not, grants 1 Rusty Rock and 1 Crystal Rock. This is configurable. It is the only
   source of rocks until the shop (Milestone 06).

The cards from Milestone 02 work as before during a crafting shift. Cards and weapons are separate collections.

## Materials (Milestone 03)

| ID | Name | Rarity | Value | Per unit: damage / durability / weight | Element |
|---|---|---|---|---|---|
| `mat_iron` | Iron | Common | 5 | 4 / 6 / 4 | — |
| `mat_copper` | Copper | Uncommon | 8 | 3 / 4 / 3 | Static |
| `mat_coal` | Coal | Common | 2 | 1 / 2 / 0 | Ember |
| `mat_silver` | Silver | Rare | 20 | 5 / 5 / 3 | Moonlit |
| `mat_gold` | Gold | Epic | 45 | 6 / 3 / 6 | Radiant |
| `mat_diamond` | Diamond | Legendary | 120 | 14 / 10 / 1 | Prismatic |

- Materials are stacks in the character's existing inventory, keyed by ID. Nothing else changes when a material is added: it
  is a new entry in the config. The catalog rejects duplicate IDs, and an ID shared with a rock.
- Each material has a display color. Its "icon" is that color: the storeroom, drops and requirements are drawn in it. Drawn
  icons can be added to the art set later without changing the data.
- Value is stored for the later economy (Milestones 06 and 07) and not used yet.

## Rocks (Milestone 03)

| ID | Name | Price | Draws | Strikes | Drop table (weight, quantity) |
|---|---|---|---|---|---|
| `rock_rusty` | Rusty Rock | 10 | 2 | 3 | Coal 45 (1–2), Iron 40 (1–2), Copper 15 (1) |
| `rock_crystal` | Crystal Rock | 40 | 2 | 5 | Iron 30 (1–2), Copper 30 (1–2), Silver 28 (1), Gold 10 (1), Diamond 2 (1) |
| `rock_ancient` | Ancient Rock | 120 | 3 | 7 | Iron 20 (1–3), Silver 30 (1–2), Gold 30 (1), Diamond 20 (1) |

- **Drops.** On each draw, one entry is picked by weight, then a quantity is picked uniformly from its range. Drops of the same
  material are merged. The odds are shown on the mine screen. A test draws 20,000 times and checks the results against the
  configured odds.
- **All or nothing.** `FurnaceMining.Mine` first checks that the character owns the rock and that every drop fits in the
  inventory. Only then does it remove one rock and add every material. A failed check changes nothing, so materials are never
  lost or duplicated.
- **Strikes are presentation only.** The number of strikes needed comes from the rock's difficulty value. Strikes do not
  change the drops: mining is deliberately simple, and skill is measured by the forge.
- The result is saved as soon as the rock breaks, before the reveal is put away.
- Price is stored for the shop (Milestone 06).

## Weapon recipes (Milestone 04)

| ID | Weapon | Type | Materials | Base damage / durability / weight |
|---|---|---|---|---|
| `rcp_iron_dagger` | Iron Dagger | Dagger | Iron 2 | 6 / 20 / 2 |
| `rcp_copper_hatchet` | Copper Hatchet | Axe | Iron 1, Copper 2, Coal 1 | 10 / 24 / 6 |
| `rcp_iron_longsword` | Iron Longsword | Sword | Iron 3, Coal 1 | 12 / 30 / 6 |
| `rcp_silver_rapier` | Silver Rapier | Sword | Iron 1, Silver 2 | 12 / 26 / 3 |
| `rcp_gilded_mace` | Gilded Mace | Mace | Iron 2, Gold 1, Coal 1 | 16 / 34 / 9 |
| `rcp_diamond_edge` | Diamond Edge Sword | Sword | Iron 1, Diamond 1 | 14 / 30 / 5 |

Every recipe needs forge rank 1. The rank requirement exists and is checked; later recipes can raise it.

## Crafting flow and the material rules

`select recipe → check → confirm → materials used + pending craft saved → forge shift → result → weapon saved`

- **Validate before anything changes.** `FurnaceCrafting.Check` returns the first problem: unknown recipe, a craft already in
  progress, a full weapon rack (500), the rank too low, or missing materials. The screen shows the reason, and nothing is used.
- **Confirmation.** The first press of FORGE THIS WEAPON only asks for confirmation. The second press starts the craft.
- **One save holds the truth.** `FurnaceCrafting.Begin` removes the materials and records a *pending craft* (its craft ID,
  recipe and the exact materials used) in the same step, then the game saves. At every moment the save holds either the
  materials or the pending craft that used them, never both and never neither.
- **Completing is idempotent.** The craft ID becomes the weapon's ID. `Complete` creates the weapon and clears the pending
  craft together. Calling it again for the same craft returns the existing weapon and creates nothing.
- **Cancellation and failure rules** are config values:
  - `refundOnCancel` (default **on**): the craft is cancelled if the player starts a plain shift, replays the tutorial or leaves
    to the main menu during the crafting shift. RESTART from the pause menu keeps the craft and replays its shift. If the game
    closes mid-craft, the pending craft is found the next time the forge opens and is settled by the same rule. When the rule is
    on, every material used comes back, and the screen says so.
  - `minimumQuality` (default **0**): a finished craft below this quality makes no weapon ("THE BLADE CRACKED"). With the
    default, every finished craft makes a weapon.
  - `refundOnFailure` (default **off**): whether a craft below the minimum quality returns its materials.
- **Statistics.** Each weapon created adds 1 to the character's `weapons_crafted` counter. The existing
  `TotalWeaponsForged` statistic keeps its Milestone 01 meaning: workpieces of Fine quality or better.

## Quality: rhythm decides it

`FurnaceRunPerformance` is the structured result of the shift: Perfect, Good, Miss and Wrong counts; phrases and successful
phrases; best combo; Fever activations; and workpieces completed out of the total.

```
accuracy   = (Perfect + 0.6 × Good) / (phrases × 4)
phrases    = successful phrases / phrases
combo      = min(1, best combo / 10)
fever      = min(1, Fever activations / 1)
completion = completed workpieces / total workpieces
quality    = 100 × (0.45 accuracy + 0.25 phrases + 0.15 combo + 0.05 fever + 0.10 completion) − 30 × (Wrong / (phrases × 4))
```

The result is clamped to 0–100 and rounded. Every weight, the Good credit, the wrong-action penalty and both targets are config
values. Weights are relative, so they need not total 100. A wrong action costs more than a miss because it is the one mistake
that also takes points off directly.

**Rarity.** The quality tier comes from thresholds in the config: Common 0, Uncommon 35, Rare 55, Epic 70, Legendary 85,
Mythic 95. The final rarity is the **lower** of that tier and *rarest material + 2*. The headroom of 2 is configurable.

- A lucky Diamond (Legendary) never makes a weapon rare by itself. Quality 10 with a Diamond is still Common.
- Materials set the *ceiling*. Iron alone can reach Rare at most. A Diamond lets a flawless shift reach Mythic.

**Properties.**

- Damage, durability and weight start from the recipe's base values plus each material's contribution per unit.
- Damage and durability are then scaled by quality: from ×0.6 at quality 0 to ×1.4 at quality 100, both configurable.
- Weight comes from the materials only.
- The weapon takes its element and display color from its rarest material.

The recipe screen shows the damage and durability range from quality 0 to 100, and the highest rarity the materials allow.

Worked example: a Diamond Edge Sword starts at 14 + 4 (Iron) + 14 (Diamond) = 32 damage. A flawless shift gives quality 100,
so damage is 32 × 1.4 ≈ 45. The rarity is Mythic, and the element is Prismatic. The Play Mode check got exactly this.

## Saves (version 4)

Version 4 adds three things to each character: `Weapons`; `HasPendingCraft` with `PendingCraft`; and `StarterKitGranted`.
Saves from versions 1–3 load with no weapons, no pending craft and the kit not yet given. Their inventory is kept, and nothing
is reset. On load, an invalid weapon or pending craft is dropped with a warning, the same way invalid cards are. A pending
craft that names an existing weapon is treated as finished.

## Known limitations

- The weapon inventory screen (equip, unequip, sell) is Milestone 05. Weapons are created and saved, and the recipe screen
  shows how many the character owns.
- Rocks come only from the starter kit and from finished shifts until the shop (Milestone 06).
- Mining strikes have no sound of their own yet. Material icons are colors, not drawn art.
- A crafting shift is the full five-workpiece shift. A shorter, recipe-specific phrase set could be added in the forge config later.
