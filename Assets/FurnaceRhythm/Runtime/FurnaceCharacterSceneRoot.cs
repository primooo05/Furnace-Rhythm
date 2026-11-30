using FurnaceRhythm.Behaviors;
using FurnaceRhythm.Config;
using UnityEngine;

namespace FurnaceRhythm
{
    /// <summary>Composition root of the character scene: turns the race and slot configuration into rules for the controller.</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceCharacterSceneRoot : MonoBehaviour
    {
        [SerializeField] private FurnaceRaceCatalog raceCatalog;
        [SerializeField] private FurnaceCharacterSlotConfig slotConfig;
        [SerializeField] private FurnaceCharacterController controller;

        private void Awake()
        {
            if (controller == null)
            {
                Debug.LogError("The character scene root has no controller assigned.", this);
                return;
            }

            controller.Initialize(FurnaceRaceCatalogMapper.ToRoster(raceCatalog), FurnaceRaceCatalogMapper.ToSlotRules(slotConfig));
        }

        /// <summary>Assigns configuration before the scene is saved by the editor builder.</summary>
        /// <param name="catalog">Race catalog.</param>
        /// <param name="slots">Slot configuration.</param>
        /// <param name="characterController">The scene's character controller.</param>
        public void Configure(FurnaceRaceCatalog catalog, FurnaceCharacterSlotConfig slots, FurnaceCharacterController characterController)
        {
            raceCatalog = catalog;
            slotConfig = slots;
            controller = characterController;
        }
    }
}
