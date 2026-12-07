using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>Shows the active character's saved profile: portrait, race, equipment, forge record and slots. Read-only (R-3.9).</summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceProfileView : MonoBehaviour
    {
        [SerializeField] private FurnaceRaceDetailsView race;
        [Header("Identity")]
        [SerializeField] private TMP_Text characterName;
        [SerializeField] private TMP_Text since;
        [SerializeField] private TMP_Text banner;
        [Header("Progression")]
        [SerializeField] private TMP_Text rank;
        [SerializeField] private Image experienceFill;
        [Header("Equipment")]
        [SerializeField] private TMP_Text weapon;
        [SerializeField] private TMP_Text hammer;
        [Header("Forge record")]
        [SerializeField] private TMP_Text sessions;
        [SerializeField] private TMP_Text weaponsForged;
        [SerializeField] private TMP_Text bestQuality;
        [SerializeField] private TMP_Text bestScore;
        [SerializeField] private TMP_Text highestCombo;
        [SerializeField] private TMP_Text workpieces;
        [Header("Slots")]
        [SerializeField] private Image[] slotPlates = new Image[0];
        [SerializeField] private TMP_Text[] slotTitles = new TMP_Text[0];
        [SerializeField] private TMP_Text[] slotDetails = new TMP_Text[0];
        [SerializeField] private Image[] slotPortraits = new Image[0];
        [SerializeField] private GameObject[] slotLocks = new GameObject[0];
        [SerializeField] private Button[] slotButtons = new Button[0];
        [SerializeField] private TMP_Text slotSummary;

        /// <summary>Assigns identity, equipment and record fields before the scene is saved by the editor builder.</summary>
        /// <param name="raceDetails">Race details view.</param>
        /// <param name="nameText">Character name.</param>
        /// <param name="sinceText">Creation date.</param>
        /// <param name="bannerText">"Character created" banner.</param>
        /// <param name="weaponText">Equipped weapon.</param>
        /// <param name="hammerText">Equipped hammer.</param>
        /// <param name="record">Six record values: sessions, weapons forged, best quality, best score, highest combo, workpieces.</param>
        public void Configure(FurnaceRaceDetailsView raceDetails, TMP_Text nameText, TMP_Text sinceText, TMP_Text bannerText, TMP_Text weaponText,
            TMP_Text hammerText, TMP_Text[] record)
        {
            race = raceDetails;
            characterName = nameText;
            since = sinceText;
            banner = bannerText;
            weapon = weaponText;
            hammer = hammerText;
            if (record != null && record.Length == 6)
            {
                sessions = record[0];
                weaponsForged = record[1];
                bestQuality = record[2];
                bestScore = record[3];
                highestCombo = record[4];
                workpieces = record[5];
            }
        }

        /// <summary>Assigns the forge rank widgets before the scene is saved by the editor builder.</summary>
        /// <param name="rankText">Rank and experience line.</param>
        /// <param name="fill">Experience bar fill, pivoted on its left edge; its width is scaled to the progress.</param>
        public void ConfigureProgression(TMP_Text rankText, Image fill)
        {
            rank = rankText;
            experienceFill = fill;
        }

        /// <summary>Assigns slot widgets before the scene is saved by the editor builder; arrays are matched by slot index.</summary>
        /// <param name="plates">Slot backgrounds.</param>
        /// <param name="titles">Slot titles.</param>
        /// <param name="detailTexts">Slot detail lines.</param>
        /// <param name="portraits">Slot portrait thumbnails.</param>
        /// <param name="locks">Lock icons.</param>
        /// <param name="buttons">Slot buttons.</param>
        /// <param name="summary">Slot count summary.</param>
        public void ConfigureSlots(Image[] plates, TMP_Text[] titles, TMP_Text[] detailTexts, Image[] portraits, GameObject[] locks, Button[] buttons,
            TMP_Text summary)
        {
            slotPlates = plates;
            slotTitles = titles;
            slotDetails = detailTexts;
            slotPortraits = portraits;
            slotLocks = locks;
            slotButtons = buttons;
            slotSummary = summary;
        }

        private void OnEnable()
        {
            FurnaceCharacterEventBus.ProfileChanged += Show;
            if (FurnaceCharacterEventBus.CurrentProfile != null)
                Show(FurnaceCharacterEventBus.CurrentProfile);
        }

        private void OnDisable()
        {
            FurnaceCharacterEventBus.ProfileChanged -= Show;
        }

        private void Show(FurnaceProfileSnapshot profile)
        {
            if (profile == null)
                return;

            if (race != null)
                race.Show(profile.RaceId);
            Set(characterName, profile.CharacterName.ToUpperInvariant());
            Set(since, "SMITH SINCE  " + FurnaceRaceText.Date(profile.CreatedUtcTicks));
            Set(banner, profile.JustCreated
                ? "YOUR SMITH IS FORGED  ·  SAVED TO SLOT " + (ActiveSlot(profile) + 1)
                : "CHOOSE YOUR SMITH, THEN BEGIN SHIFT");
            Set(rank, profile.ExperienceToNextRank > 0
                ? "FORGE RANK " + profile.Rank + "   ·   " + FurnaceRaceText.Number(profile.ExperienceIntoRank) + " / " +
                  FurnaceRaceText.Number(profile.ExperienceToNextRank) + " XP   ·   " + FurnaceRaceText.Number(profile.ForgeCoins) + " COINS"
                : "FORGE RANK " + profile.Rank + "   ·   MAX   ·   " + FurnaceRaceText.Number(profile.ForgeCoins) + " COINS");
            if (experienceFill != null)
            {
                float progress = profile.ExperienceToNextRank > 0
                    ? Mathf.Clamp01((float)profile.ExperienceIntoRank / profile.ExperienceToNextRank)
                    : 1f;
                experienceFill.rectTransform.localScale = new Vector3(progress, 1f, 1f);
            }
            Set(weapon, !string.IsNullOrEmpty(profile.WeaponName) ? profile.WeaponName
                : profile.WeaponCount > 0 ? "None equipped (" + FurnaceRaceText.Number(profile.WeaponCount) + " owned)"
                : "None equipped");
            Set(hammer, !string.IsNullOrEmpty(profile.HammerName) ? profile.HammerName : FurnaceRaceText.Item(profile.HammerId, "Bare hands"));
            Set(sessions, FurnaceRaceText.Number(profile.Sessions));
            Set(weaponsForged, FurnaceRaceText.Number(profile.WeaponsForged));
            Set(bestQuality, FurnaceRaceText.Quality(profile.HighestQuality));
            Set(bestScore, FurnaceRaceText.Number(profile.BestScore));
            Set(highestCombo, profile.HighestCombo > 0 ? "x" + FurnaceRaceText.Number(profile.HighestCombo) : "—");
            Set(workpieces, FurnaceRaceText.Number(profile.Workpieces));
            ShowSlots(profile);
        }

        private void ShowSlots(FurnaceProfileSnapshot profile)
        {
            FurnaceRaceCatalog catalog = race != null ? race.Catalog : null;
            int unlocked = 0, used = 0;
            for (int index = 0; index < slotPlates.Length; index++)
            {
                bool exists = index < profile.Slots.Length;
                FurnaceSlotSnapshot slot = exists ? profile.Slots[index] : default;
                if (exists && slot.Unlocked) unlocked++;
                if (exists && slot.Occupied) used++;

                FurnaceRaceAsset slotRace = exists && catalog != null ? catalog.Find(slot.RaceId) : null;
                string title, detail;
                if (!exists)
                {
                    title = string.Empty;
                    detail = string.Empty;
                }
                else if (slot.Occupied)
                {
                    title = slot.CharacterName.ToUpperInvariant();
                    detail = (slotRace != null ? slotRace.DisplayName.ToUpperInvariant() : "UNKNOWN") + (slot.IsActive ? "  ·  ACTIVE" : "  ·  SELECT");
                }
                else if (slot.Unlocked)
                {
                    title = "EMPTY SLOT";
                    detail = "SELECT TO AWAKEN A NEW SMITH";
                }
                else
                {
                    title = "LOCKED";
                    detail = slot.UnlockCost > 0 ? "FORGE SHOP  ·  " + slot.UnlockCost.ToString("N0") + " COINS" : "LOCKED";
                }

                if (slotPlates[index] != null)
                {
                    slotPlates[index].gameObject.SetActive(exists);
                    slotPlates[index].color = slot.IsActive ? new Color(0.17f, 0.29f, 0.33f, 1f) : new Color(0.08f, 0.13f, 0.16f, 0.95f);
                }

                Set(At(slotTitles, index), title);
                Set(At(slotDetails, index), detail);
                Image thumb = At(slotPortraits, index);
                if (thumb != null)
                {
                    thumb.sprite = slotRace != null ? slotRace.Portrait : null;
                    thumb.enabled = slotRace != null && slotRace.Portrait != null;
                }

                GameObject lockIcon = At(slotLocks, index);
                if (lockIcon != null)
                    lockIcon.SetActive(exists && !slot.Unlocked);
                Button button = At(slotButtons, index);
                if (button != null)
                    button.interactable = exists && ((slot.Occupied && !slot.IsActive) || (slot.Unlocked && !slot.Occupied));
            }

            Set(slotSummary, "CHARACTER SLOTS  " + used + " / " + unlocked + " USED  ·  " + profile.Slots.Length + " TOTAL");
        }

        private static int ActiveSlot(FurnaceProfileSnapshot profile)
        {
            foreach (FurnaceSlotSnapshot slot in profile.Slots)
            {
                if (slot.IsActive)
                    return slot.Index;
            }

            return 0;
        }

        private static T At<T>(T[] items, int index) where T : class
        {
            return items != null && index < items.Length ? items[index] : null;
        }

        private static void Set(TMP_Text text, string value)
        {
            if (text != null)
                text.text = value;
        }
    }
}
