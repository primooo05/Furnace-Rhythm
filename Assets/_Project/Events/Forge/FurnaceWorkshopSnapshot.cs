using System;

namespace FurnaceRhythm.Events
{
    /// <summary>Which workshop page is showing.</summary>
    public enum FurnaceWorkshopPage
    {
        /// <summary>The workshop is closed.</summary>
        Closed = 0,
        /// <summary>Breaking rocks.</summary>
        Mine = 1,
        /// <summary>Choosing a weapon recipe.</summary>
        Recipes = 2,
        /// <summary>The result of a finished craft.</summary>
        CraftResult = 3,
        /// <summary>Owned weapons: inspect, equip, unequip, sell.</summary>
        Armory = 4,
        /// <summary>The shop: rocks, materials, hammer skins and character slots.</summary>
        Shop = 5,
    }

    /// <summary>Commands from the workshop view.</summary>
    public enum FurnaceWorkshopCommand
    {
        /// <summary>Close the workshop.</summary>
        Close = 0,
        /// <summary>Select the rock at the argument's index.</summary>
        SelectRock = 1,
        /// <summary>Strike the selected rock.</summary>
        Strike = 2,
        /// <summary>Put away the revealed materials.</summary>
        CollectDrops = 3,
        /// <summary>Select the recipe at the argument's index.</summary>
        SelectRecipe = 4,
        /// <summary>Ask to craft the selected recipe (first press) or confirm it (second press).</summary>
        Craft = 5,
        /// <summary>Withdraw the craft confirmation.</summary>
        CancelConfirm = 6,
        /// <summary>Acknowledge the craft result.</summary>
        AcknowledgeResult = 7,
        /// <summary>Switch to the rocks page.</summary>
        ShowMine = 8,
        /// <summary>Switch to the recipes page.</summary>
        ShowRecipes = 9,
        /// <summary>Switch to the weapons page.</summary>
        ShowArmory = 10,
        /// <summary>Select the weapon at the argument's index on the current page.</summary>
        SelectWeapon = 11,
        /// <summary>Show the previous page of weapons.</summary>
        PreviousPage = 12,
        /// <summary>Show the next page of weapons.</summary>
        NextPage = 13,
        /// <summary>Switch to the next sort order.</summary>
        CycleSort = 14,
        /// <summary>Equip the selected weapon, or unequip it when it is equipped.</summary>
        ToggleEquip = 15,
        /// <summary>Ask to sell the selected weapon (first press) or confirm it (second press).</summary>
        Sell = 16,
        /// <summary>Withdraw the sale confirmation.</summary>
        CancelSell = 17,
        /// <summary>Switch to the shop.</summary>
        ShowShop = 18,
        /// <summary>Show the shop category at the argument's index (0 rocks, 1 materials, 2 hammers, 3 slots).</summary>
        ShopCategory = 19,
        /// <summary>Select the offer at the argument's index on the current shop page.</summary>
        SelectOffer = 20,
        /// <summary>Ask to buy the selected offer (first press) or confirm it (second press).</summary>
        Buy = 21,
        /// <summary>Withdraw the purchase confirmation.</summary>
        CancelBuy = 22,
        /// <summary>Equip the selected hammer, which must be owned.</summary>
        EquipHammer = 23,
    }

    /// <summary>One shop offer as shown.</summary>
    [Serializable]
    public sealed class FurnaceWorkshopOfferView
    {
        /// <summary>Offer ID.</summary>
        public string Id = string.Empty;
        /// <summary>Name.</summary>
        public string Name = string.Empty;
        /// <summary>What it is and does, one or two lines.</summary>
        public string Description = string.Empty;
        /// <summary>Price in Forge Coins.</summary>
        public long Price;
        /// <summary>0 available, 1 cannot afford, 2 rank too low, 3 owned, 4 unlocked.</summary>
        public int State;
        /// <summary>Forge rank needed.</summary>
        public int RequiredRank;
        /// <summary>How many the character holds (rocks and materials).</summary>
        public long Held;
        /// <summary>Whether this is the equipped hammer.</summary>
        public bool Equipped;
        /// <summary>Rarity index 0–5, or -1 when it has none.</summary>
        public int Rarity = -1;
        /// <summary>Display color, #RRGGBB.</summary>
        public string Tint = "#C6C8B5";
        /// <summary>Second display color, #RRGGBB (a hammer's head).</summary>
        public string SecondTint = "#C6C8B5";
    }

