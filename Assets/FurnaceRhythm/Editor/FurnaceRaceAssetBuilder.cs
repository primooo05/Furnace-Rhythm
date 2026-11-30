#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using FurnaceRhythm.Config;
using FurnaceRhythm.Domain;
using UnityEditor;
using UnityEngine;

namespace FurnaceRhythm.EditorTools
{
    /// <summary>
    /// Seeds the race assets, race catalog and slot configuration from the shipped Domain defaults. Existing race
    /// assets are left as designers tuned them; only missing assets are created and missing portraits assigned.
    /// </summary>
    public static class FurnaceRaceAssetBuilder
    {
        /// <summary>Folder holding the race assets.</summary>
        public const string RaceFolder = "Assets/_Project/Config/Races";
        /// <summary>Path of the race catalog.</summary>
        public const string CatalogPath = RaceFolder + "/FurnaceRaceCatalog.asset";
        /// <summary>Path of the slot configuration.</summary>
        public const string SlotConfigPath = "Assets/_Project/Config/Characters/FurnaceCharacterSlots.asset";

        private struct Flavor
        {
            public string Epithet;
            public string Lore;
            public string Passive;
            public string Accent;
            public FurnaceRaceVisualEffect Effect;
        }

        private static readonly Dictionary<string, Flavor> Flavors = new Dictionary<string, Flavor>
        {
            ["hearthkin"] = new Flavor
            {
                Epithet = "Hearth-born village smiths",
                Lore = "Raised beside the common hearths of the lowland villages, Hearthkin learn the forge before they learn to read. They are rarely brilliant and almost never careless.",
                Passive = "Steady hands turn near-misses into honest work: Good strikes are worth more, though Perfect strikes earn a little less.",
                Accent = "F0A060", Effect = FurnaceRaceVisualEffect.None,
            },
            ["cinderborn"] = new Flavor
            {
                Epithet = "Heat-gifted",
                Lore = "Cinderborn are born with embers under their skin and feel the exact moment metal is ready. Cold water and patience are another matter.",
                Passive = "Your Heat strikes burn brighter, and your Quench strikes suffer for it.",
                Accent = "FF7A2A", Effect = FurnaceRaceVisualEffect.Embers,
            },
            ["gearwright"] = new Flavor
            {
                Epithet = "Precision craftsmen",
                Lore = "Gearwrights measure twice, strike once and keep a loupe on a chain. Their work is exacting, and so is their patience with sloppy strikes.",
                Passive = "Perfect strikes earn more and Good strikes earn less. Later, finer weapons but a weaker pickaxe arm.",
                Accent = "5CC8C8", Effect = FurnaceRaceVisualEffect.None,
            },
            ["hammerjaw"] = new Flavor
            {
                Epithet = "Heavy forgers",
                Lore = "Broad as an anvil and nearly as patient, Hammerjaws were quarry-folk before they were smiths. Their hammer blows are famous; their finesse is not.",
                Passive = "Hammer strikes land much harder, while Heat and Quench are clumsier.",
                Accent = "B4C49A", Effect = FurnaceRaceVisualEffect.None,
            },
            ["deepdelver"] = new Flavor
            {
                Epithet = "Rare-material finders",
                Lore = "Deepdelvers grew up in the lamp-lit seams far below the forge-cities. They smell a silver vein through stone and never panic when a strike goes wrong.",
                Passive = "One missed strike per shift keeps your combo alive, but combo bonuses are smaller. Later, more ore and rarer ore.",
                Accent = "F2D068", Effect = FurnaceRaceVisualEffect.Glints,
            },
            ["gildhand"] = new Flavor
            {
                Epithet = "Weapon-value appraisers",
                Lore = "Gildhands come from merchant guilds where a blade's worth is judged at a glance. They chase the flawless piece, because the flawless piece is what sells.",
                Passive = "Masterwork pieces earn bonus points and Good strikes earn less. Later, weapons sell for more.",
                Accent = "E890B8", Effect = FurnaceRaceVisualEffect.Glints,
            },
            ["rimeborn"] = new Flavor
            {
                Epithet = "Cooling and finishing specialists",
                Lore = "From the glacier forges of the north, Rimeborn quench steel with bare hands. Their finishing is immaculate, but heating metal always feels like hard work.",
                Passive = "Quench strikes earn far more and Masterworks earn a bonus, while Heat strikes earn less.",
                Accent = "A8E8FF", Effect = FurnaceRaceVisualEffect.Frost,
            },
            ["bellowsong"] = new Flavor
            {
                Epithet = "Rhythm-keepers",
                Lore = "Bellowsong smiths sing to the beat of their bellows, and the whole forge keeps time with them. Once a rhythm starts, they make it count.",
                Passive = "The combo bonus is larger and grows one step further, but every single strike is worth a little less.",
                Accent = "A6D86A", Effect = FurnaceRaceVisualEffect.None,
            },
            ["starforged"] = new Flavor
            {
                Epithet = "Meteor-touched masters",
                Lore = "Starforged carry flecks of fallen star-metal in their blood. In their hands a perfect piece becomes remarkable, and a merely good one feels like failure.",
                Passive = "Perfect strikes and Masterworks earn more, while Good strikes earn much less. Later, rare ore and finer weapons.",
                Accent = "B8C8FF", Effect = FurnaceRaceVisualEffect.Stardust,
            },
            ["kilnspirit"] = new Flavor
            {
                Epithet = "The flame that never dies",
                Lore = "A Kilnspirit is a forge-fire that learned to walk, wearing a mask of fired clay. It cannot be fully put out, so even its mistakes leave something behind.",
                Passive = "Unique: a Miss still scores points, and Masterworks earn a bonus. Perfect strikes and combos earn less.",
                Accent = "FFB050", Effect = FurnaceRaceVisualEffect.SpiritFlame,
            },
        };

