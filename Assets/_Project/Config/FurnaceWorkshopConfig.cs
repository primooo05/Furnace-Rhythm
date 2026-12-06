using System;
using UnityEngine;

namespace FurnaceRhythm.Config
{
    /// <summary>
    /// Data for mining and weapon crafting: materials, rocks and their drop tables, weapon (material) recipes, the craft
    /// quality formula and rarity thresholds, and the crafting rules. Validated when mapped to domain rules; an invalid asset
    /// is reported and the built-in workshop is used.
    /// </summary>
    [CreateAssetMenu(menuName = "Furnace Rhythm/Workshop Config", fileName = "FurnaceWorkshopConfig")]
    public sealed class FurnaceWorkshopConfig : ScriptableObject
    {
        /// <summary>A material.</summary>
        [Serializable]
        public sealed class Material
        {
            [Tooltip("Stable item ID: 1–32 lowercase letters, digits, '_' or '-'. Never rename once players own it.")]
            public string id = "mat_new";
            public string displayName = "New Material";
            [Tooltip("0 Common, 1 Uncommon, 2 Rare, 3 Epic, 4 Legendary, 5 Mythic.")]
            [Range(0, 5)] public int rarity;
            [Tooltip("Value in Forge Coins, for the later economy.")]
            [Min(0)] public int baseValue = 1;
            [Tooltip("What one unit adds to a weapon's damage.")]
            [Min(0)] public int damage;
            [Tooltip("What one unit adds to a weapon's durability.")]
            [Min(0)] public int durability;
            [Tooltip("What one unit adds to a weapon's weight.")]
            [Min(0)] public int weight;
            [Tooltip("Elemental trait the rarest material gives a weapon; empty for none.")]
            public string element = string.Empty;
            [Tooltip("Display color, #RRGGBB.")]
            public string tint = "#C6C8B5";
        }

        /// <summary>One entry of a drop table.</summary>
        [Serializable]
        public sealed class Drop
        {
            public string materialId = "mat_new";
            [Tooltip("Relative chance on each draw.")]
            [Min(0.001f)] public float weight = 1f;
            [Min(1)] public int minQuantity = 1;
            [Min(1)] public int maxQuantity = 1;
        }

        /// <summary>A rock.</summary>
        [Serializable]
        public sealed class Rock
        {
            public string id = "rock_new";
            public string displayName = "New Rock";
            [Tooltip("Shop price in Forge Coins for one rock. 0 means the shop does not sell it.")]
            [Min(0)] public int price;
            [Tooltip("How many times the drop table is drawn when the rock breaks.")]
            [Range(1, 10)] public int rolls = 1;
            [Tooltip("Strikes to break it. Presentation only: it never changes the drops.")]
            [Range(1, 20)] public int hitsToBreak = 3;
            public Drop[] drops = Array.Empty<Drop>();
            public string tint = "#8A5A3C";
        }

        /// <summary>An item ID and a quantity.</summary>
        [Serializable]
        public sealed class Amount
        {
            public string itemId = "mat_new";
            [Min(1)] public int count = 1;
        }

        /// <summary>A weapon (material) recipe. Not a rhythm recipe.</summary>
        [Serializable]
        public sealed class Recipe
        {
            public string id = "rcp_new";
            public string displayName = "New Weapon";
            public string weaponType = "Sword";
            public Amount[] materials = Array.Empty<Amount>();
            [Min(0)] public int baseDamage = 10;
            [Min(0)] public int baseDurability = 20;
            [Min(0)] public int baseWeight = 5;
            [Min(1)] public int requiredRank = 1;
        }

        /// <summary>A hammer skin. Its look is cosmetic; its only gameplay effect is a small Forge Coin bonus.</summary>
        [Serializable]
        public sealed class Hammer
        {
            [Tooltip("Stable item ID. Never rename once players own it. The starter hammer 'hammer_apprentice' must exist and be free.")]
            public string id = "hammer_new";
            public string displayName = "New Hammer";
            [Tooltip("0 Common, 1 Uncommon, 2 Rare, 3 Epic, 4 Legendary, 5 Mythic.")]
            [Range(0, 5)] public int rarity;
            [Tooltip("Shop price in Forge Coins. 0 means it cannot be bought.")]
            [Min(0)] public int price;
            [Tooltip("Forge rank needed to buy it.")]
            [Range(1, 50)] public int requiredRank = 1;
            [Tooltip("Short description of its look, shown in the shop.")]
            public string effect = string.Empty;
            [Tooltip("Strike spark color, #RRGGBB.")]
            public string sparkColor = "#FFCC7A";
            [Tooltip("Hammer head tint, #RRGGBB.")]
            public string headTint = "#526B70";
            [Tooltip("Pitch of its strike sound.")]
            [Range(0.8f, 1.25f)] public float strikePitch = 1f;
            [Tooltip("Extra Forge Coins from forge shifts, in percent (at most 10). Never affects timing, score or quality.")]
            [Range(0, 10)] public int coinBonusPercent;
        }

