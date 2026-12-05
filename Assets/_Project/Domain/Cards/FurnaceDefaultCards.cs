using System.Collections.Generic;
using System.Text;

namespace FurnaceRhythm.Domain
{
    /// <summary>
    /// The shipped catalog of 85 original collectible cards (20 Common, 20 Uncommon, 15 Rare, 15 Epic, 10 Legend, 5 Mythic)
    /// and the per-stage odds. Configuration assets are built from these and may be edited by designers.
    /// </summary>
    public static class FurnaceDefaultCards
    {
        private static readonly string[] _common =
        {
            "Iron Nail", "Bellows Leather", "Quench Bucket", "Soot Rag", "Coal Scuttle", "Tong Grip", "Rivet Pouch", "Apprentice Apron",
            "Forge Bench", "Anvil Horn", "Slag Heap", "Cooling Rack", "Water Barrel", "Spark Guard", "Whetstone", "Bent Horseshoe",
            "Ash Broom", "Chisel Set", "Ingot Mold", "Furnace Door",
        };

        private static readonly string[] _uncommon =
        {
            "Copper Bellows", "Night Shift Lantern", "Tempered Chisel", "Riveted Gauntlet", "Brass Gauge", "Steam Valve", "Hearth Cat",
            "Ore Cart", "Crucible Lid", "Drift Punch", "Swage Block", "Flux Jar", "Cinder Hawk", "Rail Hammer", "Chain Hoist",
            "Pressure Dial", "Mill Wheel", "Foundry Whistle", "Signal Lamp", "Twin Tongs",
        };

        private static readonly string[] _rare =
        {
            "Crystal Quench", "Gearwright Compass", "Hearth Guardian", "Teal Ember", "Furnace Heart", "Night Foundry", "Cobalt Rivet",
            "Singing Anvil", "Ember Lattice", "Molten Ribbon", "Steam Serpent", "Oxidized Crown", "Clockwork Bellows", "Coral Slag",
            "Violet Spark",
        };

        private static readonly string[] _epic =
        {
            "Forge Titan", "Ashen Phoenix", "Iron Tide", "Star-Metal Ingot", "Thunder Anvil", "Molten Choir", "Frost-Tempered Blade",
            "Ember Colossus", "Machine Oracle", "Copper Dragon", "Gilded Furnace", "Rift Hammer", "Obsidian Bloom", "Storm Bellows",
            "Lantern Warden",
        };

        private static readonly string[] _legend =
        {
            "The First Hearth", "Anvil of Ages", "Eternal Ember", "Crown of Rivets", "The Iron Choir", "Sunforge", "Hammer of the Deep",
            "The Quenching Sea", "Clockwork Saint", "Moonsteel Relic",
        };

        private static readonly string[] _mythic =
        {
            "Heart of the Furnace", "The Unbroken Rhythm", "Starfall Anvil", "Ember Sovereign", "The Last Quench",
        };

        /// <summary>Gets the shipped card definitions.</summary>
        /// <returns>85 cards.</returns>
        public static List<FurnaceCardDefinition> CreateCards()
        {
            List<FurnaceCardDefinition> cards = new List<FurnaceCardDefinition>();
            Add(cards, _common, FurnaceCardRarity.Common);
            Add(cards, _uncommon, FurnaceCardRarity.Uncommon);
            Add(cards, _rare, FurnaceCardRarity.Rare);
            Add(cards, _epic, FurnaceCardRarity.Epic);
            Add(cards, _legend, FurnaceCardRarity.Legend);
            Add(cards, _mythic, FurnaceCardRarity.Mythic);
            return cards;
        }

        /// <summary>Gets the shipped catalog.</summary>
        /// <returns>A validated catalog.</returns>
        public static FurnaceCardCatalog CreateCatalog() => new FurnaceCardCatalog(CreateCards());

        /// <summary>
        /// Gets the shipped odds per stage (percent, Common to Mythic). Stages 1-2 favour Common, 3-4 favour Rare and
        /// stage 5 favours Legend; Mythic is never more likely than 20% and nothing is guaranteed.
        /// </summary>
        /// <returns>Five tables.</returns>
        public static double[][] StagePercentages() => new[]
        {
            new[] { 55d, 30d, 10d, 4d, 1d, 0d },
            new[] { 45d, 32d, 15d, 6d, 2d, 0d },
            new[] { 20d, 25d, 32d, 15d, 6d, 2d },
            new[] { 15d, 22d, 35d, 18d, 7d, 3d },
            new[] { 4d, 8d, 16d, 22d, 30d, 20d },
        };

        /// <summary>Makes a stable ID from a card name, for example "Star-Metal Ingot" becomes "card_star_metal_ingot".</summary>
        /// <param name="name">Card name.</param>
        /// <returns>The ID.</returns>
        public static string IdFor(string name)
        {
            StringBuilder builder = new StringBuilder("card_");
            bool separator = false;
            foreach (char character in name.ToLowerInvariant())
            {
                if ((character >= 'a' && character <= 'z') || (character >= '0' && character <= '9'))
                {
                    if (separator && builder.Length > 5)
                        builder.Append('_');
                    builder.Append(character);
                    separator = false;
                }
                else
                {
                    separator = true;
                }
            }

            return builder.Length > 32 ? builder.ToString(0, 32) : builder.ToString();
        }

        private static void Add(List<FurnaceCardDefinition> cards, string[] names, FurnaceCardRarity rarity)
        {
            for (int index = 0; index < names.Length; index++)
            {
                // Motifs rotate so neighbouring cards of a rarity never share an emblem.
                int motif = (index * 5 + (int)rarity * 3) % FurnaceCardDefinition.MotifCount;
                cards.Add(new FurnaceCardDefinition(IdFor(names[index]), names[index], rarity, motif));
            }
        }
    }
}
