using System;
using System.Collections.Generic;
using System.Text;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Runs the workshop beside the forge: breaking rocks, choosing a weapon recipe and finishing a craft from the forge
    /// run's rhythm result. Every rule lives in the domain (<see cref="FurnaceMining"/>, <see cref="FurnaceCrafting"/>);
    /// this component only sequences them, saves, and publishes what the view draws.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceWorkshopController : MonoBehaviour
    {
        /// <summary>Weapons shown on one page of the weapons list.</summary>
        public const int ArmoryPageSize = 8;

        /// <summary>Offers shown on one page of a shop category.</summary>
        public const int ShopPageSize = 6;

        [Tooltip("Seconds between retries when saving fails.")]
        [SerializeField, Min(0.5f)] private float saveRetrySeconds = 2f;

        private readonly FurnaceWorkshopSnapshot _snapshot = new FurnaceWorkshopSnapshot();
        private readonly List<FurnaceWorkshopItemView> _revealed = new List<FurnaceWorkshopItemView>();
        private FurnaceWorkshopRules _rules;
        private IFurnaceRandom _random;
        private FurnaceRaceModifiers _modifiers;
        private FurnaceWorkshopPage _page;
        private int _selectedRock;
        private int _strikes;
        private int _strikeSerial;
        private int _selectedRecipe;
        private bool _confirming;
        private string _message = string.Empty;
        private string _craftId;
        private string _craftName = string.Empty;
        private FurnaceWorkshopWeaponView _resultWeapon;
        private string _resultTitle = string.Empty;
        private string _resultDetail = string.Empty;
        private bool _saveDirty;
        private float _nextSaveAt;
        private int _armoryPage;
        private FurnaceWeaponSort _armorySort;
        private int _selectedWeapon = -1;
        private bool _sellConfirming;
        private readonly List<FurnaceWeapon> _armoryList = new List<FurnaceWeapon>();
        private readonly List<FurnaceShopOffer> _shopList = new List<FurnaceShopOffer>();
        private FurnaceShopCategory _shopCategory;
        private int _shopPage;
        private int _selectedOffer;
        private bool _buyConfirming;
        private bool _initialized;

        /// <summary>Raised when a craft has used up its materials and its forge run should start, with the weapon name.</summary>
        public event Action<string> CraftStarted;

        /// <summary>Gets whether a workshop page is showing.</summary>
        public bool IsShowing => _page != FurnaceWorkshopPage.Closed;

        /// <summary>Gets whether the current forge run is crafting a weapon.</summary>
        public bool CraftActive => _craftId != null;

        /// <summary>Supplies the validated workshop rules before the first frame.</summary>
        /// <param name="rules">Workshop rules.</param>
        /// <param name="random">Random source for drops, or null for a time-seeded one.</param>
        public void Initialize(FurnaceWorkshopRules rules, IFurnaceRandom random = null)
        {
            if (_initialized)
                throw new InvalidOperationException("The workshop is already initialized.");
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _random = random ?? new FurnaceSystemRandom(Environment.TickCount);
            _initialized = true;
        }

        /// <summary>
        /// Applies the active smith's race to mining (power, discovery, rare ore, yield), crafting quality and sell prices.
        /// Set by the scene root after <see cref="Initialize"/>.
        /// </summary>
        /// <param name="modifiers">The smith's race modifiers, or null for none.</param>
        public void UseModifiers(FurnaceRaceModifiers modifiers)
        {
            _modifiers = modifiers;
        }

        private static FurnaceCharacter ActiveCharacter
        {
            get
            {
                FurnacePlayerAccount account = FurnacePlayerStore.Account;
                return account != null ? account.ActiveCharacter : null;
            }
        }

        private void OnEnable()
        {
            FurnaceWorkshopEventBus.CommandRequested += OnCommand;
        }

        private void OnDisable()
        {
            FurnaceWorkshopEventBus.CommandRequested -= OnCommand;
            SaveIfDirty();
        }

        private void Start()
        {
            if (!_initialized)
                Initialize(FurnaceDefaultWorkshop.CreateRules());
            FurnaceCharacter character = ActiveCharacter;
            if (character != null)
            {
                // A craft still pending here was interrupted (the game closed or the scene was left mid-run): settle it
                // by the cancellation rule so its materials are never silently lost.
                if (FurnaceCrafting.Cancel(character, _rules))
                {
                    _message = _rules.RefundOnCancel ? "AN UNFINISHED CRAFT WAS CANCELLED · ITS MATERIALS WERE RETURNED" : "AN UNFINISHED CRAFT WAS CANCELLED";
                    _saveDirty = true;
                }

                if (FurnaceCrafting.GrantStarterKit(character, _rules))
                    _saveDirty = true;
                SaveIfDirty();
            }

            Publish();
        }

        private void Update()
        {
            if (_saveDirty && Time.unscaledTime >= _nextSaveAt)
                SaveIfDirty();
            Publish();
        }

        /// <summary>Opens a workshop page.</summary>
        /// <param name="page">Mine or Recipes.</param>
        public void Open(FurnaceWorkshopPage page)
        {
            if (page != FurnaceWorkshopPage.Mine && page != FurnaceWorkshopPage.Recipes && page != FurnaceWorkshopPage.Armory &&
                page != FurnaceWorkshopPage.Shop)
                return;
            _page = page;
            _confirming = false;
            _sellConfirming = false;
            _buyConfirming = false;
            if (page == FurnaceWorkshopPage.Armory || page == FurnaceWorkshopPage.Shop)
                _message = string.Empty;
            _strikes = 0;
            if (string.IsNullOrEmpty(_message) || page == FurnaceWorkshopPage.Recipes)
                _message = string.Empty;
        }

        /// <summary>Steps back: withdraws a confirmation, puts away revealed materials, acknowledges a result, or closes.</summary>
        public void Back()
        {
            if (_confirming)
                _confirming = false;
            else if (_sellConfirming)
                _sellConfirming = false;
            else if (_buyConfirming)
                _buyConfirming = false;
            else if (_revealed.Count > 0)
                _revealed.Clear();
            else if (_page == FurnaceWorkshopPage.CraftResult)
                AcknowledgeResult();
            else
                _page = FurnaceWorkshopPage.Closed;
        }

        /// <summary>A forge action key was pressed while the workshop shows: it strikes the selected rock.</summary>
        public void OnActionPressed()
        {
            if (_page == FurnaceWorkshopPage.Mine)
                Strike();
        }

        /// <summary>Abandons the craft of the current run (the run was replaced or left). Materials follow the cancellation rule.</summary>
        public void AbandonCraft()
        {
            if (_craftId == null)
                return;
            _craftId = null;
            _craftName = string.Empty;
            FurnaceCharacter character = ActiveCharacter;
            if (character != null && FurnaceCrafting.Cancel(character, _rules))
            {
                _message = _rules.RefundOnCancel ? "CRAFT CANCELLED · MATERIALS RETURNED" : "CRAFT CANCELLED";
                _saveDirty = true;
                SaveIfDirty();
            }
        }

        /// <summary>
        /// Settles a finished forge run before the forge saves it: grants the run reward and, when the run was a craft,
        /// creates the weapon from the rhythm result and shows it.
        /// </summary>
        /// <param name="performance">The run's rhythm result.</param>
        public void OnRunFinished(FurnaceRunPerformance performance)
        {
            FurnaceCharacter character = ActiveCharacter;
            if (character == null)
            {
                _craftId = null;
                return;
            }

            IReadOnlyList<FurnaceItemCount> reward = FurnaceCrafting.GrantRunReward(character, _rules);
            string rewardText = reward.Count == 0 ? string.Empty : "SHIFT REWARD  " + Describe(reward);
            _saveDirty = true;
            if (_craftId == null)
            {
                _message = rewardText;
                return;
            }

            FurnaceCraftResult result = FurnaceCrafting.Complete(character, _rules, _craftId, performance, DateTime.UtcNow.Ticks, _modifiers);
            _craftId = null;
            _resultWeapon = result.Weapon != null ? ToView(result.Weapon) : null;
            switch (result.Status)
            {
                case FurnaceCraftStatus.Created:
                case FurnaceCraftStatus.AlreadyCreated:
                    _resultTitle = "WEAPON FORGED";
                    _resultDetail = rewardText;
                    break;
                case FurnaceCraftStatus.Failed:
                    _resultTitle = "THE BLADE CRACKED";
                    _resultDetail = "QUALITY " + result.Quality + " IS BELOW " + _rules.MinimumQuality + " · " +
                                    (result.Refunded ? "MATERIALS RETURNED" : "MATERIALS LOST") + (rewardText.Length > 0 ? "\n" + rewardText : string.Empty);
                    break;
                case FurnaceCraftStatus.CollectionFull:
                    _resultTitle = "WEAPON RACK FULL";
                    _resultDetail = "THE CRAFT IS KEPT; IT WILL BE SETTLED NEXT TIME THE FORGE OPENS";
                    break;
                default:
                    _resultTitle = "NO CRAFT TO FINISH";
                    _resultDetail = rewardText;
                    break;
            }

            _page = FurnaceWorkshopPage.CraftResult;
        }

        // ---------------------------------------------------------------- Commands

        private void OnCommand(FurnaceWorkshopCommand command, int argument)
        {
            switch (command)
            {
                case FurnaceWorkshopCommand.Close:
                    if (_page != FurnaceWorkshopPage.CraftResult)
                    {
                        _confirming = false;
                        _sellConfirming = false;
                        _buyConfirming = false;
                        _revealed.Clear();
                        _page = FurnaceWorkshopPage.Closed;
                    }

                    break;
                case FurnaceWorkshopCommand.ShowMine:
                case FurnaceWorkshopCommand.ShowRecipes:
                case FurnaceWorkshopCommand.ShowArmory:
                case FurnaceWorkshopCommand.ShowShop:
                    if (IsShowing && _page != FurnaceWorkshopPage.CraftResult)
                        Open(command == FurnaceWorkshopCommand.ShowMine ? FurnaceWorkshopPage.Mine
                            : command == FurnaceWorkshopCommand.ShowRecipes ? FurnaceWorkshopPage.Recipes
                            : command == FurnaceWorkshopCommand.ShowArmory ? FurnaceWorkshopPage.Armory
                            : FurnaceWorkshopPage.Shop);
                    break;
                case FurnaceWorkshopCommand.ShopCategory:
                    if (_page == FurnaceWorkshopPage.Shop && argument >= 0 && argument <= (int)FurnaceShopCategory.Slots &&
                        argument != (int)_shopCategory)
                    {
                        _shopCategory = (FurnaceShopCategory)argument;
                        _shopPage = 0;
                        _selectedOffer = 0;
                        _buyConfirming = false;
                        _message = string.Empty;
                    }

                    break;
                case FurnaceWorkshopCommand.SelectOffer:
                    if (_page == FurnaceWorkshopPage.Shop && argument >= 0 && argument < ShopPageSize && argument != _selectedOffer)
                    {
                        _selectedOffer = argument;
                        _buyConfirming = false;
                        _message = string.Empty;
                    }

                    break;
                case FurnaceWorkshopCommand.Buy:
                    BuySelected();
                    break;
                case FurnaceWorkshopCommand.CancelBuy:
                    _buyConfirming = false;
                    break;
                case FurnaceWorkshopCommand.EquipHammer:
                    EquipSelectedHammer();
                    break;
                case FurnaceWorkshopCommand.SelectWeapon:
                    if (_page == FurnaceWorkshopPage.Armory && argument >= 0 && argument < ArmoryPageSize && argument != _selectedWeapon)
                    {
                        _selectedWeapon = argument;
                        _sellConfirming = false;
                        _message = string.Empty;
                    }

                    break;
                case FurnaceWorkshopCommand.PreviousPage:
                case FurnaceWorkshopCommand.NextPage:
                    if (_page == FurnaceWorkshopPage.Armory)
                    {
                        _armoryPage += command == FurnaceWorkshopCommand.NextPage ? 1 : -1;
                        _selectedWeapon = 0;
                        _sellConfirming = false;
                    }
                    else if (_page == FurnaceWorkshopPage.Shop)
                    {
                        _shopPage += command == FurnaceWorkshopCommand.NextPage ? 1 : -1;
                        _selectedOffer = 0;
                        _buyConfirming = false;
                    }

                    break;
                case FurnaceWorkshopCommand.CycleSort:
                    if (_page == FurnaceWorkshopPage.Armory)
                    {
                        _armorySort = (FurnaceWeaponSort)(((int)_armorySort + 1) % 4);
                        _armoryPage = 0;
                        _selectedWeapon = 0;
                        _sellConfirming = false;
                    }

                    break;
                case FurnaceWorkshopCommand.ToggleEquip:
                    ToggleEquip();
                    break;
                case FurnaceWorkshopCommand.Sell:
                    SellSelected();
                    break;
                case FurnaceWorkshopCommand.CancelSell:
                    _sellConfirming = false;
                    break;
                case FurnaceWorkshopCommand.SelectRock:
                    if (_page == FurnaceWorkshopPage.Mine && _revealed.Count == 0 && argument >= 0 && argument < _rules.Rocks.Rocks.Count &&
                        argument != _selectedRock)
                    {
                        _selectedRock = argument;
                        _strikes = 0;
                    }

                    break;
                case FurnaceWorkshopCommand.Strike:
                    Strike();
                    break;
                case FurnaceWorkshopCommand.CollectDrops:
                    _revealed.Clear();
                    break;
                case FurnaceWorkshopCommand.SelectRecipe:
                    if (_page == FurnaceWorkshopPage.Recipes && argument >= 0 && argument < _rules.Recipes.Count)
                    {
                        _selectedRecipe = argument;
                        _confirming = false;
                        _message = string.Empty;
                    }

                    break;
                case FurnaceWorkshopCommand.Craft:
                    Craft();
                    break;
                case FurnaceWorkshopCommand.CancelConfirm:
                    _confirming = false;
                    break;
                case FurnaceWorkshopCommand.AcknowledgeResult:
                    AcknowledgeResult();
                    break;
            }
        }

        private void Strike()
        {
            if (_page != FurnaceWorkshopPage.Mine)
                return;
            if (_revealed.Count > 0)
            {
                // A strike while materials are on show puts them away, so the next rock can be started from the keys alone.
                _revealed.Clear();
                return;
            }

            FurnaceCharacter character = ActiveCharacter;
            FurnaceRockDefinition rock = _rules.Rocks.Rocks[_selectedRock];
            if (character == null)
            {
                _message = "CHOOSE A SMITH FROM THE MAIN MENU TO MINE";
                return;
            }

            if (character.Inventory.CountOf(rock.Id) < 1)
            {
                _message = "NO " + rock.DisplayName.ToUpperInvariant() + " LEFT · FINISH A SHIFT TO EARN MORE";
                return;
            }

            _strikes++;
            _strikeSerial++;
            _message = string.Empty;
            if (_strikes < FurnaceMining.HitsFor(rock, _modifiers))
                return;

            _strikes = 0;
            FurnaceMiningResult result = FurnaceMining.Mine(character.Inventory, _rules.Rocks, rock.Id, _random, _modifiers);
            if (result.Status != FurnaceMiningStatus.Mined)
            {
                _message = result.Status == FurnaceMiningStatus.InventoryFull ? "THE STOREROOM IS FULL" : "THE ROCK WOULD NOT BREAK";
                return;
            }

            foreach (FurnaceItemCount drop in result.Drops)
            {
                FurnaceWorkshopItemView view = ItemView(drop.ItemId, drop.Count);
                _revealed.Add(view);
            }

            _saveDirty = true;
            SaveIfDirty();
        }

        private void Craft()
        {
            if (_page != FurnaceWorkshopPage.Recipes)
                return;
            FurnaceCharacter character = ActiveCharacter;
            FurnaceWeaponRecipe recipe = _rules.Recipes[_selectedRecipe];
            if (character == null)
            {
                _message = "CHOOSE A SMITH FROM THE MAIN MENU TO CRAFT";
                return;
            }

            FurnaceCraftCheck check = FurnaceCrafting.Check(character, _rules, recipe.Id);
            if (check != FurnaceCraftCheck.Ready)
            {
                _confirming = false;
                _message = Blocked(check, recipe);
                return;
            }

            if (!_confirming)
            {
                _confirming = true;
                return;
            }

            string craftId = Guid.NewGuid().ToString("N");
            if (FurnaceCrafting.Begin(character, _rules, recipe.Id, craftId, DateTime.UtcNow.Ticks) != FurnaceCraftCheck.Ready)
                return;
            _confirming = false;
            _craftId = craftId;
            _craftName = recipe.DisplayName;
            _message = string.Empty;
            _page = FurnaceWorkshopPage.Closed;
            _saveDirty = true;
            SaveIfDirty();
            CraftStarted?.Invoke(recipe.DisplayName);
        }

        private FurnaceWeapon SelectedWeapon()
        {
            int index = _armoryPage * ArmoryPageSize + _selectedWeapon;
            return _selectedWeapon >= 0 && index >= 0 && index < _armoryList.Count ? _armoryList[index] : null;
        }

        private void RefreshArmoryList(FurnaceCharacter character)
        {
            _armoryList.Clear();
            if (character != null)
                _armoryList.AddRange(FurnaceArmory.Sorted(character.Weapons, _armorySort));
            int pages = Math.Max(1, (_armoryList.Count + ArmoryPageSize - 1) / ArmoryPageSize);
            _armoryPage = Math.Max(0, Math.Min(pages - 1, _armoryPage));
            int onPage = Math.Min(ArmoryPageSize, _armoryList.Count - _armoryPage * ArmoryPageSize);
            if (onPage <= 0)
                _selectedWeapon = -1;
            else if (_selectedWeapon < 0 || _selectedWeapon >= onPage)
                _selectedWeapon = Math.Max(0, Math.Min(onPage - 1, _selectedWeapon));
        }

        private void ToggleEquip()
        {
            FurnaceCharacter character = ActiveCharacter;
            if (_page != FurnaceWorkshopPage.Armory || character == null)
                return;
            RefreshArmoryList(character);
            FurnaceWeapon weapon = SelectedWeapon();
            if (weapon == null)
                return;
            _sellConfirming = false;
            bool changed = FurnaceArmory.IsEquipped(character, weapon.Id) ? FurnaceArmory.Unequip(character) : FurnaceArmory.Equip(character, weapon.Id);
            if (!changed)
                return;
            _message = FurnaceArmory.IsEquipped(character, weapon.Id) ? weapon.DisplayName.ToUpperInvariant() + " EQUIPPED" : "UNEQUIPPED";
            _saveDirty = true;
            SaveIfDirty();
        }

        private void SellSelected()
        {
            FurnaceCharacter character = ActiveCharacter;
            if (_page != FurnaceWorkshopPage.Armory || character == null)
                return;
            RefreshArmoryList(character);
            FurnaceWeapon weapon = SelectedWeapon();
            if (weapon == null)
                return;
            if (!_sellConfirming)
            {
                // Every sale is confirmed; an equipped weapon's confirmation says it will be unequipped.
                _sellConfirming = true;
                _message = string.Empty;
                return;
            }

            _sellConfirming = false;
            string name = weapon.DisplayName.ToUpperInvariant();
            FurnaceSellStatus status = FurnaceArmory.Sell(character, weapon.Id, _rules.Sell, _rules.Materials, true, _modifiers, out long price);
            switch (status)
            {
                case FurnaceSellStatus.Sold:
                    _message = "SOLD " + name + " FOR " + price.ToString("N0") + " FORGE COINS";
                    _saveDirty = true;
                    SaveIfDirty();
                    break;
                case FurnaceSellStatus.WalletFull:
                    _message = "YOUR COIN PURSE IS FULL";
                    break;
                default:
                    _message = "THAT WEAPON IS NO LONGER IN YOUR RACK";
                    break;
            }
        }

        private void FillArmory(FurnaceWorkshopSnapshot s, FurnaceCharacter character)
        {
            RefreshArmoryList(character);
            int start = _armoryPage * ArmoryPageSize;
            int count = Math.Max(0, Math.Min(ArmoryPageSize, _armoryList.Count - start));
            if (s.ArmoryEntries.Length != count)
                s.ArmoryEntries = new FurnaceWorkshopArmoryEntry[count];
            for (int index = 0; index < count; index++)
            {
                FurnaceWeapon weapon = _armoryList[start + index];
                FurnaceWorkshopArmoryEntry entry = s.ArmoryEntries[index] ?? (s.ArmoryEntries[index] = new FurnaceWorkshopArmoryEntry());
                entry.Id = weapon.Id;
                entry.Name = weapon.DisplayName;
                entry.Rarity = (int)weapon.Rarity;
                entry.Quality = weapon.Quality;
                entry.Equipped = FurnaceArmory.IsEquipped(character, weapon.Id);
            }

            s.ArmoryPage = _armoryPage;
            s.ArmoryPageCount = Math.Max(1, (_armoryList.Count + ArmoryPageSize - 1) / ArmoryPageSize);
            s.ArmorySort = _armorySort.ToString().ToUpperInvariant();
            s.SelectedWeapon = _selectedWeapon;
            FurnaceWeapon selected = SelectedWeapon();
            if (selected == null)
                s.Inspected = null;
            else if (s.Inspected == null || s.Inspected.Id != selected.Id || s.Inspected.Equipped != FurnaceArmory.IsEquipped(character, selected.Id))
                s.Inspected = ToView(selected);
            s.SellConfirming = _sellConfirming;
        }

        // ---------------------------------------------------------------- Shop

        private void RefreshShopList(FurnaceCharacter character)
        {
            _shopList.Clear();
            if (character != null)
            {
                foreach (FurnaceShopOffer offer in FurnaceShop.Offers(FurnacePlayerStore.Account, character, _rules))
                {
                    if (offer.Category == _shopCategory)
                        _shopList.Add(offer);
                }
            }

            int pages = Math.Max(1, (_shopList.Count + ShopPageSize - 1) / ShopPageSize);
            _shopPage = Math.Max(0, Math.Min(pages - 1, _shopPage));
            int onPage = Math.Min(ShopPageSize, _shopList.Count - _shopPage * ShopPageSize);
            _selectedOffer = onPage <= 0 ? -1 : Math.Max(0, Math.Min(onPage - 1, _selectedOffer));
        }

        private FurnaceShopOffer SelectedOffer()
        {
            int index = _shopPage * ShopPageSize + _selectedOffer;
            return _selectedOffer >= 0 && index >= 0 && index < _shopList.Count ? _shopList[index] : null;
        }

        private void BuySelected()
        {
            FurnaceCharacter character = ActiveCharacter;
            if (_page != FurnaceWorkshopPage.Shop || character == null)
                return;
            RefreshShopList(character);
            FurnaceShopOffer offer = SelectedOffer();
            if (offer == null)
                return;
            if (offer.State != FurnaceOfferState.Available)
            {
                _buyConfirming = false;
                _message = Refusal(offer.State, offer.RequiredRank);
                return;
            }

            if (!_buyConfirming)
            {
                // Every purchase is confirmed: the first press shows the price, the second spends it.
                _buyConfirming = true;
                _message = string.Empty;
                return;
            }

            _buyConfirming = false;
            FurnacePurchaseStatus status = FurnaceShop.Buy(FurnacePlayerStore.Account, character, _rules, offer.Id, out FurnaceShopOffer bought);
            switch (status)
            {
                case FurnacePurchaseStatus.Bought:
                    _message = "BOUGHT " + bought.Name.ToUpperInvariant() + " FOR " + bought.Price.ToString("N0") + " FORGE COINS" +
                               (bought.Category == FurnaceShopCategory.Slots ? " · AWAKEN A NEW SMITH FROM THE PROFILE" : string.Empty);
                    _saveDirty = true;
                    SaveIfDirty();
                    break;
                case FurnacePurchaseStatus.CannotAfford:
                    _message = Refusal(FurnaceOfferState.CannotAfford, 0);
                    break;
                case FurnacePurchaseStatus.RankTooLow:
                    _message = Refusal(FurnaceOfferState.RankTooLow, offer.RequiredRank);
                    break;
                case FurnacePurchaseStatus.AlreadyOwned:
                    _message = "YOU ALREADY HAVE THAT";
                    break;
                case FurnacePurchaseStatus.InventoryFull:
                    _message = "NO ROOM FOR MORE OF THAT";
                    break;
                default:
                    _message = "THAT IS NO LONGER FOR SALE";
                    break;
            }
        }

        private static string Refusal(FurnaceOfferState state, int rank)
        {
            switch (state)
            {
                case FurnaceOfferState.CannotAfford: return "NOT ENOUGH FORGE COINS";
                case FurnaceOfferState.RankTooLow: return "REACH FORGE RANK " + rank + " TO BUY THIS";
                case FurnaceOfferState.Owned: return "YOU ALREADY OWN THIS HAMMER";
                case FurnaceOfferState.Unlocked: return "THIS SLOT IS ALREADY UNLOCKED";
                default: return string.Empty;
            }
        }

        private void EquipSelectedHammer()
        {
            FurnaceCharacter character = ActiveCharacter;
            if (_page != FurnaceWorkshopPage.Shop || _shopCategory != FurnaceShopCategory.Hammers || character == null)
                return;
            RefreshShopList(character);
            FurnaceShopOffer offer = SelectedOffer();
            if (offer == null || character.EquippedHammerId == offer.ItemId)
                return;
            _buyConfirming = false;
            if (!FurnaceShop.EquipHammer(character, _rules.Economy.Hammers, offer.ItemId))
            {
                _message = "BUY THIS HAMMER FIRST";
                return;
            }

            _message = offer.Name.ToUpperInvariant() + " EQUIPPED";
            _saveDirty = true;
            SaveIfDirty();
        }

        private void FillShop(FurnaceWorkshopSnapshot s, FurnaceCharacter character)
        {
            RefreshShopList(character);
            int start = _shopPage * ShopPageSize;
            int count = Math.Max(0, Math.Min(ShopPageSize, _shopList.Count - start));
            if (s.ShopOffers.Length != count)
                s.ShopOffers = new FurnaceWorkshopOfferView[count];
            for (int index = 0; index < count; index++)
            {
                FurnaceShopOffer offer = _shopList[start + index];
                FurnaceWorkshopOfferView view = s.ShopOffers[index] ?? (s.ShopOffers[index] = new FurnaceWorkshopOfferView());
                FillOffer(view, offer, character);
            }

            s.ShopCategory = (int)_shopCategory;
            s.ShopPage = _shopPage;
            s.ShopPageCount = Math.Max(1, (_shopList.Count + ShopPageSize - 1) / ShopPageSize);
            s.SelectedOffer = _selectedOffer;
            s.BuyConfirming = _buyConfirming;
            s.Rank = character != null ? character.Progression.Rank : 1;
        }

        private void FillOffer(FurnaceWorkshopOfferView view, FurnaceShopOffer offer, FurnaceCharacter character)
        {
            view.Id = offer.Id;
            view.Name = offer.Name;
            view.Price = offer.Price;
            view.State = (int)offer.State;
            view.RequiredRank = offer.RequiredRank;
            view.Held = 0;
            view.Equipped = false;
            view.Rarity = -1;
            view.SecondTint = FurnaceTint.Default;
            switch (offer.Category)
            {
                case FurnaceShopCategory.Rocks:
                    _rules.Rocks.TryGet(offer.ItemId, out FurnaceRockDefinition rock);
                    view.Held = character.Inventory.CountOf(offer.ItemId);
                    view.Tint = rock != null ? rock.Tint : FurnaceTint.Default;
                    view.Description = rock == null ? string.Empty
                        : "BREAK IT IN THE MINE FOR " + rock.Rolls + " DRAWS\nCAN DROP " + DropNames(rock).ToUpperInvariant();
                    break;
                case FurnaceShopCategory.Materials:
                    _rules.Materials.TryGet(offer.ItemId, out FurnaceMaterialDefinition material);
                    view.Held = character.Inventory.CountOf(offer.ItemId);
                    view.Tint = material != null ? material.Tint : FurnaceTint.Default;
                    view.Rarity = material != null ? (int)material.Rarity : -1;
                    view.Description = "ONE UNIT FOR WEAPON RECIPES\nWORTH " + (material != null ? material.BaseValue : 0) + " IN A SOLD WEAPON";
                    break;
                case FurnaceShopCategory.Hammers:
                    _rules.Economy.Hammers.TryGet(offer.ItemId, out FurnaceHammerDefinition hammer);
                    view.Equipped = character.EquippedHammerId == offer.ItemId;
                    view.Rarity = hammer != null ? (int)hammer.Rarity : -1;
                    view.Tint = hammer != null ? hammer.SparkColor : FurnaceTint.Default;
                    view.SecondTint = hammer != null ? hammer.HeadTint : FurnaceTint.Default;
                    view.Description = hammer == null ? string.Empty
                        : hammer.Effect.ToUpperInvariant() + (hammer.CoinBonusPercent > 0 ? "\n+" + hammer.CoinBonusPercent + "% FORGE COINS FROM SHIFTS" : "\nLOOK ONLY") +
                          (hammer.RequiredRank > 1 ? " · FORGE RANK " + hammer.RequiredRank : string.Empty);
                    break;
                case FurnaceShopCategory.Slots:
                    view.Tint = "#7FB8D6";
                    view.Description = "ROOM FOR ONE MORE SMITH ON THIS ACCOUNT\nAWAKEN THEM FROM THE PROFILE SCREEN";
                    break;
            }
        }

        private string DropNames(FurnaceRockDefinition rock)
        {
            StringBuilder builder = new StringBuilder();
            foreach (FurnaceDropEntry drop in rock.Drops)
            {
                if (builder.Length > 0)
                    builder.Append(", ");
                builder.Append(_rules.NameOf(drop.MaterialId));
            }

            return builder.ToString();
        }

        private void AcknowledgeResult()
        {
            if (_page != FurnaceWorkshopPage.CraftResult)
                return;
            _page = FurnaceWorkshopPage.Closed;
            _resultWeapon = null;
            _craftName = string.Empty;
        }

        private void SaveIfDirty()
        {
            if (!_saveDirty)
                return;
            _saveDirty = !FurnacePlayerStore.Save();
            if (_saveDirty)
                _nextSaveAt = Time.unscaledTime + saveRetrySeconds;
        }

        // ---------------------------------------------------------------- Snapshot

        private void Publish()
        {
            if (_rules == null)
                return;
            FurnaceWorkshopSnapshot s = _snapshot;
            FurnaceCharacter character = ActiveCharacter;
            s.Page = _page;
            s.HasCharacter = character != null;
            s.SelectedRock = _selectedRock;
            s.Strikes = _strikes;
            s.StrikeSerial = _strikeSerial;
            s.SelectedRecipe = _selectedRecipe;
            s.Confirming = _confirming;
            s.Message = _message ?? string.Empty;
            s.CraftingName = _craftId != null ? _craftName : string.Empty;
            s.Weapon = _resultWeapon;
            s.ResultTitle = _resultTitle;
            s.ResultDetail = _resultDetail;
            s.WeaponCount = character != null ? character.Weapons.Weapons.Count : 0;
            s.WeaponCapacity = FurnaceWeaponCollection.MaxWeapons;
            s.ForgeCoins = character != null ? character.Wallet.ForgeCoins : 0;
            if (s.Revealed.Length != _revealed.Count)
                s.Revealed = _revealed.ToArray();
            else
                _revealed.CopyTo(s.Revealed);

            if (_page == FurnaceWorkshopPage.Mine)
                FillRocks(s, character);
            if (_page == FurnaceWorkshopPage.Mine || _page == FurnaceWorkshopPage.Recipes)
                FillMaterials(s, character);
            if (_page == FurnaceWorkshopPage.Recipes)
                FillRecipes(s, character);
            if (_page == FurnaceWorkshopPage.Armory)
                FillArmory(s, character);
            if (_page == FurnaceWorkshopPage.Shop)
                FillShop(s, character);
            FurnaceWorkshopEventBus.Publish(s);
        }

        private void FillRocks(FurnaceWorkshopSnapshot s, FurnaceCharacter character)
        {
            IReadOnlyList<FurnaceRockDefinition> rocks = _rules.Rocks.Rocks;
            if (s.Rocks.Length != rocks.Count)
            {
                s.Rocks = new FurnaceWorkshopRockView[rocks.Count];
                for (int index = 0; index < rocks.Count; index++)
                {
                    FurnaceRockDefinition rock = rocks[index];
                    StringBuilder odds = new StringBuilder();
                    for (int drop = 0; drop < rock.Drops.Count; drop++)
                    {
                        FurnaceDropEntry entry = rock.Drops[drop];
                        odds.Append(_rules.NameOf(entry.MaterialId).ToUpperInvariant()).Append(' ').Append(Math.Round(rock.ChanceOf(drop) * 100d))
                            .Append('%');
                        if (entry.MaxQuantity > 1)
                            odds.Append(" ×").Append(entry.MinQuantity).Append('-').Append(entry.MaxQuantity);
                        if (drop < rock.Drops.Count - 1)
                            odds.Append("  ·  ");
                    }

                    s.Rocks[index] = new FurnaceWorkshopRockView
                    {
                        Id = rock.Id, Name = rock.DisplayName, Tint = rock.Tint, HitsToBreak = FurnaceMining.HitsFor(rock, _modifiers),
                        Odds = rock.Rolls + " DRAWS:  " + odds,
                    };
                }
            }

            foreach (FurnaceWorkshopRockView view in s.Rocks)
                view.Owned = character != null ? character.Inventory.CountOf(view.Id) : 0;
        }

        private void FillMaterials(FurnaceWorkshopSnapshot s, FurnaceCharacter character)
        {
            IReadOnlyList<FurnaceMaterialDefinition> materials = _rules.Materials.Materials;
            if (s.Materials.Length != materials.Count)
            {
                s.Materials = new FurnaceWorkshopItemView[materials.Count];
                for (int index = 0; index < materials.Count; index++)
                    s.Materials[index] = ItemView(materials[index].Id, 0);
            }

            foreach (FurnaceWorkshopItemView view in s.Materials)
                view.Count = character != null ? character.Inventory.CountOf(view.Id) : 0;
        }

        private void FillRecipes(FurnaceWorkshopSnapshot s, FurnaceCharacter character)
        {
            IReadOnlyList<FurnaceWeaponRecipe> recipes = _rules.Recipes;
            if (s.Recipes.Length != recipes.Count)
            {
                s.Recipes = new FurnaceWorkshopRecipeView[recipes.Count];
                for (int index = 0; index < recipes.Count; index++)
                {
                    FurnaceWeaponRecipe recipe = recipes[index];
                    FurnaceWorkshopItemView[] needs = new FurnaceWorkshopItemView[recipe.Requirements.Count];
                    for (int need = 0; need < needs.Length; need++)
                        needs[need] = ItemView(recipe.Requirements[need].ItemId, recipe.Requirements[need].Count);
                    FurnaceWeapon preview = FurnaceCrafting.Forge(_rules, recipe, "preview", recipe.Requirements, 100, 0);
                    FurnaceWeapon floor = FurnaceCrafting.Forge(_rules, recipe, "preview", recipe.Requirements, 0, 0);
                    s.Recipes[index] = new FurnaceWorkshopRecipeView
                    {
                        Id = recipe.Id, Name = recipe.DisplayName, WeaponType = recipe.WeaponType, Requirements = needs,
                        Preview = "DAMAGE " + floor.Stats.Damage + "–" + preview.Stats.Damage + "   DURABILITY " + floor.Stats.Durability + "–" +
                                  preview.Stats.Durability + "   WEIGHT " + preview.Stats.Weight +
                                  (preview.Element.Length > 0 ? "   ELEMENT " + preview.Element.ToUpperInvariant() : string.Empty),
                        RarityCap = (int)preview.Rarity,
                    };
                }
            }

            for (int index = 0; index < recipes.Count; index++)
            {
                FurnaceWorkshopRecipeView view = s.Recipes[index];
                foreach (FurnaceWorkshopItemView need in view.Requirements)
                    need.Have = character != null ? character.Inventory.CountOf(need.Id) : 0;
                FurnaceCraftCheck check = character == null ? FurnaceCraftCheck.MissingMaterials : FurnaceCrafting.Check(character, _rules, view.Id);
                view.CanCraft = check == FurnaceCraftCheck.Ready;
                view.Blocked = character == null ? "CHOOSE A SMITH FROM THE MAIN MENU" : view.CanCraft ? string.Empty : Blocked(check, recipes[index]);
            }
        }

        private FurnaceWorkshopItemView ItemView(string itemId, long count)
        {
            FurnaceWorkshopItemView view = new FurnaceWorkshopItemView { Id = itemId, Name = _rules.NameOf(itemId), Count = count };
            if (_rules.Materials.TryGet(itemId, out FurnaceMaterialDefinition material))
            {
                view.Rarity = (int)material.Rarity;
                view.Tint = material.Tint;
            }

            return view;
        }

        private FurnaceWorkshopWeaponView ToView(FurnaceWeapon weapon)
        {
            List<FurnaceItemCount> materials = new List<FurnaceItemCount>(weapon.Materials);
            return new FurnaceWorkshopWeaponView
            {
                Name = weapon.DisplayName, WeaponType = weapon.WeaponType, Rarity = (int)weapon.Rarity, Quality = weapon.Quality, Damage = weapon.Stats.Damage,
                Durability = weapon.Stats.Durability, Weight = weapon.Stats.Weight, Element = weapon.Element, Tint = weapon.Tint,
                Materials = Describe(materials),
                Id = weapon.Id,
                Equipped = FurnaceArmory.IsEquipped(ActiveCharacter, weapon.Id),
                SellPrice = _rules.Sell.PriceOf(weapon, _rules.Materials, _modifiers),
                Crafted = new DateTime(weapon.CreatedUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            };
        }

        private string Describe(IReadOnlyList<FurnaceItemCount> items)
        {
            StringBuilder text = new StringBuilder();
            for (int index = 0; index < items.Count; index++)
            {
                if (index > 0)
                    text.Append("  ·  ");
                text.Append(_rules.NameOf(items[index].ItemId).ToUpperInvariant()).Append(" ×").Append(items[index].Count);
            }

            return text.ToString();
        }

        private static string Blocked(FurnaceCraftCheck check, FurnaceWeaponRecipe recipe)
        {
            switch (check)
            {
                case FurnaceCraftCheck.MissingMaterials: return "NOT ENOUGH MATERIALS · BREAK ROCKS IN THE MINE";
                case FurnaceCraftCheck.RankTooLow: return "NEEDS FORGE RANK " + recipe.RequiredRank;
                case FurnaceCraftCheck.CraftInProgress: return "ANOTHER CRAFT IS IN PROGRESS";
                case FurnaceCraftCheck.CollectionFull: return "THE WEAPON RACK IS FULL";
                case FurnaceCraftCheck.UnknownRecipe: return "UNKNOWN RECIPE";
                default: return string.Empty;
            }
        }
    }
}
