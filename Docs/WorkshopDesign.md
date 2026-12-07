# Workshop Design: Mining, Crafting, the Armory and the Economy (Milestones 03–06)

This records the decisions behind mining (roadmap Milestone 03), weapon crafting (Milestone 04), the weapon collection with
selling (Milestone 05), and the economy: Forge Coin rewards, the shop, hammer skins and character slots (Milestone 06). The code is the source of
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
5. **Weapons** (the armory): the player lists, sorts and inspects owned weapons, equips one, and sells any for Forge Coins.
6. **Every finished shift**, crafted or not, grants 1 Rusty Rock and 1 Crystal Rock (configurable), and every finished
   workpiece pays Forge Coins.
7. **Shop**: Forge Coins buy more rocks, common materials, hammer skins and character slots.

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
- A rock's price is its shop price (0 means the shop does not sell it).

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

## The armory and selling (Milestone 05)

Every crafted weapon is a unique item with its own ID. It stores its recipe, name, materials, rarity, quality, stats, element,
craft time and craft ID. The armory is opened from WEAPONS on the forge start screen or the workshop tabs.

- **List**: 8 weapons a page, colored by rarity, with PREV / NEXT. SORT cycles Newest, Rarity, Quality and Damage. Ties stay
  newest first. The header shows Forge Coins and `WEAPONS n / 500` (the capacity).
- **Inspect**: name, rarity, type, quality, stats, element, materials used, craft time, sell price and equipped state.
- **Equip / unequip**: a character has one equipped weapon (`FurnaceCharacter.EquippedWeaponId`), so two weapons can never both
  be equipped. `FurnaceArmory.Equip` accepts only a weapon the character owns. Each change is saved at once.
- **Sell**: SELL asks first (CONFIRM SALE / KEEP IT). If the weapon is equipped, the question says so in red and the sale also
  unequips it. `FurnaceArmory.Sell` is the only code that pays for a weapon. It removes the weapon, unequips it, adds the coins and
  counts the sale (`weapons_sold`, `coins_from_sales`) in one step, or changes nothing. It refuses a weapon that is not owned, an
  equipped weapon without confirmation, and a sale that would overflow the wallet. Selling the same weapon twice pays once,
  because the second call no longer finds it. The UI only sends commands. It never changes coins or weapons itself.

**Price** = Σ(material base value × count) × rarity multiplier × quality factor, rounded, and never below the minimum price
(default 1). The quality factor runs linearly from 0.5 at quality 0 to 1.5 at quality 100. Rarity multipliers are 1, 1.25, 1.6,
2.2, 3 and 4.5 (Common to Mythic). All of these are in the Selling section of `FurnaceWorkshopConfig`. Because rarity comes from
quality, the price mostly rewards rhythm skill. Material value only sets the base. Example: a quality 100 Diamond Edge Sword
(Iron 5 + Diamond 120) sells for 125 × 4.5 × 1.5 ≈ 844 coins. The Play Mode check got exactly this.

**Forge Coins** live in `FurnaceCharacter.Wallet` (`FurnaceWallet`). The balance is never negative and is capped at 10¹². Only
domain services change it: selling and shift rewards add coins, and the shop (`FurnaceShop.Buy`) is the only code that spends them.

The collectible **card catalog** (85 cards) and its collection screen were delivered in Milestone 02. CARD COLLECTION on the forge
start screen opens them. Cards and weapons remain separate: cards are never weapons and are not sold.

## The economy (Milestone 06)

There is one currency, **Forge Coins**, kept per character. There is no premium currency and nothing is bought with real money.

**Earning.** Every finished workpiece pays coins by its result: Masterwork 14, Fine 9, needs rework 3. Finishing the whole shift
adds 25, paid with the last workpiece. The coins are written into the same reward-ledger entry as that workpiece's card
(`FurnaceCardRewards.GrantOnce`), so a repeated completion event, a retry or a reload never pays twice. The reveal shows the coins
with the card, and the shift summary shows the total. A clean five-workpiece shift earns about 70–95 coins. Selling weapons
(Milestone 05) is the other source.

**The shop** (SHOP on the forge start screen, or the workshop tabs) has four categories:

| Category | What | Price comes from |
|---|---|---|
| Rocks | One rock | The rock's own price: Rusty 10, Crystal 40, Ancient 120 |
| Materials | One unit of Coal, Iron or Copper | Shop offers in the config: 6, 15 and 33 |
| Hammers | A hammer skin | The hammer's price, with a forge-rank requirement |
| Slots | The next locked character slot | The character slot config: 2,500 and 7,500 |

Rare materials (Silver, Gold, Diamond) are not sold: they come only from rocks, so mining stays worthwhile.

**Transactions.** `FurnaceShop.Buy` recomputes the offer from the rules and the save (prices never come from the UI), checks
everything (known offer, rank, not already owned, room in the inventory, enough coins), and only then spends the coins and grants
the item, in one step. A refusal changes nothing. Coins never go negative, a hammer or slot can never be bought twice, and the
`purchases` and `coins_spent` counters record each purchase. The UI asks first: BUY shows the price, CONFIRM PURCHASE spends it,
and NOT NOW cancels. Every purchase is saved at once.

