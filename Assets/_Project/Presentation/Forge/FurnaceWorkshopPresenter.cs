using System.Text;
using FurnaceRhythm.Config;
using FurnaceRhythm.Events;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FurnaceRhythm.Presentation
{
    /// <summary>
    /// Draws the workshop: the rock pile and its breaking, the storeroom, the weapon recipes and a finished craft. It only
    /// reads snapshots and raises commands (R-3.9).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceWorkshopPresenter : MonoBehaviour
    {
        private const int _crackCount = 7;
        private const int _recipeButtons = 8;

        private FurnaceRhythmArt _art;
        private Sprite _legacySprite;
        private FurnaceRhythmArtSource _source;
        private bool _built;
        private FurnaceWorkshopSnapshot _w;
        private FurnaceForgeView _forgeView = FurnaceForgeView.Idle;
        private FurnaceWorkshopPage _page = (FurnaceWorkshopPage)(-1);
        private int _strikeSerial;
        private float _strikePunch;
        private bool _revealShowing;

        private GameObject _minePage;
        private GameObject _recipePage;
        private GameObject _resultPage;
        private GameObject _armoryPage;
        private Button[] _armoryButtons;
        private TextMeshProUGUI[] _armoryLabels;
        private TextMeshProUGUI _armoryHeader;
        private TextMeshProUGUI _armoryPageText;
        private TextMeshProUGUI _armoryEmpty;
        private GameObject _armoryDetail;
        private TextMeshProUGUI _armoryName;
        private TextMeshProUGUI _armoryRarity;
        private Image _armorySwatch;
        private TextMeshProUGUI _armoryStats;
        private TextMeshProUGUI _armoryStatus;
        private TextMeshProUGUI _equipLabel;
        private TextMeshProUGUI _sellLabel;
        private Button _equipButton;
        private GameObject _cancelSell;
        private TextMeshProUGUI _craftLabel;

        private GameObject _shopPage;
        private TextMeshProUGUI _shopHeader;
        private TextMeshProUGUI[] _categoryLabels;
        private Button[] _offerButtons;
        private TextMeshProUGUI[] _offerLabels;
        private TextMeshProUGUI _shopPageText;
        private TextMeshProUGUI _shopEmpty;
        private GameObject _shopDetail;
        private TextMeshProUGUI _offerName;
        private TextMeshProUGUI _offerKind;
        private Image _offerSwatch;
        private Image _offerHead;
        private TextMeshProUGUI _offerText;
        private Button _buyButton;
        private TextMeshProUGUI _buyLabel;
        private GameObject _equipHammer;
        private GameObject _cancelBuy;
        private TextMeshProUGUI _shopStatus;

        private Button[] _rockButtons;
        private TextMeshProUGUI[] _rockLabels;
        private TextMeshProUGUI _rockOdds;
        private RectTransform _rockBody;
        private Image _rockImage;
        private Image[] _cracks;
        private TextMeshProUGUI _strikeText;
        private Button _strikeButton;
        private TextMeshProUGUI _strikeLabel;
        private GameObject _revealGroup;
        private TextMeshProUGUI _revealText;
        private TextMeshProUGUI _storeroom;
        private TextMeshProUGUI _mineMessage;

        private Button[] _recipeButtonsUi;
        private TextMeshProUGUI[] _recipeLabels;
        private TextMeshProUGUI _recipeName;
        private TextMeshProUGUI _recipeType;
        private TextMeshProUGUI _recipeNeeds;
        private TextMeshProUGUI _recipePreview;
        private TextMeshProUGUI _recipeStatus;
        private TextMeshProUGUI _craftButtonLabel;
        private Button _craftButton;
        private GameObject _cancelConfirm;
        private TextMeshProUGUI _recipeStoreroom;

        private TextMeshProUGUI _resultTitle;
        private TextMeshProUGUI _resultName;
        private TextMeshProUGUI _resultRarity;
        private TextMeshProUGUI _resultStats;
        private TextMeshProUGUI _resultDetail;
        private Image _resultSwatch;
        private Button _resultButton;

        /// <summary>Supplies the art before Awake.</summary>
        /// <param name="art">Gameplay art, or null for procedural fallbacks.</param>
        /// <param name="legacySprite">Legacy sprite, or null.</param>
        public void Configure(FurnaceRhythmArt art, Sprite legacySprite)
        {
            _art = art;
            _legacySprite = legacySprite;
        }

        private void Awake()
        {
            Build();
        }

        private void OnEnable()
        {
            FurnaceWorkshopEventBus.SnapshotChanged += OnWorkshop;
            FurnaceForgeEventBus.SnapshotChanged += OnForge;
        }

        private void OnDisable()
        {
            FurnaceWorkshopEventBus.SnapshotChanged -= OnWorkshop;
            FurnaceForgeEventBus.SnapshotChanged -= OnForge;
        }

        private void OnForge(FurnaceForgeSnapshot snapshot)
        {
            _forgeView = snapshot.View;
            DrawCraftLabel();
        }

        private void OnWorkshop(FurnaceWorkshopSnapshot snapshot)
        {
            if (!_built)
                return;
            _w = snapshot;
            if (snapshot.Page != _page)
                EnterPage(snapshot.Page);
            switch (snapshot.Page)
            {
                case FurnaceWorkshopPage.Mine:
                    DrawMine(snapshot);
                    break;
                case FurnaceWorkshopPage.Recipes:
                    DrawRecipes(snapshot);
                    break;
                case FurnaceWorkshopPage.CraftResult:
                    DrawResult(snapshot);
                    break;
                case FurnaceWorkshopPage.Armory:
                    DrawArmory(snapshot);
                    break;
                case FurnaceWorkshopPage.Shop:
                    DrawShop(snapshot);
                    break;
            }

            DrawCraftLabel();
        }

        private void Update()
        {
            if (!_built)
                return;
            _strikePunch = Mathf.MoveTowards(_strikePunch, 0f, Time.unscaledDeltaTime * 5f);
            float punch = _strikePunch * _strikePunch;
            _rockBody.localScale = Vector3.one * (1f - punch * 0.08f);
            _rockBody.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 60f) * punch * 4f);
        }

        private void EnterPage(FurnaceWorkshopPage page)
        {
            _page = page;
            _minePage.SetActive(page == FurnaceWorkshopPage.Mine);
            _recipePage.SetActive(page == FurnaceWorkshopPage.Recipes);
            _resultPage.SetActive(page == FurnaceWorkshopPage.CraftResult);
            _armoryPage.SetActive(page == FurnaceWorkshopPage.Armory);
            _shopPage.SetActive(page == FurnaceWorkshopPage.Shop);
            _revealShowing = false;
            Button selected = page == FurnaceWorkshopPage.Mine ? _strikeButton
                : page == FurnaceWorkshopPage.Recipes ? _craftButton
                : page == FurnaceWorkshopPage.CraftResult ? _resultButton
                : page == FurnaceWorkshopPage.Armory ? _equipButton
                : page == FurnaceWorkshopPage.Shop ? _buyButton
                : null;
            Select(selected);
        }

        private static void Select(Button button)
        {
            EventSystem system = EventSystem.current;
            if (system != null && button != null)
                system.SetSelectedGameObject(button.gameObject);
        }

        // ---------------------------------------------------------------- Drawing

        private void DrawCraftLabel()
        {
            if (!_built)
                return;
            bool playing = _forgeView == FurnaceForgeView.CountIn || _forgeView == FurnaceForgeView.Demonstration ||
                           _forgeView == FurnaceForgeView.Command || _forgeView == FurnaceForgeView.Response || _forgeView == FurnaceForgeView.Reward ||
                           _forgeView == FurnaceForgeView.Paused;
            bool show = playing && _w != null && !string.IsNullOrEmpty(_w.CraftingName);
            _craftLabel.gameObject.SetActive(show);
            if (show)
                _craftLabel.text = "CRAFTING  ·  " + _w.CraftingName.ToUpperInvariant() + "  ·  YOUR RHYTHM SETS ITS QUALITY";
        }

        private void DrawMine(FurnaceWorkshopSnapshot s)
        {
            for (int index = 0; index < _rockButtons.Length; index++)
            {
                bool exists = index < s.Rocks.Length;
                _rockButtons[index].gameObject.SetActive(exists);
                if (!exists)
                    continue;
                FurnaceWorkshopRockView rock = s.Rocks[index];
                _rockLabels[index].text = (index == s.SelectedRock ? "> " : string.Empty) + rock.Name.ToUpperInvariant() + "   ×" + rock.Owned;
                _rockLabels[index].color = index == s.SelectedRock ? FurnaceRhythmPalette.SafetyOrange : FurnaceRhythmPalette.IndustrialCream;
            }

            FurnaceWorkshopRockView selected = s.SelectedRock >= 0 && s.SelectedRock < s.Rocks.Length ? s.Rocks[s.SelectedRock] : null;
            bool revealed = s.Revealed.Length > 0;
            _rockImage.gameObject.SetActive(!revealed && selected != null);
            _revealGroup.SetActive(revealed);
            if (revealed != _revealShowing)
            {
                _revealShowing = revealed;
                if (revealed)
                    _strikePunch = 1f;
            }

            if (selected != null)
            {
                _rockImage.color = ToColor(selected.Tint);
                _rockOdds.text = selected.Odds;
                int active = selected.HitsToBreak <= 0 ? 0 : Mathf.RoundToInt((float)s.Strikes / selected.HitsToBreak * _crackCount);
                for (int index = 0; index < _cracks.Length; index++)
                    _cracks[index].gameObject.SetActive(index < active);
                _strikeText.text = revealed ? string.Empty
                    : selected.Owned > 0 ? "STRIKES  " + s.Strikes + " / " + selected.HitsToBreak
                    : "NONE LEFT";
            }

            if (s.StrikeSerial != _strikeSerial)
            {
                _strikeSerial = s.StrikeSerial;
                _strikePunch = 1f;
            }

            _strikeLabel.text = revealed ? "COLLECT" : "STRIKE   (D  F  J  K)";
            if (revealed)
            {
                StringBuilder text = new StringBuilder();
                foreach (FurnaceWorkshopItemView item in s.Revealed)
                    text.Append(ColorTag(item.Tint)).Append(item.Name.ToUpperInvariant()).Append("</color>  ×").Append(item.Count).Append("   ")
                        .Append(Rarity(item.Rarity)).Append('\n');
                _revealText.text = text.ToString();
            }

            _storeroom.text = Storeroom(s);
            _mineMessage.text = s.Message;
        }

        private void DrawRecipes(FurnaceWorkshopSnapshot s)
        {
            for (int index = 0; index < _recipeButtonsUi.Length; index++)
            {
                bool exists = index < s.Recipes.Length;
                _recipeButtonsUi[index].gameObject.SetActive(exists);
                if (!exists)
                    continue;
                FurnaceWorkshopRecipeView recipe = s.Recipes[index];
                _recipeLabels[index].text = (index == s.SelectedRecipe ? "> " : string.Empty) + recipe.Name.ToUpperInvariant();
                _recipeLabels[index].color = index == s.SelectedRecipe ? FurnaceRhythmPalette.SafetyOrange
                    : recipe.CanCraft ? FurnaceRhythmPalette.IndustrialCream
                    : FurnaceUi.Caption;
            }

            if (s.SelectedRecipe < 0 || s.SelectedRecipe >= s.Recipes.Length)
                return;
            FurnaceWorkshopRecipeView selected = s.Recipes[s.SelectedRecipe];
            _recipeName.text = selected.Name.ToUpperInvariant();
            _recipeType.text = selected.WeaponType.ToUpperInvariant() + "   ·   MATERIALS ALLOW UP TO " + Rarity(selected.RarityCap);
            StringBuilder needs = new StringBuilder("NEEDS\n");
            foreach (FurnaceWorkshopItemView need in selected.Requirements)
            {
                bool enough = need.Have >= need.Count;
                needs.Append(ColorTag(need.Tint)).Append(need.Name.ToUpperInvariant()).Append("</color>  ×").Append(need.Count).Append("   ")
                    .Append(enough ? "<color=#4FD1C5>" : "<color=#FF6B5B>").Append("OWNED ").Append(need.Have).Append("</color>\n");
            }

            _recipeNeeds.text = needs.ToString();
            _recipePreview.text = selected.Preview + "\nYOUR RHYTHM DECIDES QUALITY, STATS AND RARITY.  MATERIALS SET PROPERTIES, ELEMENT AND THE RARITY CEILING.";
            string status = s.Confirming ? "THE MATERIALS ARE USED WHEN THE SHIFT BEGINS.  LEAVING MID-SHIFT RETURNS THEM." : selected.Blocked;
            if (!string.IsNullOrEmpty(s.Message) && !s.Confirming)
                status = s.Message;
            _recipeStatus.text = status;
            _recipeStatus.color = s.Confirming ? FurnaceRhythmPalette.ElectricCyan : FurnaceRhythmPalette.FactoryCoral;
            _craftButtonLabel.text = s.Confirming ? "CONFIRM · BEGIN SHIFT" : "FORGE THIS WEAPON";
            _craftButton.interactable = selected.CanCraft;
            _cancelConfirm.SetActive(s.Confirming);
            _recipeStoreroom.text = Storeroom(s) + "\nWEAPONS OWNED  " + s.WeaponCount;
        }

        private void DrawResult(FurnaceWorkshopSnapshot s)
        {
            _resultTitle.text = s.ResultTitle;
            _resultDetail.text = s.ResultDetail;
            FurnaceWorkshopWeaponView weapon = s.Weapon;
            _resultSwatch.gameObject.SetActive(weapon != null);
            if (weapon == null)
            {
                _resultName.text = string.Empty;
                _resultRarity.text = string.Empty;
                _resultStats.text = string.Empty;
                return;
            }

            Color rarity = FurnaceForgeLook.RarityColor(weapon.Rarity);
            _resultSwatch.color = ToColor(weapon.Tint);
            _resultName.text = weapon.Name.ToUpperInvariant();
            _resultName.color = rarity;
            _resultRarity.text = Rarity(weapon.Rarity) + "   ·   " + weapon.WeaponType.ToUpperInvariant() + "   ·   QUALITY " + weapon.Quality + " / 100";
            _resultRarity.color = rarity;
            _resultStats.text = "DAMAGE " + weapon.Damage + "      DURABILITY " + weapon.Durability + "      WEIGHT " + weapon.Weight +
                                (weapon.Element.Length > 0 ? "\nELEMENT  " + weapon.Element.ToUpperInvariant() : string.Empty) + "\nMADE FROM  " +
                                weapon.Materials;
        }

        private void DrawArmory(FurnaceWorkshopSnapshot s)
        {
            _armoryHeader.text = "<color=#F2C14E>FORGE COINS  " + s.ForgeCoins.ToString("N0") + "</color>      WEAPONS  " + s.WeaponCount + " / " +
                                 s.WeaponCapacity;
            for (int index = 0; index < _armoryButtons.Length; index++)
            {
                bool exists = index < s.ArmoryEntries.Length;
                _armoryButtons[index].gameObject.SetActive(exists);
                if (!exists)
                    continue;
                FurnaceWorkshopArmoryEntry entry = s.ArmoryEntries[index];
                _armoryLabels[index].text = (index == s.SelectedWeapon ? "> " : string.Empty) + entry.Name.ToUpperInvariant() + "   ·   " +
                                            Rarity(entry.Rarity) + "   ·   Q" + entry.Quality + (entry.Equipped ? "   ·   EQUIPPED" : string.Empty);
                _armoryLabels[index].color = FurnaceForgeLook.RarityColor(entry.Rarity);
            }

            _armoryPageText.text = "PAGE " + (s.ArmoryPage + 1) + " / " + s.ArmoryPageCount + "      SORT: " + s.ArmorySort;
            _armoryEmpty.gameObject.SetActive(s.ArmoryEntries.Length == 0);
            FurnaceWorkshopWeaponView weapon = s.Inspected;
            _armoryDetail.SetActive(weapon != null);
            _armoryStatus.text = s.Message;
            if (weapon == null)
                return;
            Color rarity = FurnaceForgeLook.RarityColor(weapon.Rarity);
            _armoryName.text = weapon.Name.ToUpperInvariant();
            _armoryName.color = rarity;
            _armoryRarity.text = Rarity(weapon.Rarity) + "   ·   " + weapon.WeaponType.ToUpperInvariant() + "   ·   QUALITY " + weapon.Quality + " / 100";
            _armoryRarity.color = rarity;
            _armorySwatch.color = ToColor(weapon.Tint);
            _armoryStats.text = "DAMAGE " + weapon.Damage + "     DURABILITY " + weapon.Durability + "     WEIGHT " + weapon.Weight +
                                (weapon.Element.Length > 0 ? "\nELEMENT  " + weapon.Element.ToUpperInvariant() : string.Empty) + "\nMADE FROM  " +
                                weapon.Materials + "\nCRAFTED  " + weapon.Crafted + "\nSELLS FOR  <color=#F2C14E>" + weapon.SellPrice.ToString("N0") +
                                " FORGE COINS</color>" + (weapon.Equipped ? "\n<color=#4FD1C5>EQUIPPED</color>" : string.Empty);
            if (s.SellConfirming)
            {
                _armoryStatus.text = weapon.Equipped
                    ? "<color=#FF6B5B>THIS WEAPON IS EQUIPPED.</color> SELLING UNEQUIPS IT. SELL FOR " + weapon.SellPrice.ToString("N0") + " COINS?"
                    : "SELL FOR " + weapon.SellPrice.ToString("N0") + " FORGE COINS? THIS CANNOT BE UNDONE.";
            }

            _equipLabel.text = weapon.Equipped ? "UNEQUIP" : "EQUIP";
            _sellLabel.text = s.SellConfirming ? "CONFIRM SALE" : "SELL";
            _cancelSell.SetActive(s.SellConfirming);
        }

        private static readonly string[] _categoryNames = { "ROCKS", "MATERIALS", "HAMMERS", "SLOTS" };

        private void DrawShop(FurnaceWorkshopSnapshot s)
        {
            _shopHeader.text = "<color=#F2C14E>FORGE COINS  " + s.ForgeCoins.ToString("N0") + "</color>      FORGE RANK  " + s.Rank;
            for (int index = 0; index < _categoryLabels.Length; index++)
            {
                bool active = index == s.ShopCategory;
                _categoryLabels[index].text = (active ? "> " : string.Empty) + _categoryNames[index];
                _categoryLabels[index].color = active ? FurnaceRhythmPalette.SafetyOrange : FurnaceRhythmPalette.IndustrialCream;
            }

            for (int index = 0; index < _offerButtons.Length; index++)
            {
                bool exists = index < s.ShopOffers.Length;
                _offerButtons[index].gameObject.SetActive(exists);
                if (!exists)
                    continue;
                FurnaceWorkshopOfferView offer = s.ShopOffers[index];
                _offerLabels[index].text = (index == s.SelectedOffer ? "> " : string.Empty) + offer.Name.ToUpperInvariant() + "   ·   " + OfferState(offer);
                _offerLabels[index].color = offer.State == 0 || offer.State == 3 || offer.State == 4
                    ? (offer.Rarity >= 0 ? FurnaceForgeLook.RarityColor(offer.Rarity) : FurnaceRhythmPalette.IndustrialCream)
                    : FurnaceUi.Caption;
            }

            _shopPageText.text = "PAGE " + (s.ShopPage + 1) + " / " + s.ShopPageCount;
            _shopEmpty.gameObject.SetActive(s.ShopOffers.Length == 0);
            _shopEmpty.text = s.HasCharacter ? "NOTHING FOR SALE HERE" : "CHOOSE A SMITH FROM THE MAIN MENU TO SHOP";
            FurnaceWorkshopOfferView selected = s.SelectedOffer >= 0 && s.SelectedOffer < s.ShopOffers.Length ? s.ShopOffers[s.SelectedOffer] : null;
            _shopDetail.SetActive(selected != null);
            _shopStatus.text = s.Message;
            if (selected == null)
                return;

            bool hammer = s.ShopCategory == 2;
            _offerName.text = selected.Name.ToUpperInvariant();
            _offerName.color = selected.Rarity >= 0 ? FurnaceForgeLook.RarityColor(selected.Rarity) : FurnaceRhythmPalette.IndustrialCream;
            _offerKind.text = (selected.Rarity >= 0 ? Rarity(selected.Rarity) + "   ·   " : string.Empty) + _categoryNames[Mathf.Clamp(s.ShopCategory, 0, 3)];
            _offerKind.color = _offerName.color;
            _offerSwatch.color = ToColor(selected.Tint);
            _offerHead.gameObject.SetActive(hammer);
            _offerHead.color = ToColor(selected.SecondTint);
            string owned = selected.State == 3 ? (selected.Equipped ? "<color=#4FD1C5>EQUIPPED</color>" : "<color=#4FD1C5>OWNED</color>")
                : selected.State == 4 ? "<color=#4FD1C5>UNLOCKED</color>"
                : "PRICE  <color=#F2C14E>" + selected.Price.ToString("N0") + " FORGE COINS</color>";
            _offerText.text = selected.Description + "\n\n" + owned +
                              (s.ShopCategory <= 1 ? "\nYOU HAVE  " + selected.Held : string.Empty);
            bool canBuy = selected.State == 0 || selected.State == 1 || selected.State == 2;
            _buyButton.gameObject.SetActive(canBuy);
            _buyLabel.text = s.BuyConfirming ? "CONFIRM PURCHASE" : "BUY";
            _cancelBuy.SetActive(s.BuyConfirming);
            _equipHammer.SetActive(hammer && selected.State == 3 && !selected.Equipped);
            if (s.BuyConfirming)
                _shopStatus.text = "BUY " + selected.Name.ToUpperInvariant() + " FOR " + selected.Price.ToString("N0") + " FORGE COINS?";
        }

        private static string OfferState(FurnaceWorkshopOfferView offer)
        {
            switch (offer.State)
            {
                case 2: return "RANK " + offer.RequiredRank;
                case 3: return offer.Equipped ? "EQUIPPED" : "OWNED";
                case 4: return "UNLOCKED";
                default: return offer.Price.ToString("N0") + " COINS";
            }
        }

        private static string Storeroom(FurnaceWorkshopSnapshot s)
        {
            StringBuilder text = new StringBuilder("STOREROOM\n");
            foreach (FurnaceWorkshopItemView item in s.Materials)
                text.Append(ColorTag(item.Tint)).Append(item.Name.ToUpperInvariant()).Append("</color>  ×").Append(item.Count).Append("\n");
            return text.ToString();
        }

        private static string Rarity(int rarity) => FurnaceForgeLook.RarityName(rarity);

        private static string ColorTag(string tint) => "<color=" + (string.IsNullOrEmpty(tint) ? "#C6C8B5" : tint) + ">";

        private static Color ToColor(string tint)
        {
            return ColorUtility.TryParseHtmlString(tint, out Color color) ? color : FurnaceRhythmPalette.IndustrialCream;
        }

        // ---------------------------------------------------------------- Building

        private void Build()
        {
            _source = new FurnaceRhythmArtSource(_art, _legacySprite);
            GameObject canvasObject = new GameObject("Workshop Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform root = FurnaceUi.Stretch(FurnaceUi.Rect(canvasObject.transform, "Workshop Root"));

            BuildMine(root);
            BuildRecipes(root);
            BuildResult(root);
            BuildArmory(root);
            BuildShop(root);

            _craftLabel = FurnaceUi.Text(root, "Craft Label", string.Empty, 18f, FurnaceRhythmPalette.ElectricCyan);
            _craftLabel.characterSpacing = 3f;
            FurnaceUi.Place(_craftLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(1200f, 26f));
            _craftLabel.gameObject.SetActive(false);

            _built = true;
            EnterPage(FurnaceWorkshopPage.Closed);
        }

        private RectTransform Page(RectTransform root, string name, Vector2 size, string title, out GameObject page)
        {
            RectTransform panel = FurnaceUi.Panel(root, name, _source, FurnaceUi.Surface, out _);
            FurnaceUi.Center(panel, Vector2.zero, size);
            TextMeshProUGUI heading = FurnaceUi.Text(panel, "Title", title, 44f, FurnaceRhythmPalette.SafetyOrange);
            heading.characterSpacing = 8f;
            FurnaceUi.Place(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(size.x - 60f, 56f));
            page = panel.gameObject;
            return panel;
        }

        private Button Button(RectTransform parent, string label, Color accent, Vector2 position, FurnaceWorkshopCommand command, int argument, float width,
            out TextMeshProUGUI text)
        {
            return FurnaceForgeLook.BuildButton(parent, _source, label, accent, position, new Vector2(width, 64f),
                () => FurnaceWorkshopEventBus.Request(command, argument), out text);
        }

        private static TextMeshProUGUI Label(RectTransform parent, string name, Vector2 position, Vector2 size, float fontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        {
            TextMeshProUGUI text = FurnaceUi.Text(parent, name, string.Empty, fontSize, FurnaceRhythmPalette.IndustrialCream, alignment);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = true;
            text.lineSpacing = 12f;
            FurnaceUi.Center(text.rectTransform, position, size);
            return text;
        }

        private void Tabs(RectTransform panel, float y)
        {
            Color slate = FurnaceRhythmPalette.SlateMachinery;
            Button(panel, "MINE ROCKS", slate, new Vector2(-628f, y), FurnaceWorkshopCommand.ShowMine, 0, 290f, out _);
            Button(panel, "CRAFT A WEAPON", slate, new Vector2(-314f, y), FurnaceWorkshopCommand.ShowRecipes, 0, 290f, out _);
            Button(panel, "WEAPONS", slate, new Vector2(0f, y), FurnaceWorkshopCommand.ShowArmory, 0, 290f, out _);
            Button(panel, "SHOP", slate, new Vector2(314f, y), FurnaceWorkshopCommand.ShowShop, 0, 290f, out _);
            Button(panel, "BACK TO THE FORGE", slate, new Vector2(628f, y), FurnaceWorkshopCommand.Close, 0, 290f, out _);
        }

        private void BuildMine(RectTransform root)
        {
            RectTransform panel = Page(root, "Mine", new Vector2(1680f, 940f), "MINE ROCKS", out _minePage);
            Color slate = FurnaceRhythmPalette.SlateMachinery;

            TextMeshProUGUI pick = Label(panel, "Pick", new Vector2(-560f, 330f), new Vector2(460f, 30f), 18f);
            pick.color = FurnaceUi.Caption;
            pick.text = "CHOOSE A ROCK";
            _rockButtons = new Button[3];
            _rockLabels = new TextMeshProUGUI[3];
            for (int index = 0; index < 3; index++)
                _rockButtons[index] = Button(panel, "Rock " + index, slate, new Vector2(-560f, 270f - index * 80f), FurnaceWorkshopCommand.SelectRock, index,
                    460f, out _rockLabels[index]);
            _rockOdds = Label(panel, "Odds", new Vector2(-560f, -60f), new Vector2(460f, 200f), 17f);
            _rockOdds.color = FurnaceUi.Caption;

            _rockBody = FurnaceUi.Rect(panel, "Rock Body");
            FurnaceUi.Center(_rockBody, new Vector2(0f, 120f), new Vector2(300f, 300f));
            Image glow = FurnaceUi.Image(_rockBody, "Glow", _source.Glow, new Color(1f, 0.55f, 0.2f, 0.18f));
            FurnaceUi.Stretch(glow.rectTransform, -60f);
            _rockImage = FurnaceUi.Image(_rockBody, "Rock", _source.Chamfer, Color.gray, true, 0.6f);
            FurnaceUi.Center(_rockImage.rectTransform, Vector2.zero, new Vector2(260f, 230f));
            _rockImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 8f);
            _cracks = new Image[_crackCount];
            float[] angles = { 35f, -50f, 80f, -15f, 60f, -75f, 10f };
            Vector2[] spots = { new Vector2(-30f, 20f), new Vector2(40f, -10f), new Vector2(0f, 50f), new Vector2(-50f, -40f), new Vector2(60f, 50f),
                new Vector2(10f, -60f), new Vector2(-70f, 60f) };
            for (int index = 0; index < _crackCount; index++)
            {
                Image crack = FurnaceUi.Image(_rockImage.transform, "Crack " + index, null, new Color(0.08f, 0.05f, 0.04f, 0.9f));
                FurnaceUi.Center(crack.rectTransform, spots[index], new Vector2(110f - index * 6f, 6f));
                crack.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angles[index]);
                _cracks[index] = crack;
            }

            _revealGroup = FurnaceUi.Rect(panel, "Reveal").gameObject;
            FurnaceUi.Center((RectTransform)_revealGroup.transform, new Vector2(0f, 120f), new Vector2(560f, 320f));
            TextMeshProUGUI broke = FurnaceUi.Text(_revealGroup.transform, "Broke", "THE ROCK BREAKS OPEN", 30f, FurnaceRhythmPalette.SafetyOrange);
            FurnaceUi.Center(broke.rectTransform, new Vector2(0f, 120f), new Vector2(560f, 40f));
            _revealText = Label((RectTransform)_revealGroup.transform, "Drops", new Vector2(0f, -20f), new Vector2(520f, 220f), 26f,
                TextAlignmentOptions.Top);
            _revealGroup.SetActive(false);

            _strikeText = Label(panel, "Strikes", new Vector2(0f, -70f), new Vector2(500f, 34f), 22f, TextAlignmentOptions.Center);
            _strikeButton = Button(panel, "Strike", FurnaceRhythmPalette.SafetyOrange, new Vector2(0f, -150f), FurnaceWorkshopCommand.Strike, 0, 460f,
                out _strikeLabel);
            _mineMessage = Label(panel, "Message", new Vector2(0f, -250f), new Vector2(1400f, 34f), 19f, TextAlignmentOptions.Center);
            _mineMessage.color = FurnaceRhythmPalette.FactoryCoral;

            _storeroom = Label(panel, "Storeroom", new Vector2(600f, 100f), new Vector2(360f, 400f), 21f);
            TextMeshProUGUI hint = Label(panel, "Hint", new Vector2(0f, -310f), new Vector2(1400f, 30f), 16f, TextAlignmentOptions.Center);
            hint.color = FurnaceUi.Caption;
            hint.text = "EVERY FINISHED SHIFT EARNS MORE ROCKS.  DROPS ARE RANDOM; WHAT YOU FORGE FROM THEM IS UP TO YOUR RHYTHM.";
            Tabs(panel, -400f);
            _minePage.SetActive(false);
        }

        private void BuildRecipes(RectTransform root)
        {
            RectTransform panel = Page(root, "Recipes", new Vector2(1680f, 940f), "CRAFT A WEAPON", out _recipePage);
            Color slate = FurnaceRhythmPalette.SlateMachinery;
            _recipeButtonsUi = new Button[_recipeButtons];
            _recipeLabels = new TextMeshProUGUI[_recipeButtons];
            for (int index = 0; index < _recipeButtons; index++)
                _recipeButtonsUi[index] = Button(panel, "Recipe " + index, slate, new Vector2(-560f, 320f - index * 74f), FurnaceWorkshopCommand.SelectRecipe,
                    index, 460f, out _recipeLabels[index]);

            _recipeName = Label(panel, "Name", new Vector2(150f, 330f), new Vector2(760f, 50f), 38f);
            _recipeName.color = FurnaceRhythmPalette.SafetyOrange;
            _recipeType = Label(panel, "Type", new Vector2(150f, 280f), new Vector2(760f, 30f), 18f);
            _recipeType.color = FurnaceUi.Caption;
            _recipeNeeds = Label(panel, "Needs", new Vector2(150f, 150f), new Vector2(760f, 200f), 24f);
            _recipePreview = Label(panel, "Preview", new Vector2(150f, -10f), new Vector2(760f, 110f), 19f);
            _recipeStatus = Label(panel, "Status", new Vector2(150f, -110f), new Vector2(760f, 60f), 19f);
            _craftButton = Button(panel, "Craft", FurnaceRhythmPalette.SafetyOrange, new Vector2(30f, -200f), FurnaceWorkshopCommand.Craft, 0, 500f,
                out _craftButtonLabel);
            _cancelConfirm = Button(panel, "CANCEL", slate, new Vector2(400f, -200f), FurnaceWorkshopCommand.CancelConfirm, 0, 220f, out _).gameObject;
            _cancelConfirm.SetActive(false);
            _recipeStoreroom = Label(panel, "Storeroom", new Vector2(680f, 100f), new Vector2(240f, 420f), 19f);
            Tabs(panel, -400f);
            _recipePage.SetActive(false);
        }

        private void BuildArmory(RectTransform root)
        {
            RectTransform panel = Page(root, "Armory", new Vector2(1680f, 940f), "WEAPONS", out _armoryPage);
            Color slate = FurnaceRhythmPalette.SlateMachinery;
            _armoryHeader = Label(panel, "Header", new Vector2(0f, 340f), new Vector2(1500f, 34f), 22f, TextAlignmentOptions.Center);

            _armoryButtons = new Button[8];
            _armoryLabels = new TextMeshProUGUI[8];
            for (int index = 0; index < _armoryButtons.Length; index++)
            {
                _armoryButtons[index] = Button(panel, "Weapon " + index, slate, new Vector2(-420f, 270f - index * 70f), FurnaceWorkshopCommand.SelectWeapon,
                    index, 720f, out _armoryLabels[index]);
                _armoryLabels[index].fontSize = 18f;
                _armoryLabels[index].characterSpacing = 2f;
            }

            _armoryEmpty = Label(panel, "Empty", new Vector2(-420f, 200f), new Vector2(700f, 80f), 20f, TextAlignmentOptions.Center);
            _armoryEmpty.color = FurnaceUi.Caption;
            _armoryEmpty.text = "NO WEAPONS YET\nCRAFT ONE FROM YOUR MATERIALS";
            Button(panel, "PREV", slate, new Vector2(-690f, -300f), FurnaceWorkshopCommand.PreviousPage, 0, 180f, out _);
            Button(panel, "NEXT", slate, new Vector2(-150f, -300f), FurnaceWorkshopCommand.NextPage, 0, 180f, out _);
            Button(panel, "SORT", slate, new Vector2(-420f, -300f), FurnaceWorkshopCommand.CycleSort, 0, 260f, out _);
            _armoryPageText = Label(panel, "Page", new Vector2(-420f, -350f), new Vector2(720f, 28f), 16f, TextAlignmentOptions.Center);
            _armoryPageText.color = FurnaceUi.Caption;

            RectTransform detail = FurnaceUi.Rect(panel, "Detail");
            FurnaceUi.Center(detail, new Vector2(420f, 0f), new Vector2(700f, 800f));
            _armoryDetail = detail.gameObject;
            _armoryName = Label(detail, "Name", new Vector2(0f, 270f), new Vector2(680f, 50f), 34f, TextAlignmentOptions.Center);
            _armoryRarity = Label(detail, "Rarity", new Vector2(0f, 222f), new Vector2(680f, 30f), 19f, TextAlignmentOptions.Center);
            _armorySwatch = FurnaceUi.Image(detail, "Swatch", _source.Chamfer, Color.white, true, 1f);
            FurnaceUi.Center(_armorySwatch.rectTransform, new Vector2(0f, 185f), new Vector2(360f, 18f));
            _armoryStats = Label(detail, "Stats", new Vector2(0f, 60f), new Vector2(680f, 210f), 20f, TextAlignmentOptions.Top);
            _equipButton = Button(detail, "Equip", FurnaceRhythmPalette.ElectricCyan, new Vector2(-170f, -150f), FurnaceWorkshopCommand.ToggleEquip, 0, 300f,
                out _equipLabel);
            Button(detail, "Sell", FurnaceRhythmPalette.SafetyOrange, new Vector2(170f, -150f), FurnaceWorkshopCommand.Sell, 0, 300f, out _sellLabel);
            _cancelSell = Button(detail, "KEEP IT", slate, new Vector2(170f, -225f), FurnaceWorkshopCommand.CancelSell, 0, 300f, out _).gameObject;
            _armoryStatus = Label(panel, "Status", new Vector2(420f, -300f), new Vector2(700f, 60f), 18f, TextAlignmentOptions.Center);
            Tabs(panel, -400f);
            _armoryPage.SetActive(false);
        }

        private void BuildShop(RectTransform root)
        {
            RectTransform panel = Page(root, "Shop", new Vector2(1680f, 940f), "SHOP", out _shopPage);
            Color slate = FurnaceRhythmPalette.SlateMachinery;
            _shopHeader = Label(panel, "Header", new Vector2(0f, 340f), new Vector2(1500f, 34f), 22f, TextAlignmentOptions.Center);

            _categoryLabels = new TextMeshProUGUI[_categoryNames.Length];
            for (int index = 0; index < _categoryLabels.Length; index++)
            {
                Button(panel, _categoryNames[index], slate, new Vector2(-702f + index * 188f, 268f), FurnaceWorkshopCommand.ShopCategory, index, 176f,
                    out _categoryLabels[index]);
                _categoryLabels[index].fontSize = 18f;
            }

            _offerButtons = new Button[6];
            _offerLabels = new TextMeshProUGUI[6];
            for (int index = 0; index < _offerButtons.Length; index++)
            {
                _offerButtons[index] = Button(panel, "Offer " + index, slate, new Vector2(-420f, 185f - index * 70f), FurnaceWorkshopCommand.SelectOffer,
                    index, 720f, out _offerLabels[index]);
                _offerLabels[index].fontSize = 18f;
                _offerLabels[index].characterSpacing = 2f;
            }

            _shopEmpty = Label(panel, "Empty", new Vector2(-420f, 120f), new Vector2(700f, 80f), 20f, TextAlignmentOptions.Center);
            _shopEmpty.color = FurnaceUi.Caption;
            Button(panel, "PREV", slate, new Vector2(-600f, -300f), FurnaceWorkshopCommand.PreviousPage, 0, 180f, out _);
            Button(panel, "NEXT", slate, new Vector2(-240f, -300f), FurnaceWorkshopCommand.NextPage, 0, 180f, out _);
            _shopPageText = Label(panel, "Page", new Vector2(-420f, -300f), new Vector2(180f, 28f), 16f, TextAlignmentOptions.Center);
            _shopPageText.color = FurnaceUi.Caption;

            RectTransform detail = FurnaceUi.Rect(panel, "Detail");
            FurnaceUi.Center(detail, new Vector2(420f, 0f), new Vector2(700f, 800f));
            _shopDetail = detail.gameObject;
            _offerName = Label(detail, "Name", new Vector2(0f, 270f), new Vector2(680f, 50f), 34f, TextAlignmentOptions.Center);
            _offerKind = Label(detail, "Kind", new Vector2(0f, 222f), new Vector2(680f, 30f), 19f, TextAlignmentOptions.Center);
            _offerHead = FurnaceUi.Image(detail, "Hammer Head", _source.Chamfer, Color.white, true, 1f);
            FurnaceUi.Center(_offerHead.rectTransform, new Vector2(-200f, 185f), new Vector2(60f, 60f));
            _offerSwatch = FurnaceUi.Image(detail, "Swatch", _source.Chamfer, Color.white, true, 1f);
            FurnaceUi.Center(_offerSwatch.rectTransform, new Vector2(0f, 185f), new Vector2(300f, 18f));
            _offerText = Label(detail, "Text", new Vector2(0f, 40f), new Vector2(680f, 230f), 20f, TextAlignmentOptions.Top);
            _buyButton = Button(detail, "Buy", FurnaceRhythmPalette.SafetyOrange, new Vector2(170f, -150f), FurnaceWorkshopCommand.Buy, 0, 300f, out _buyLabel);
            _equipHammer = Button(detail, "EQUIP HAMMER", FurnaceRhythmPalette.ElectricCyan, new Vector2(-170f, -150f), FurnaceWorkshopCommand.EquipHammer, 0,
                300f, out _).gameObject;
            _cancelBuy = Button(detail, "NOT NOW", slate, new Vector2(170f, -225f), FurnaceWorkshopCommand.CancelBuy, 0, 300f, out _).gameObject;
            _shopStatus = Label(panel, "Status", new Vector2(420f, -300f), new Vector2(700f, 60f), 18f, TextAlignmentOptions.Center);
            Tabs(panel, -400f);
            _shopPage.SetActive(false);
        }

        private void BuildResult(RectTransform root)
        {
            RectTransform panel = Page(root, "Craft Result", new Vector2(1100f, 760f), string.Empty, out _resultPage);
            _resultTitle = Label(panel, "Title", new Vector2(0f, 320f), new Vector2(1000f, 56f), 44f, TextAlignmentOptions.Center);
            _resultTitle.color = FurnaceRhythmPalette.SafetyOrange;
            _resultSwatch = FurnaceUi.Image(panel, "Swatch", _source.Chamfer, Color.white, true, 1f);
            FurnaceUi.Center(_resultSwatch.rectTransform, new Vector2(0f, 190f), new Vector2(420f, 26f));
            _resultName = Label(panel, "Name", new Vector2(0f, 120f), new Vector2(1000f, 60f), 46f, TextAlignmentOptions.Center);
            _resultRarity = Label(panel, "Rarity", new Vector2(0f, 60f), new Vector2(1000f, 34f), 22f, TextAlignmentOptions.Center);
            _resultStats = Label(panel, "Stats", new Vector2(0f, -50f), new Vector2(1000f, 140f), 24f, TextAlignmentOptions.Top);
            _resultDetail = Label(panel, "Detail", new Vector2(0f, -170f), new Vector2(1000f, 70f), 19f, TextAlignmentOptions.Top);
            _resultDetail.color = FurnaceUi.Caption;
            _resultButton = Button(panel, "COLLECT", FurnaceRhythmPalette.SafetyOrange, new Vector2(0f, -300f), FurnaceWorkshopCommand.AcknowledgeResult, 0,
                420f, out _);
            _resultPage.SetActive(false);
        }
    }
}
