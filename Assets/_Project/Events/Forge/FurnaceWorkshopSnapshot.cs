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
