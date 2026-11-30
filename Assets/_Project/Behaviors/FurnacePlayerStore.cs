using System;
using FurnaceRhythm.Domain;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Holds the loaded player account across scene changes and saves it through <see cref="IFurnacePlayerRepository"/>.
    /// Static for the same reason as <see cref="FurnaceSceneLoader"/>: the menu, the character screen and the shift each
    /// need the same account, and reloading it per scene could let two copies drift and overwrite each other. It holds
    /// only the account and its repository, never rules.
    /// </summary>
    public static class FurnacePlayerStore
    {
        private static IFurnacePlayerRepository _repository;
        private static FurnacePlayerAccount _account;
        private static bool _loaded;

        /// <summary>Gets what happened on the last load.</summary>
        public static FurnacePlayerLoadStatus LastLoadStatus { get; private set; }

        /// <summary>Gets the loaded account, or null for a player who has never created a character.</summary>
        public static FurnacePlayerAccount Account
        {
            get
            {
                EnsureLoaded();
                return _account;
            }
        }

        /// <summary>Gets whether the player has finished onboarding, so they skip it on later visits.</summary>
        public static bool HasCharacter => Account != null && Account.HasCharacter;

        /// <summary>Replaces the storage, for example with a test repository. Forgets the loaded account.</summary>
        /// <param name="repository">The repository to use.</param>
        /// <exception cref="ArgumentNullException">The repository is null.</exception>
        public static void UseRepository(IFurnacePlayerRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _account = null;
            _loaded = false;
        }

        /// <summary>Gets the stored account, or creates an empty one with the given slots. The empty account is not saved until it changes.</summary>
        /// <param name="rules">Slot configuration, applied to new and existing accounts.</param>
        /// <returns>The account.</returns>
        /// <exception cref="ArgumentNullException">The rules are null.</exception>
        public static FurnacePlayerAccount GetOrCreate(FurnaceSlotRules rules)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));

            EnsureLoaded();
            if (_account == null)
                _account = FurnacePlayerAccount.CreateNew(rules);
            else
                _account.ApplyRules(rules);
            return _account;
        }

        /// <summary>Writes the account.</summary>
        /// <returns>True when saved; false when there is nothing to save or the write failed.</returns>
        public static bool Save()
        {
            if (_account == null)
                return false;
            return Repository.Save(_account);
        }

        /// <summary>Forgets the loaded account so the next access reads storage again (used to verify a restart).</summary>
        public static void Reload()
        {
            _account = null;
            _loaded = false;
        }

        private static IFurnacePlayerRepository Repository => _repository ?? (_repository = FurnaceJsonPlayerRepository.CreateDefault());

        private static void EnsureLoaded()
        {
            if (_loaded)
                return;

            _loaded = true;
            _account = Repository.Load(out FurnacePlayerLoadStatus status);
            LastLoadStatus = status;
        }

        // Clears static state when Enter Play Mode Options skip the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _repository = null;
            _account = null;
            _loaded = false;
        }
    }
}