    /// <summary>One weapon in the weapons list.</summary>
    [Serializable]
    public sealed class FurnaceWorkshopArmoryEntry
    {
        /// <summary>Weapon ID.</summary>
        public string Id = string.Empty;
        /// <summary>Name.</summary>
        public string Name = string.Empty;
        /// <summary>Rarity index 0–5.</summary>
        public int Rarity;
        /// <summary>Quality 0–100.</summary>
        public int Quality;
        /// <summary>Whether it is equipped.</summary>
        public bool Equipped;
    }

    /// <summary>One rock as shown.</summary>
    [Serializable]
    public sealed class FurnaceWorkshopRockView
    {
        /// <summary>Rock ID.</summary>
        public string Id = string.Empty;
        /// <summary>Name.</summary>
        public string Name = string.Empty;
        /// <summary>Display color, #RRGGBB.</summary>
        public string Tint = "#C6C8B5";
        /// <summary>Number owned.</summary>
        public long Owned;
        /// <summary>Strikes needed to break it.</summary>
        public int HitsToBreak;
        /// <summary>Drop odds, one line per material.</summary>
        public string Odds = string.Empty;
    }

    /// <summary>A material and a count as shown.</summary>
    [Serializable]
    public sealed class FurnaceWorkshopItemView
    {
        /// <summary>Item ID.</summary>
        public string Id = string.Empty;
        /// <summary>Name.</summary>
        public string Name = string.Empty;
        /// <summary>Rarity index 0–5.</summary>
        public int Rarity;
        /// <summary>Display color, #RRGGBB.</summary>
        public string Tint = "#C6C8B5";
        /// <summary>Count (owned, gained or needed).</summary>
        public long Count;
        /// <summary>For a recipe requirement: how many are owned.</summary>
        public long Have;
    }

    /// <summary>A weapon recipe as shown.</summary>
    [Serializable]
    public sealed class FurnaceWorkshopRecipeView
    {
        /// <summary>Recipe ID.</summary>
        public string Id = string.Empty;
        /// <summary>Weapon name.</summary>
        public string Name = string.Empty;
        /// <summary>Weapon type.</summary>
        public string WeaponType = string.Empty;
        /// <summary>Requirements with owned counts.</summary>
        public FurnaceWorkshopItemView[] Requirements = Array.Empty<FurnaceWorkshopItemView>();
        /// <summary>Whether it can be crafted now.</summary>
        public bool CanCraft;
        /// <summary>Why it cannot be crafted, or empty.</summary>
        public string Blocked = string.Empty;
        /// <summary>Properties before quality: damage, durability, weight.</summary>
        public string Preview = string.Empty;
        /// <summary>Highest rarity the materials allow, 0–5.</summary>
        public int RarityCap;
    }

    /// <summary>A crafted weapon as shown.</summary>
    [Serializable]
    public sealed class FurnaceWorkshopWeaponView
    {
        /// <summary>Weapon name.</summary>
        public string Name = string.Empty;
        /// <summary>Weapon type.</summary>
        public string WeaponType = string.Empty;
        /// <summary>Rarity index 0–5.</summary>
        public int Rarity;
        /// <summary>Quality 0–100.</summary>
        public int Quality;
        /// <summary>Damage.</summary>
        public int Damage;
        /// <summary>Durability.</summary>
        public int Durability;
        /// <summary>Weight.</summary>
        public int Weight;
        /// <summary>Element, or empty.</summary>
        public string Element = string.Empty;
        /// <summary>Display color, #RRGGBB.</summary>
        public string Tint = "#C6C8B5";
        /// <summary>Materials it was made from, as text.</summary>
        public string Materials = string.Empty;
        /// <summary>Weapon ID.</summary>
        public string Id = string.Empty;
        /// <summary>Whether it is equipped.</summary>
        public bool Equipped;
        /// <summary>What it sells for, in Forge Coins.</summary>
        public long SellPrice;
        /// <summary>When it was crafted, as text.</summary>
        public string Crafted = string.Empty;
    }

