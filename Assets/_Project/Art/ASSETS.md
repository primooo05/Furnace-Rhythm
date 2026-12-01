# Asset register

| Asset | Generator tool | Date created | Prompt reference | License terms |
|---|---|---|---|---|
| `hot_billet_anvil_concept.png` | OpenAI Media Service API (C2PA record) | 2026-11-08 (C2PA record) | Prompt not present; see `ArtSource/hot_billet_anvil_concept_provenance.md` | Not recorded; verify the applicable generator terms before distribution |

| `UI/*.png` (panels, glow, embers, sparks, vignette, fades, brick tile, metal grain, rivet, furnace arch, ring, hazard stripes) | Drawn procedurally by `FurnaceMenuArtGenerator` (project editor tooling) | 2026-11-30 | No prompt; generated in code | Project-owned |
| `Gameplay/env_billet_hot.png`, `Gameplay/env_billet_cold.png`, `Gameplay/env_anvil_base.png` | Cut from `hot_billet_anvil_concept.png` by `FurnaceGameplayArtGenerator` (billet masked by its outline, anvil top inpainted, cold billet recolored to steel) | 2026-11-30 | Derived from the concept image above | Same terms as the concept image |
| `Gameplay/ui_icon_heat.png`, `Gameplay/ui_icon_hammer.png`, `Gameplay/ui_icon_quench.png` | Drawn procedurally by `FurnaceGameplayArtGenerator` | 2026-11-30 | No prompt; generated in code | Project-owned |
| `Characters/Races/char_race_<id>_portrait.png` (10 races + `unknown`) | Drawn procedurally by `FurnaceRacePortraitGenerator` (signed-distance shapes, 256×256, transparent) | 2026-12-01 | No prompt; generated in code. **Placeholder art**, not final | Project-owned |
| `UI/Rarity/ui_frame_rarity_<tier>.png` (common … mythic), `UI/Rarity/ui_reveal_rays.png` | Drawn procedurally by `FurnaceRacePortraitGenerator`; frames are neutral grey metal tinted per rarity at runtime | 2026-12-01 | No prompt; generated in code | Project-owned |
| `UI/tmp_title_*.mat` | Copies of the TextMesh Pro LiberationSans SDF material with underlay settings | 2026-11-30 | n/a | TextMesh Pro and Liberation Sans (SIL OFL) terms |

Generated UI art is written only when a file is missing, so painted replacements saved under the same names are kept.

The original image pixels are retained outside `Assets/` at `ArtSource/hot_billet_anvil_concept_original.png`. The source did not include a prompt; add it to `ArtSource/` if it becomes available.
The Unity import is resized to 1024×683 for its 650×432 presentation size, uses real alpha transparency, and has embedded metadata removed.

### Race portraits: spec for final art

The procedural portraits are stand-ins. Painted replacements saved under the same file names are kept, because the generator only writes missing files.

- **Format:** 512×512 PNG with a transparent background, imported as a single sprite. The UI scales it to 340–400 px.
- **Framing:** head and shoulders, with the eyes about 42% from the top and the shoulders touching the bottom edge. Each race reads as a distinct silhouette at 64 px, the size of the slot thumbnails.
- **Content:** no text, no frame and no rarity colour in the portrait. Rarity comes only from the separate frame and glow. Light comes from the upper left, with a warm forge rim light from below.
- **Identity:**
  - Hearthkin: bearded, broad-nosed, leather apron.
  - Cinderborn: obsidian skin, glowing cracks, flame crown.
  - Gearwright: goggles and monocle, buttoned coat.
  - Hammerjaw: block-headed, plated shoulders, tusks.
  - Deepdelver: miner's helmet lamp, long ears, braided beard.
  - Gildhand: gem circlet, gold collar.
  - Rimeborn: ice-white hair, frost crown, collar ring.
  - Bellowsong: curled horns, singing mouth, bellows wings.
  - Starforged: deep-blue star-flecked skin, crystal shoulders, crest.
  - Kilnspirit: a living flame wearing a cracked clay half-mask.
