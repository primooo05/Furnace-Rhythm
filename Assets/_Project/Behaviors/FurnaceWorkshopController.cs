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
        [Tooltip("Seconds between retries when saving fails.")]
        [SerializeField, Min(0.5f)] private float saveRetrySeconds = 2f;

        private readonly FurnaceWorkshopSnapshot _snapshot = new FurnaceWorkshopSnapshot();
        private readonly List<FurnaceWorkshopItemView> _revealed = new List<FurnaceWorkshopItemView>();
        private FurnaceWorkshopRules _rules;
        private IFurnaceRandom _random;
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
            if (page != FurnaceWorkshopPage.Mine && page != FurnaceWorkshopPage.Recipes)
                return;
            _page = page;
            _confirming = false;
            _strikes = 0;
            if (string.IsNullOrEmpty(_message) || page == FurnaceWorkshopPage.Recipes)
                _message = string.Empty;
        }

        /// <summary>Steps back: withdraws a confirmation, puts away revealed materials, acknowledges a result, or closes.</summary>
        public void Back()
        {
            if (_confirming)
                _confirming = false;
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

            FurnaceCraftResult result = FurnaceCrafting.Complete(character, _rules, _craftId, performance, DateTime.UtcNow.Ticks);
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
                        _revealed.Clear();
                        _page = FurnaceWorkshopPage.Closed;
                    }

                    break;
                case FurnaceWorkshopCommand.ShowMine:
                case FurnaceWorkshopCommand.ShowRecipes:
                    if (IsShowing && _page != FurnaceWorkshopPage.CraftResult)
                        Open(command == FurnaceWorkshopCommand.ShowMine ? FurnaceWorkshopPage.Mine : FurnaceWorkshopPage.Recipes);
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
            if (_strikes < rock.HitsToBreak)
                return;

            _strikes = 0;
            FurnaceMiningResult result = FurnaceMining.Mine(character.Inventory, _rules.Rocks, rock.Id, _random);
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
                        Id = rock.Id, Name = rock.DisplayName, Tint = rock.Tint, HitsToBreak = rock.HitsToBreak,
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