    /// <summary>Everything the workshop view draws. One instance is reused; views read it and never change it.</summary>
    public sealed class FurnaceWorkshopSnapshot
    {
        /// <summary>The page showing.</summary>
        public FurnaceWorkshopPage Page;
        /// <summary>Whether there is an active character.</summary>
        public bool HasCharacter;
        /// <summary>Rocks in catalog order.</summary>
        public FurnaceWorkshopRockView[] Rocks = Array.Empty<FurnaceWorkshopRockView>();
        /// <summary>Selected rock index.</summary>
        public int SelectedRock;
        /// <summary>Strikes landed on the selected rock.</summary>
        public int Strikes;
        /// <summary>Increases with every strike, so views can animate each one.</summary>
        public int StrikeSerial;
        /// <summary>Materials revealed by the last broken rock; empty when none is waiting.</summary>
        public FurnaceWorkshopItemView[] Revealed = Array.Empty<FurnaceWorkshopItemView>();
        /// <summary>Owned materials in catalog order.</summary>
        public FurnaceWorkshopItemView[] Materials = Array.Empty<FurnaceWorkshopItemView>();
        /// <summary>Weapon recipes.</summary>
        public FurnaceWorkshopRecipeView[] Recipes = Array.Empty<FurnaceWorkshopRecipeView>();
        /// <summary>Selected recipe index.</summary>
        public int SelectedRecipe;
        /// <summary>Whether the craft is waiting for confirmation.</summary>
        public bool Confirming;
        /// <summary>Weapons owned.</summary>
        public int WeaponCount;
        /// <summary>A short status line.</summary>
        public string Message = string.Empty;
        /// <summary>Name of the weapon being crafted in the current run, or empty.</summary>
        public string CraftingName = string.Empty;
        /// <summary>The finished craft's weapon, or null when the craft failed.</summary>
        public FurnaceWorkshopWeaponView Weapon;
        /// <summary>Result headline, such as "WEAPON FORGED".</summary>
        public string ResultTitle = string.Empty;
        /// <summary>Result detail, such as the refund or the run reward.</summary>
        public string ResultDetail = string.Empty;
        /// <summary>Forge Coins owned.</summary>
        public long ForgeCoins;
        /// <summary>Most weapons a character can keep.</summary>
        public int WeaponCapacity;
        /// <summary>The weapons on the current page.</summary>
        public FurnaceWorkshopArmoryEntry[] ArmoryEntries = Array.Empty<FurnaceWorkshopArmoryEntry>();
        /// <summary>Current page, from 0.</summary>
        public int ArmoryPage;
        /// <summary>Number of pages, at least 1.</summary>
        public int ArmoryPageCount = 1;
        /// <summary>Sort order name.</summary>
        public string ArmorySort = string.Empty;
        /// <summary>Selected index on the page, or -1.</summary>
        public int SelectedWeapon = -1;
        /// <summary>The selected weapon in detail, or null.</summary>
        public FurnaceWorkshopWeaponView Inspected;
        /// <summary>Whether a sale is waiting for confirmation.</summary>
        public bool SellConfirming;
        /// <summary>Shop category index (0 rocks, 1 materials, 2 hammers, 3 slots).</summary>
        public int ShopCategory;
        /// <summary>Offers on the current shop page.</summary>
        public FurnaceWorkshopOfferView[] ShopOffers = Array.Empty<FurnaceWorkshopOfferView>();
        /// <summary>Selected offer index on the page, or -1.</summary>
        public int SelectedOffer = -1;
        /// <summary>Current shop page, from 0.</summary>
        public int ShopPage;
        /// <summary>Number of shop pages in the category, at least 1.</summary>
        public int ShopPageCount = 1;
        /// <summary>Whether a purchase is waiting for confirmation.</summary>
        public bool BuyConfirming;
        /// <summary>The character's forge rank.</summary>
        public int Rank = 1;
    }

    /// <summary>Connects the workshop controller with its view. Listeners unsubscribe in OnDisable.</summary>
    public static class FurnaceWorkshopEventBus
    {
        /// <summary>Raised after every workshop update.</summary>
        public static event Action<FurnaceWorkshopSnapshot> SnapshotChanged;
        /// <summary>Raised by the view to ask the controller to act, with an argument such as an index.</summary>
        public static event Action<FurnaceWorkshopCommand, int> CommandRequested;

        /// <summary>Publishes a snapshot.</summary>
        /// <param name="snapshot">The snapshot.</param>
        public static void Publish(FurnaceWorkshopSnapshot snapshot)
        {
            if (snapshot != null)
                SnapshotChanged?.Invoke(snapshot);
        }

        /// <summary>Requests a command.</summary>
        /// <param name="command">The command.</param>
        /// <param name="argument">Its argument, or 0.</param>
        public static void Request(FurnaceWorkshopCommand command, int argument = 0)
        {
            CommandRequested?.Invoke(command, argument);
        }
    }
}
