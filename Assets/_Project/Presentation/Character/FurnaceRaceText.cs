using System;
using System.Globalization;
using System.Text;
using FurnaceRhythm.Config;
using UnityEngine;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Formats race, equipment and stat values for display. Display wording only; no rules.</summary>
    public static class FurnaceRaceText
    {
        /// <summary>Colour of benefit lines.</summary>
        public static readonly Color BonusColor = new Color32(0x7F, 0xD8, 0xB0, 0xFF);
        /// <summary>Colour of drawback lines.</summary>
        public static readonly Color DrawbackColor = new Color32(0xF0, 0x86, 0x7A, 0xFF);
        /// <summary>Colour of the note that says where a workshop effect applies.</summary>
        public static readonly Color DormantColor = new Color32(0x8A, 0xA3, 0x9F, 0xFF);

        /// <summary>Gets whether the stat applies in the rhythm shift itself; the others apply in the workshop (mining, crafting, selling, coins).</summary>
        /// <param name="stat">The stat.</param>
        /// <returns>True for shift stats.</returns>
        public static bool IsShiftStat(FurnaceRaceStat stat)
        {
            return (int)stat < (int)FurnaceRaceStat.OreDiscovery;
        }

        /// <summary>Formats one modifier, for example "+15% Heat strike points".</summary>
        /// <param name="modifier">The modifier.</param>
        /// <returns>Rich text for TextMesh Pro.</returns>
        public static string Line(FurnaceRaceStatModifier modifier)
        {
            float value = modifier.Value;
            string signed = (value > 0f ? "+" : value < 0f ? "−" : string.Empty) +
                            Mathf.Abs(value).ToString("0.#", CultureInfo.InvariantCulture);
            string text;
            switch (modifier.Stat)
            {
                case FurnaceRaceStat.PerfectStrikePoints: text = signed + "% Perfect strike points"; break;
                case FurnaceRaceStat.GoodStrikePoints: text = signed + "% Good strike points"; break;
                case FurnaceRaceStat.HeatPhasePoints: text = signed + "% points in the Heat phase"; break;
                case FurnaceRaceStat.HammerPhasePoints: text = signed + "% points in the Hammer phase"; break;
                case FurnaceRaceStat.QuenchPhasePoints: text = signed + "% points in the Quench phase"; break;
                case FurnaceRaceStat.ComboBonus: text = signed + "% combo bonus"; break;
                case FurnaceRaceStat.ComboCap: text = signed + " combo step before the bonus stops growing"; break;
                case FurnaceRaceStat.ComboShield: text = Mathf.RoundToInt(value) + " miss per shift keeps your combo"; break;
                case FurnaceRaceStat.MissPoints: text = signed + " points even on a Miss"; break;
                case FurnaceRaceStat.MasterworkPoints: text = signed + " points per Masterwork"; break;
                case FurnaceRaceStat.OreDiscovery: text = signed + "% ore discovery"; break;
                case FurnaceRaceStat.RareOreChance: text = signed + "% rare ore chance"; break;
                case FurnaceRaceStat.MiningPower: text = signed + "% mining power"; break;
                case FurnaceRaceStat.MaterialYield: text = signed + "% material yield"; break;
                case FurnaceRaceStat.WeaponQuality: text = signed + "% weapon quality"; break;
                case FurnaceRaceStat.WeaponSellValue: text = signed + "% weapon sell value"; break;
                case FurnaceRaceStat.ForgeCoinGain: text = signed + "% Forge Coins earned"; break;
                default: text = signed + " " + modifier.Stat; break;
            }

            if (!IsShiftStat(modifier.Stat))
                // Own indented line, so a long note never wraps under the bullet.
                text += "\n<indent=1.1em><size=72%><color=#" + ColorUtility.ToHtmlStringRGB(DormantColor) + ">" + SystemNote(modifier.Stat) + "</color></size></indent>";
            return text;
        }

        /// <summary>Builds the bullet list of a race's benefits or drawbacks.</summary>
        /// <param name="race">The race.</param>
        /// <param name="bonuses">True for benefits, false for drawbacks.</param>
        /// <returns>Rich text, one line per modifier, or a dash when there are none.</returns>
        public static string List(FurnaceRaceAsset race, bool bonuses)
        {
            if (race == null)
                return "—";

            StringBuilder builder = new StringBuilder();
            // Shift effects first, then the workshop ones (each with a note saying where it applies).
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (FurnaceRaceStatModifier modifier in race.Modifiers)
                {
                    bool active = IsShiftStat(modifier.Stat);
                    if ((pass == 0) != active || (modifier.Value > 0f) != bonuses || modifier.Value == 0f)
                        continue;
                    if (builder.Length > 0)
                        builder.Append('\n');
                    builder.Append(bonuses ? "▲  " : "▼  ").Append(Line(modifier));
                }
            }

            return builder.Length > 0 ? builder.ToString() : "—";
        }

        /// <summary>Gets a readable name for an equipment item ID.</summary>
        /// <param name="itemId">Item ID, or empty.</param>
        /// <param name="emptyText">Text when nothing is equipped.</param>
        /// <returns>The display name.</returns>
        public static string Item(string itemId, string emptyText)
        {
            if (string.IsNullOrEmpty(itemId))
                return emptyText;
            if (itemId == "hammer_apprentice")
                return "Apprentice Hammer";

            // Until the weapon and hammer catalogs exist, derive a name from the ID instead of hiding real data.
            string[] words = itemId.Replace('-', '_').Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
                words[i] = char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
            return string.Join(" ", words);
        }

        /// <summary>Gets the name of a workpiece quality.</summary>
        /// <param name="quality">0 none, 1 needs rework, 2 fine, 3 masterwork.</param>
        /// <returns>The display name.</returns>
        public static string Quality(int quality)
        {
            switch (quality)
            {
                case 3: return "MASTERWORK";
                case 2: return "FINE WORK";
                case 1: return "NEEDS REWORK";
                default: return "—";
            }
        }

        /// <summary>Formats a creation time.</summary>
        /// <param name="utcTicks">UTC ticks.</param>
        /// <returns>A local date such as "1 Dec 2026", or a dash for invalid values.</returns>
        public static string Date(long utcTicks)
        {
            if (utcTicks <= 0 || utcTicks > DateTime.MaxValue.Ticks)
                return "—";
            return new DateTime(utcTicks, DateTimeKind.Utc).ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
        }

        /// <summary>Formats a whole number with thousands separators.</summary>
        /// <param name="value">The number.</param>
        /// <returns>The text.</returns>
        public static string Number(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        /// <summary>Gets the roll chance of every tier in a catalog, as a one-line summary.</summary>
        /// <param name="catalog">The catalog.</param>
        /// <returns>Rich text such as "COMMON 46% · UNCOMMON 26% · ...".</returns>
        public static string Odds(FurnaceRaceCatalog catalog)
        {
            if (catalog == null)
                return string.Empty;

            float total = 0f;
            float[] perTier = new float[6];
            foreach (FurnaceRaceAsset race in catalog.Races)
            {
                if (race == null)
                    continue;
                total += race.RollWeight;
                int tier = Mathf.Clamp((int)race.Rarity, 0, 5);
                perTier[tier] += race.RollWeight;
            }

            if (total <= 0f)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            for (int tier = 0; tier < perTier.Length; tier++)
            {
                FurnaceRarityStyle style = catalog.StyleFor((FurnaceRarityTier)tier);
                if (builder.Length > 0)
                    builder.Append("   ");
                float chance = perTier[tier] / total * 100f;
                builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(style.Color)).Append('>').Append(style.Label).Append("</color> ")
                    .Append(chance.ToString(chance < 1f ? "0.0" : "0.#", CultureInfo.InvariantCulture)).Append('%');
            }

            return builder.ToString();
        }

        private static string SystemNote(FurnaceRaceStat stat)
        {
            switch (stat)
            {
                case FurnaceRaceStat.OreDiscovery: return "CHANCE OF A BONUS DRAW PER ROCK";
                case FurnaceRaceStat.RareOreChance: return "RARE MATERIALS DROP MORE OFTEN";
                case FurnaceRaceStat.MiningPower: return "CHANGES STRIKES NEEDED PER ROCK";
                case FurnaceRaceStat.MaterialYield: return "MORE OF EACH MINED MATERIAL";
                case FurnaceRaceStat.WeaponQuality: return "APPLIED TO CRAFTED WEAPON QUALITY";
                case FurnaceRaceStat.WeaponSellValue: return "APPLIED WHEN SELLING WEAPONS";
                default: return "ADDED TO FORGE COINS FROM SHIFTS";
            }
        }
    }
}