        /// <summary>Creates any missing race, catalog and slot assets and returns the catalog.</summary>
        /// <returns>The race catalog.</returns>
        [MenuItem("Furnace Rhythm/Build Race Catalog")]
        public static FurnaceRaceCatalog EnsureAssets()
        {
            EnsureFolder("Assets/_Project/Config", "Races");
            EnsureFolder("Assets/_Project/Config", "Characters");

            List<FurnaceRaceAsset> assets = new List<FurnaceRaceAsset>();
            foreach (FurnaceRaceDefinition race in FurnaceDefaultRaces.CreateDefinitions())
            {
                string path = RaceFolder + "/Race_" + race.DisplayName.Replace(" ", string.Empty) + ".asset";
                FurnaceRaceAsset asset = AssetDatabase.LoadAssetAtPath<FurnaceRaceAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<FurnaceRaceAsset>();
                    Flavor flavor = Flavors[race.Id];
                    List<FurnaceRaceStatModifier> stats = new List<FurnaceRaceStatModifier>();
                    foreach (FurnaceRaceModifier modifier in race.Modifiers)
                        stats.Add(new FurnaceRaceStatModifier((FurnaceRaceStat)Enum.Parse(typeof(FurnaceRaceStat), modifier.Type.ToString()), modifier.Value));
                    ColorUtility.TryParseHtmlString("#" + flavor.Accent, out Color accent);
                    asset.Configure(race.Id, race.DisplayName, flavor.Epithet, (FurnaceRarityTier)Enum.Parse(typeof(FurnaceRarityTier), race.Rarity.ToString()),
                        race.Weight, flavor.Lore, race.PassiveName, flavor.Passive, stats.ToArray(), accent, flavor.Effect);
                    AssetDatabase.CreateAsset(asset, path);
                }

                if (asset.Portrait == null)
                {
                    asset.SetPortrait(FurnaceRacePortraitGenerator.EnsurePortrait(asset.RaceId));
                    EditorUtility.SetDirty(asset);
                }

                assets.Add(asset);
            }

            FurnaceRaceCatalog catalog = AssetDatabase.LoadAssetAtPath<FurnaceRaceCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<FurnaceRaceCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            // Keep any extra race assets a designer added to the catalog.
            foreach (FurnaceRaceAsset existing in catalog.Races)
            {
                if (existing != null && !assets.Contains(existing))
                    assets.Add(existing);
            }

            catalog.Configure(assets.ToArray(), new[]
            {
                Style(FurnaceRarityTier.Common, "COMMON", "A4B0B2", 0, 0.15f),
                Style(FurnaceRarityTier.Uncommon, "UNCOMMON", "6CC48E", 1, 0.3f),
                Style(FurnaceRarityTier.Rare, "RARE", "4FA8F5", 2, 0.5f),
                Style(FurnaceRarityTier.Epic, "EPIC", "B47CF5", 3, 0.7f),
                Style(FurnaceRarityTier.Legendary, "LEGENDARY", "F7B940", 4, 0.88f),
                Style(FurnaceRarityTier.Mythic, "MYTHIC", "FF5C72", 5, 1f),
            }, FurnaceRacePortraitGenerator.EnsurePortrait("unknown"));
            EditorUtility.SetDirty(catalog);

            if (AssetDatabase.LoadAssetAtPath<FurnaceCharacterSlotConfig>(SlotConfigPath) == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<FurnaceCharacterSlotConfig>(), SlotConfigPath);

            AssetDatabase.SaveAssets();
            Validate(catalog);
            return catalog;
        }

        /// <summary>Loads the slot configuration asset.</summary>
        /// <returns>The asset, or null.</returns>
        public static FurnaceCharacterSlotConfig LoadSlotConfig()
        {
            return AssetDatabase.LoadAssetAtPath<FurnaceCharacterSlotConfig>(SlotConfigPath);
        }

        // Catches Config/Domain enum drift and invalid assets at build time instead of at runtime.
        private static void Validate(FurnaceRaceCatalog catalog)
        {
            foreach (FurnaceRaceStat stat in Enum.GetValues(typeof(FurnaceRaceStat)))
            {
                if (!Enum.IsDefined(typeof(FurnaceModifierType), stat.ToString()))
                    Debug.LogError("FurnaceRaceStat." + stat + " has no FurnaceModifierType twin.");
            }

            foreach (FurnaceRarityTier tier in Enum.GetValues(typeof(FurnaceRarityTier)))
            {
                if (!Enum.IsDefined(typeof(FurnaceRarity), tier.ToString()))
                    Debug.LogError("FurnaceRarityTier." + tier + " has no FurnaceRarity twin.");
            }

            foreach (FurnaceRaceAsset race in catalog.Races)
            {
                try
                {
                    FurnaceRaceCatalogMapper.ToDefinition(race);
                }
                catch (ArgumentException exception)
                {
                    Debug.LogError("Race asset '" + (race != null ? race.name : "null") + "' is invalid: " + exception.Message, race);
                }
            }
        }

        private static FurnaceRarityStyle Style(FurnaceRarityTier tier, string label, string hex, int frame, float intensity)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return new FurnaceRarityStyle(tier, label, color, FurnaceRacePortraitGenerator.EnsureFrame(frame), intensity);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