        /// <summary>A material the shop sells.</summary>
        [Serializable]
        public sealed class MaterialOffer
        {
            public string materialId = "mat_new";
            [Tooltip("Price in Forge Coins for one unit.")]
            [Min(1)] public int price = 10;
        }

        [SerializeField] private Material[] materials = Array.Empty<Material>();
        [SerializeField] private Rock[] rocks = Array.Empty<Rock>();
        [SerializeField] private Recipe[] recipes = Array.Empty<Recipe>();

        [Header("Quality (weights are relative)")]
        [SerializeField, Min(0f)] private float accuracyWeight = 45f;
        [SerializeField, Min(0f)] private float phraseWeight = 25f;
        [SerializeField, Min(0f)] private float comboWeight = 15f;
        [SerializeField, Min(0f)] private float feverWeight = 5f;
        [SerializeField, Min(0f)] private float completionWeight = 10f;
        [Tooltip("Credit for a Good position relative to a Perfect one.")]
        [SerializeField, Range(0f, 1f)] private float goodCredit = 0.6f;
        [Tooltip("Quality points lost if every position were a wrong action; scaled by the share of wrong actions.")]
        [SerializeField, Range(0f, 100f)] private float wrongActionPenalty = 30f;
        [Tooltip("Best combo that earns the full combo share.")]
        [SerializeField, Min(1)] private int comboTarget = 10;
        [Tooltip("Forge Fever activations that earn the full Fever share.")]
        [SerializeField, Min(1)] private int feverTarget = 1;
        [Tooltip("Minimum quality for Common, Uncommon, Rare, Epic, Legendary, Mythic. Ascending; the first must be 0.")]
        [SerializeField] private int[] rarityThresholds = { 0, 35, 55, 70, 85, 95 };
        [Tooltip("How many rarity tiers above its rarest material a weapon can reach.")]
        [SerializeField, Range(0, 5)] private int materialRarityHeadroom = 2;
        [Tooltip("Damage and durability multiplier at quality 0.")]
        [SerializeField, Min(0.01f)] private float minStatScale = 0.6f;
        [Tooltip("Damage and durability multiplier at quality 100.")]
        [SerializeField, Min(0.01f)] private float maxStatScale = 1.4f;

        [Header("Crafting rules")]
        [Tooltip("Rocks or materials every character receives once.")]
        [SerializeField] private Amount[] starterKit = Array.Empty<Amount>();
        [Tooltip("Rocks or materials granted for every completed shift.")]
        [SerializeField] private Amount[] shiftReward = Array.Empty<Amount>();
        [Tooltip("Return the materials when a craft is cancelled or interrupted before its shift ends.")]
        [SerializeField] private bool refundOnCancel = true;
        [Tooltip("Return the materials when a finished craft is below the minimum quality.")]
        [SerializeField] private bool refundOnFailure;
        [Tooltip("Quality a finished craft needs to produce a weapon. 0 means every finished craft makes one.")]
        [SerializeField, Range(0, 100)] private int minimumQuality;

        [Header("Selling (price = material value × rarity multiplier × quality factor)")]
        [Tooltip("Multipliers for Common, Uncommon, Rare, Epic, Legendary, Mythic.")]
        [SerializeField] private float[] sellRarityMultipliers = { 1f, 1.25f, 1.6f, 2.2f, 3f, 4.5f };
        [Tooltip("Quality factor at quality 0.")]
        [SerializeField, Min(0f)] private float sellMinQualityFactor = 0.5f;
        [Tooltip("Quality factor at quality 100.")]
        [SerializeField, Min(0f)] private float sellMaxQualityFactor = 1.5f;
        [Tooltip("No weapon sells for less than this many Forge Coins.")]
        [SerializeField, Min(0)] private int sellMinimumPrice = 1;

        [Header("Forge Coins earned per workpiece")]
        [SerializeField, Min(0)] private int masterworkCoins = 14;
        [SerializeField, Min(0)] private int fineCoins = 9;
        [Tooltip("Coins for a workpiece that needed rework.")]
        [SerializeField, Min(0)] private int reworkCoins = 3;
        [Tooltip("Extra coins for finishing a whole shift.")]
        [SerializeField, Min(0)] private int runBonusCoins = 25;

        [Header("Shop and hammer skins")]
        [Tooltip("Materials the shop sells. Rocks are sold at their own price.")]
        [SerializeField] private MaterialOffer[] materialOffers = Array.Empty<MaterialOffer>();
        [SerializeField] private Hammer[] hammers = Array.Empty<Hammer>();
        [Tooltip("Set once the editor has filled the shop and hammers from the built-in values.")]
        [SerializeField, HideInInspector] private bool economySeeded;