**Hammer skins.** Ten hammers, all with original names: Apprentice (free, everyone owns it), Cinderbite (450, rank 2),
Frostline (1,200, rank 3), Verdigris Maul (3,000, rank 5) and Starfall (7,000, rank 8), plus five Mythic hammers. Four are named
for the developers and come only from redeem codes (price 0, so the shop never sells them; once owned they appear in the Hammers
tab to equip): Primmer's Tidebreaker (blue), Aela's Blossom Hammer (pink) and Lowis's Emerald Warden (green) with a 9% bonus, and
Wvlf's Crimson Fang (crimson), the best hammer, with the 10% maximum. The fifth, Charm (dusky plum, 9%), is sold for 12,000 at
rank 12. Each has its own strike spark color,
head color and strike pitch. These are cosmetic and are kept separate from the one gameplay modifier: a small Forge Coin bonus on
shift rewards (Frostline 3%, Verdigris 5%, Starfall 8%; at most 10%). No hammer changes timing windows, score or weapon quality,
so nothing bought makes the rhythm easier. The bonus is worked out on the shift's running total, so it pays the full percentage
(84 base coins at 3% pays 86) instead of losing it to rounding. Owned hammers are equipped from the shop's Hammers tab.

**Character slots.** Buying a slot unlocks it on the account, paid with the active character's coins. On the profile screen
an empty slot now says SELECT TO AWAKEN A NEW SMITH, and selecting it runs the race awakening for a new character. A race that
was already rolled is replayed, never rerolled. Locked slots show their shop price. Each character keeps its own coins,
materials, weapons and hammers. The forge scene applies the slot config on load, because slot prices are not saved.

**Balancing.** The numbers aim for "skill pays, buying does not":
- A rock's expected material value is within 25% of its price (Rusty about 11 for 10, Crystal about 37 for 40, Ancient about 146
  for 120), so buying a rock is roughly a fair trade. The profit comes from crafting it into a weapon, and the weapon's price
  depends on quality, which only rhythm decides.
- Bought materials cannot be turned into profit. Even at quality 100, a weapon made only from shop materials sells for less than
  the materials cost. This is why Copper is 33: at 24 a perfect Copper Hatchet made a profit with no mining, and at 30 it still did
  for a Gildhand smith (+12% sell value, Milestone 07: cost 81, sale 85). At 33 it costs 87. Tests enforce this for every race.
- A first hammer costs about five good shifts. A second character slot costs about 25–30 shifts, or a few good weapon sales.

## Race effects in the workshop (Milestone 07)

The smith's race now applies outside the rhythm shift too: Mining Power changes the strikes per rock, Ore Discovery can add a bonus
draw, Rare Ore Chance weights up Rare-or-better drops, Material Yield scales each drop, Weapon Quality scales the crafted quality,
Weapon Sell Value scales sell prices, and Forge Coin Gain adds to the hammer's coin bonus. Details and numbers are in
[RaceSystemDesign.md](RaceSystemDesign.md), section 10. The shop's prices are not changed by race. The balance tests still pass with
the strongest economy race (Gildhand, +12% sell value): bought materials still never craft into a profit for any race (`NoRaceCanProfitFromBuyingMaterialsToCraftAndSell`).

## Redeem codes

The main menu has a REDEEM CODE panel. A code is typed (case, spaces and dashes are ignored) and REDEEM, or Enter, sends it to
`FurnaceRedeemController`, which calls the domain service `FurnaceRedeem.Redeem`. The view only displays the result.

- Rewards go to the active smith at once and the account is saved straight away. Each code works once per smith; a second smith
  can use it once too.
- Kinds of code: one per developer hammer, one that gives every hammer in the catalog, and one that gives 50,000 Forge Coins.
- A refused code changes nothing. A code whose hammers are already owned, or whose coins would overflow the wallet, is refused and
  is not used up.
- Only salted SHA-256 hashes of the codes are in the source (`FurnaceDefaultWorkshop.CreateRedeemCodes`); the plain codes are kept
  by the team. To add a code, put `FurnaceRedeem.HashOf("NEW-CODE")` and its reward in that list.
- This is an offline game, so codes are a convenience, not a security boundary: anyone who learns a code can use it.

## Saves (versions 4, 5, 6 and 7)

Version 4 adds three things to each character: `Weapons`; `HasPendingCraft` with `PendingCraft`; and `StarterKitGranted`.
Saves from versions 1–3 load with no weapons, no pending craft and the kit not yet given. Their inventory is kept, and nothing
is reset. On load, an invalid weapon or pending craft is dropped with a warning, the same way invalid cards are. A pending
craft that names an existing weapon is treated as finished.

Version 5 adds `ForgeCoins` to each character. Older saves load with 0 coins. A negative or too-large balance is clamped with a
warning. Each weapon's rarity, quality and materials round-trip unchanged, and the tests cover this.

Version 6 adds `Hammers` (owned hammer IDs) to each character and `Coins` to each reward-ledger entry. Older saves own only the
starter hammer, and their ledger entries paid 0 coins. An invalid hammer ID is dropped with a warning. An equipped hammer the
character does not own is replaced by the starter hammer, also with a warning. Unlocked slots were already saved.

Version 7 adds `RedeemedCodes` (hashes of the codes each character has used). Older saves have used none. An invalid entry is
dropped with a warning.

## Known limitations

- The redeem panel always uses the built-in hammer list (`FurnaceDefaultWorkshop.CreateHammers`), because the main menu does not
  load the workshop config. A hammer added only in the config asset cannot be granted by a code.
- The character profile shows a hammer by a name made from its ID (for example "Hammer Frostline"), because the character
  scene does not load the workshop config.
- A coin bonus restarts its running total when the forge scene reloads in the middle of a shift, so at most 1 coin of rounding
  can be lost there.
- The shop lists 6 offers per page. More hammers or materials page with PREV / NEXT.
- An equipped weapon has no gameplay effect yet. Equipping only records the choice.
- The armory is a single list with a sort and no filter. At 500 weapons that is 63 pages.
- Mining strikes have no sound of their own yet. Material and weapon icons are colors, not drawn art.
- A crafting shift is the full five-workpiece shift. A shorter, recipe-specific phrase set could be added in the forge config later.
