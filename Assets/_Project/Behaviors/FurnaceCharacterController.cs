using System;
using System.Collections;
using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Drives the character screen: new-player intro, race awakening, claiming the race, and the profile.
    /// The race is rolled and saved before the reveal is published, so the animation can only show a decided result.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceCharacterController : MonoBehaviour
    {
        [Header("Scenes")]
        [SerializeField] private string loadingScene = "FurnaceRhythmLoading";
        [SerializeField] private string mainMenuScene = "FurnaceRhythmMainMenu";
        [SerializeField] private string gameplayScene = "FurnaceRhythmDay1";

        [Header("Departure")]
        [SerializeField, Min(0f)] private float departureDelaySeconds = 0.45f;
        [Tooltip("Raised once when the screen starts leaving (used to fade out).")]
        [SerializeField] private UnityEvent departureStarted = new UnityEvent();
        [Tooltip("Raised when a departure was refused, so the view can fade back in.")]
        [SerializeField] private UnityEvent departureCancelled = new UnityEvent();

        private FurnaceRaceRoster _roster;
        private FurnaceSlotRules _rules;
        private FurnacePlayerAccount _account;
        // Names only: the profile shows the equipped hammer by name. The forge scene uses the configured catalog for everything else.
        private static readonly FurnaceHammerCatalog HammerCatalog = FurnaceDefaultWorkshop.CreateHammers();
        private FurnaceCharacterStage _stage = FurnaceCharacterStage.None;
        private bool _newPlayer;
        private bool _departing;

        /// <summary>Gets the event raised when the screen starts leaving.</summary>
        public UnityEvent DepartureStarted => departureStarted;
        /// <summary>Gets the event raised when a departure could not complete.</summary>
        public UnityEvent DepartureCancelled => departureCancelled;

        /// <summary>Supplies the race roster and slot rules. Called once by the scene's composition root before Start.</summary>
        /// <param name="roster">Rollable races.</param>
        /// <param name="rules">Slot configuration.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="InvalidOperationException">Already initialized.</exception>
        public void Initialize(FurnaceRaceRoster roster, FurnaceSlotRules rules)
        {
            if (_roster != null)
                throw new InvalidOperationException("The character controller is already initialized.");
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        /// <summary>Assigns scene names before the scene is saved by the editor builder.</summary>
        /// <param name="loading">Loading screen scene.</param>
        /// <param name="menu">Main menu scene.</param>
        /// <param name="gameplay">Gameplay scene.</param>
        public void Configure(string loading, string menu, string gameplay)
        {
            loadingScene = loading;
            mainMenuScene = menu;
            gameplayScene = gameplay;
        }

        private void OnEnable()
        {
            FurnaceCharacterEventBus.CommandRequested += OnCommand;
            FurnaceCharacterEventBus.ClaimRequested += OnClaim;
            FurnaceCharacterEventBus.SlotSelected += OnSlotSelected;
        }

        private void OnDisable()
        {
            FurnaceCharacterEventBus.CommandRequested -= OnCommand;
            FurnaceCharacterEventBus.ClaimRequested -= OnClaim;
            FurnaceCharacterEventBus.SlotSelected -= OnSlotSelected;
        }

        private void OnDestroy()
        {
            FurnaceCharacterEventBus.ClearCache();
        }

        private void Start()
        {
            if (_roster == null)
            {
                // Safe fallback when the scene is opened without its composition root.
                Debug.LogWarning("The character controller was not initialized; using the built-in race roster.");
                Initialize(FurnaceDefaultRaces.CreateRoster(), FurnaceSlotRules.Default);
            }

            _account = FurnacePlayerStore.GetOrCreate(_rules);
            _newPlayer = !_account.HasCharacter;
            if (_account.HasCharacter)
            {
                ShowProfile(false);
            }
            else if (_account.PendingAwakening != null)
            {
                // The game closed mid-reveal last time: replay the saved result, never a new roll.
                PublishAwakening();
            }
            else
            {
                Publish(FurnaceCharacterStage.Intro, string.Empty, false);
            }
        }

        private void Update()
        {
            if (_departing)
                return;

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            Mouse mouse = Mouse.current;
            if (_stage == FurnaceCharacterStage.Awakening && _account.PendingAwakening != null && _account.PendingAwakening.CanSkipReveal)
            {
                bool skip = (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) ||
                            (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                            (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
                if (skip)
                    FurnaceCharacterEventBus.RequestRevealSkip();
            }

            bool back =(keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ||
                        (gamepad != null && gamepad.buttonEast.wasPressedThisFrame);
            // Only screens with nothing at stake may be backed out of; the awakening must finish.
            if (back && _stage == FurnaceCharacterStage.Intro && _account.HasCharacter)
                ShowProfile(false);
            else if (back && (_stage == FurnaceCharacterStage.Intro || (_stage == FurnaceCharacterStage.Profile && !_newPlayer)))
                Leave(mainMenuScene);
        }

        private void OnCommand(FurnaceCharacterCommand command)
        {
            if (_departing || _account == null)
                return;

            switch (command)
            {
                case FurnaceCharacterCommand.BeginAwakening:
                    if (_stage == FurnaceCharacterStage.Intro)
                        BeginAwakening();
                    break;
                case FurnaceCharacterCommand.RevealFinished:
                    if (_stage == FurnaceCharacterStage.Awakening && _account.PendingAwakening != null)
                    {
                        _account.MarkRevealShown();
                        FurnacePlayerStore.Save();
                        Publish(FurnaceCharacterStage.Result, _account.PendingAwakening.RaceId, true);
                    }
                    break;
                case FurnaceCharacterCommand.ContinueToForge:
                    if (_stage == FurnaceCharacterStage.Profile)
                        Leave(gameplayScene);
                    break;
                case FurnaceCharacterCommand.BackToMenu:
                    if (_stage == FurnaceCharacterStage.Intro || _stage == FurnaceCharacterStage.Profile)
                        Leave(mainMenuScene);
                    break;
            }
        }

        private void BeginAwakening()
        {
            int seed = unchecked(Environment.TickCount ^ Guid.NewGuid().GetHashCode());
            _account.BeginAwakening(_roster, new FurnaceSystemRandom(seed), DateTime.UtcNow.Ticks);
            // Saved before anything is shown, so quitting mid-reveal cannot be used to roll again.
            FurnacePlayerStore.Save();
            PublishAwakening();
        }

        private void PublishAwakening()
        {
            Publish(FurnaceCharacterStage.Awakening, _account.PendingAwakening.RaceId, _account.PendingAwakening.CanSkipReveal);
        }

        private void OnClaim(string name)
        {
            if (_departing || _stage != FurnaceCharacterStage.Result || _account.PendingAwakening == null)
                return;

            _account.CompleteAwakening(name, Guid.NewGuid().ToString("N"), DateTime.UtcNow.Ticks);
            if (!FurnacePlayerStore.Save())
                Debug.LogWarning("The new character could not be saved yet; it will be saved after the next shift.");
            FurnaceMenuEventBus.RequestCue(FurnaceUiCue.Ignite);
            ShowProfile(true);
        }

        private void OnSlotSelected(int slotIndex)
        {
            if (_departing || _stage != FurnaceCharacterStage.Profile || slotIndex >= _account.Slots.Count)
                return;

            FurnaceCharacterSlot slot = _account.Slots[slotIndex];
            if (slot.IsUnlocked && !slot.IsOccupied)
            {
                // A free slot (bought in the forge shop) awakens a new smith. A race already rolled is replayed, never rerolled.
                if (_account.PendingAwakening != null)
                    PublishAwakening();
                else
                    Publish(FurnaceCharacterStage.Intro, string.Empty, false);
                return;
            }

            if (!slot.IsOccupied || slot.CharacterId == _account.ActiveCharacterId)
                return;

            _account.SetActiveCharacter(slot.CharacterId);
            FurnacePlayerStore.Save();
            ShowProfile(false);
        }

        private void ShowProfile(bool justCreated)
        {
            FurnaceCharacter character = _account.ActiveCharacter;
            FurnaceCharacterStats stats = character.Stats;
            FurnaceSlotSnapshot[] slots = new FurnaceSlotSnapshot[_account.Slots.Count];
            for (int index = 0; index < slots.Length; index++)
            {
                FurnaceCharacterSlot slot = _account.Slots[index];
                _account.TryGetCharacter(slot.CharacterId, out FurnaceCharacter occupant);
                slots[index] = new FurnaceSlotSnapshot(index, slot.IsUnlocked, occupant != null ? occupant.Name : string.Empty,
                    occupant != null ? occupant.RaceId : string.Empty, occupant != null && occupant.Id == character.Id, slot.Definition.Cost);
            }

            FurnaceCharacterEventBus.PublishProfile(new FurnaceProfileSnapshot
            {
                CharacterName = character.Name,
                RaceId = character.RaceId,
                CreatedUtcTicks = character.CreatedUtcTicks,
                WeaponId = character.EquippedWeaponId,
                HammerId = character.EquippedHammerId,
                WeaponName = character.Weapons.TryGet(character.EquippedWeaponId, out FurnaceWeapon equipped) ? equipped.DisplayName : string.Empty,
                HammerName = HammerCatalog.TryGet(character.EquippedHammerId, out FurnaceHammerDefinition hammer) ? hammer.DisplayName : string.Empty,
                ForgeCoins = character.Wallet.ForgeCoins,
                WeaponCount = character.Weapons.Weapons.Count,
                Sessions = stats.TotalSessions,
                // Weapons actually crafted in the workshop (the older TotalWeaponsForged counts Fine-or-better rhythm workpieces).
                WeaponsForged = (int)Math.Min(int.MaxValue, stats.Counters.TryGetValue(FurnaceCrafting.CraftedCounter, out long crafted) ? crafted : 0L),
                Workpieces = stats.TotalWorkpieces,
                HighestQuality = (int)stats.HighestQuality,
                BestScore = stats.BestShiftScore,
                HighestCombo = stats.HighestCombo,
                Rank = character.Progression.Rank,
                Experience = character.Progression.Experience,
                ExperienceIntoRank = character.Progression.ExperienceIntoRank,
                ExperienceToNextRank = character.Progression.ExperienceToNextRank,
                Slots = slots,
                JustCreated = justCreated,
            });
            Publish(FurnaceCharacterStage.Profile, character.RaceId, true);
        }

        private void Publish(FurnaceCharacterStage stage, string raceId, bool canSkip)
        {
            _stage = stage;
            FurnaceCharacterEventBus.PublishStage(new FurnaceCharacterStageSnapshot(stage, raceId, canSkip, _newPlayer, FurnaceCharacterName.Default));
        }

        private void Leave(string scene)
        {
            if (_departing || FurnaceSceneLoader.IsTransitioning)
                return;

            FurnaceMenuEventBus.RequestCue(scene == gameplayScene ? FurnaceUiCue.Ignite : FurnaceUiCue.Back);
            StartCoroutine(Depart(scene));
        }

        private IEnumerator Depart(string scene)
        {
            _departing = true;
            departureStarted.Invoke();
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < departureDelaySeconds)
                yield return null;

            if (!FurnaceSceneLoader.TryLoadThroughLoadingScreen(scene, loadingScene))
            {
                _departing = false;
                departureCancelled.Invoke();
            }
        }
    }
}