        /// <summary>Gets the coins for a Masterwork workpiece.</summary>
        public int MasterworkCoins => masterworkCoins;
        /// <summary>Gets the coins for a Fine workpiece.</summary>
        public int FineCoins => fineCoins;
        /// <summary>Gets the coins for a reworked workpiece.</summary>
        public int ReworkCoins => reworkCoins;
        /// <summary>Gets the bonus for finishing a shift.</summary>
        public int RunBonusCoins => runBonusCoins;
        /// <summary>Gets the materials for sale.</summary>
        public MaterialOffer[] MaterialOffers => materialOffers;
        /// <summary>Gets the hammer skins.</summary>
        public Hammer[] Hammers => hammers;
        /// <summary>Gets whether the shop and hammers were filled from the built-in values.</summary>
        public bool EconomySeeded => economySeeded;

        /// <summary>Gets the materials.</summary>
        public Material[] Materials => materials;
        /// <summary>Gets the rocks.</summary>
        public Rock[] Rocks => rocks;
        /// <summary>Gets the weapon recipes.</summary>
        public Recipe[] Recipes => recipes;
        /// <summary>Gets the accuracy weight.</summary>
        public float AccuracyWeight => accuracyWeight;
        /// <summary>Gets the phrase success weight.</summary>
        public float PhraseWeight => phraseWeight;
        /// <summary>Gets the combo weight.</summary>
        public float ComboWeight => comboWeight;
        /// <summary>Gets the Fever weight.</summary>
        public float FeverWeight => feverWeight;
        /// <summary>Gets the completion weight.</summary>
        public float CompletionWeight => completionWeight;
        /// <summary>Gets the Good credit.</summary>
        public float GoodCredit => goodCredit;
        /// <summary>Gets the wrong-action penalty.</summary>
        public float WrongActionPenalty => wrongActionPenalty;
        /// <summary>Gets the combo target.</summary>
        public int ComboTarget => comboTarget;
        /// <summary>Gets the Fever target.</summary>
        public int FeverTarget => feverTarget;
        /// <summary>Gets the rarity thresholds.</summary>
        public int[] RarityThresholds => rarityThresholds;
        /// <summary>Gets the material rarity headroom.</summary>
        public int MaterialRarityHeadroom => materialRarityHeadroom;
        /// <summary>Gets the stat multiplier at quality 0.</summary>
        public float MinStatScale => minStatScale;
        /// <summary>Gets the stat multiplier at quality 100.</summary>
        public float MaxStatScale => maxStatScale;
        /// <summary>Gets the starter kit.</summary>
        public Amount[] StarterKit => starterKit;
        /// <summary>Gets the shift reward.</summary>
        public Amount[] ShiftReward => shiftReward;
        /// <summary>Gets whether cancellations refund.</summary>
        public bool RefundOnCancel => refundOnCancel;
        /// <summary>Gets whether failures refund.</summary>
        public bool RefundOnFailure => refundOnFailure;
        /// <summary>Gets the minimum quality.</summary>
        public int MinimumQuality => minimumQuality;
        /// <summary>Gets the sell multipliers by rarity.</summary>
        public float[] SellRarityMultipliers => sellRarityMultipliers;
        /// <summary>Gets the sell quality factor at quality 0.</summary>
        public float SellMinQualityFactor => sellMinQualityFactor;
        /// <summary>Gets the sell quality factor at quality 100.</summary>
        public float SellMaxQualityFactor => sellMaxQualityFactor;
        /// <summary>Gets the lowest sell price.</summary>
        public int SellMinimumPrice => sellMinimumPrice;

        /// <summary>Replaces the shop offers and hammers. Used by the editor to fill them once from the built-in workshop.</summary>
        /// <param name="newMaterialOffers">Materials for sale.</param>
        /// <param name="newHammers">Hammer skins.</param>
        public void SetEconomy(MaterialOffer[] newMaterialOffers, Hammer[] newHammers)
        {
            materialOffers = newMaterialOffers ?? Array.Empty<MaterialOffer>();
            hammers = newHammers ?? Array.Empty<Hammer>();
            economySeeded = true;
        }

        /// <summary>Replaces the catalogs and grants. Used by the editor to seed the asset from the built-in workshop.</summary>
        /// <param name="newMaterials">Materials.</param>
        /// <param name="newRocks">Rocks.</param>
        /// <param name="newRecipes">Recipes.</param>
        /// <param name="newStarterKit">Starter kit.</param>
        /// <param name="newShiftReward">Shift reward.</param>
        public void SetCatalogs(Material[] newMaterials, Rock[] newRocks, Recipe[] newRecipes, Amount[] newStarterKit, Amount[] newShiftReward)
        {
            materials = newMaterials ?? Array.Empty<Material>();
            rocks = newRocks ?? Array.Empty<Rock>();
            recipes = newRecipes ?? Array.Empty<Recipe>();
            starterKit = newStarterKit ?? Array.Empty<Amount>();
            shiftReward = newShiftReward ?? Array.Empty<Amount>();
        }
    }
}
