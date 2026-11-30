using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Turns character-screen button presses into event-bus requests; persistent scene events call these methods.</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceCharacterCommandRelay : MonoBehaviour
    {
        [SerializeField] private TMP_InputField nameField;

        /// <summary>Assigns the name field before the scene is saved by the editor builder.</summary>
        /// <param name="field">Name input on the result screen.</param>
        public void Configure(TMP_InputField field)
        {
            nameField = field;
        }

        /// <summary>Starts the awakening.</summary>
        public void Awaken()
        {
            FurnaceCharacterEventBus.RequestCommand(FurnaceCharacterCommand.BeginAwakening);
        }

        /// <summary>Claims the revealed race under the typed name.</summary>
        public void Claim()
        {
            FurnaceCharacterEventBus.RequestClaim(nameField != null ? nameField.text : string.Empty);
        }

        /// <summary>Leaves for the forge.</summary>
        public void ContinueToForge()
        {
            FurnaceCharacterEventBus.RequestCommand(FurnaceCharacterCommand.ContinueToForge);
        }

        /// <summary>Returns to the main menu.</summary>
        public void BackToMenu()
        {
            FurnaceCharacterEventBus.RequestCommand(FurnaceCharacterCommand.BackToMenu);
        }

        /// <summary>Makes a slot's character active.</summary>
        /// <param name="slotIndex">Slot index.</param>
        public void SelectSlot(int slotIndex)
        {
            if (slotIndex >= 0)
                FurnaceCharacterEventBus.RequestSlot(slotIndex);
        }
    }
}
