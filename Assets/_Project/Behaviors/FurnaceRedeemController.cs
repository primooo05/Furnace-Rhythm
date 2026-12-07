using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;
using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>
    /// Checks redeem codes typed on the main menu. The domain service grants the reward and marks the code used in one step; this
    /// controller saves the account and publishes the outcome for the view. Rewards go to the active smith.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FurnaceRedeemController : MonoBehaviour
    {
        private FurnaceRedeemCatalog _codes;

        private void Awake()
        {
            _codes = FurnaceDefaultWorkshop.CreateRedeemCodes(FurnaceDefaultWorkshop.CreateHammers());
        }

        private void OnEnable()
        {
            FurnaceMenuEventBus.RedeemRequested += OnRedeemRequested;
        }

        private void OnDisable()
        {
            FurnaceMenuEventBus.RedeemRequested -= OnRedeemRequested;
        }

        private void Start()
        {
            FurnaceCharacter smith = ActiveSmith();
            FurnaceMenuEventBus.PublishRedeem(new FurnaceRedeemSnapshot
            {
                TargetName = smith != null ? smith.Name : string.Empty,
                Headline = "ENTER A CODE",
                Detail = smith != null
                    ? "Rewards go to " + smith.Name + ". Each code works once per smith."
                    : "Awaken a smith first: codes reward the active smith.",
            });
        }

        private void OnRedeemRequested(string input)
        {
            FurnaceCharacter smith = ActiveSmith();
            FurnaceRedeemStatus status = FurnaceRedeem.Redeem(smith, _codes, input, out FurnaceRedeemResult result);
            FurnaceRedeemSnapshot snapshot = new FurnaceRedeemSnapshot
            {
                Attempted = true,
                Success = status == FurnaceRedeemStatus.Redeemed,
                TargetName = smith != null ? smith.Name : string.Empty,
            };

            string name = smith != null ? smith.Name.ToUpperInvariant() : string.Empty;
            switch (status)
            {
                case FurnaceRedeemStatus.Redeemed:
                    bool saved = FurnacePlayerStore.Save();
                    Describe(result, smith, snapshot);
                    if (!saved)
                        snapshot.Detail += "\n<color=#FF8A80>The save could not be written; it will be retried on the next save.</color>";
                    break;
                case FurnaceRedeemStatus.Empty:
                    snapshot.Headline = "TYPE A CODE FIRST";
                    snapshot.Detail = "Codes ignore case, spaces and dashes.";
                    break;
                case FurnaceRedeemStatus.NoCharacter:
                    snapshot.Headline = "AWAKEN A SMITH FIRST";
                    snapshot.Detail = "Codes reward the active smith. Press PLAY or PROFILE to create one.";
                    break;
                case FurnaceRedeemStatus.Invalid:
                    snapshot.Headline = "THAT CODE ISN'T RECOGNIZED";
                    snapshot.Detail = "Check the spelling and try again.";
                    break;
                case FurnaceRedeemStatus.AlreadyRedeemed:
                    snapshot.Headline = name + " ALREADY USED THIS CODE";
                    snapshot.Detail = "Each code works once per smith.";
                    break;
                case FurnaceRedeemStatus.AlreadyOwned:
                    snapshot.Headline = name + " ALREADY OWNS THIS";
                    snapshot.Detail = "Nothing new to unlock; the code was not used up.";
                    break;
                case FurnaceRedeemStatus.WalletFull:
                    snapshot.Headline = "THE WALLET IS FULL";
                    snapshot.Detail = "Spend some Forge Coins first; the code was not used up.";
                    break;
            }

            FurnaceMenuEventBus.RequestCue(snapshot.Success ? FurnaceUiCue.Ignite : FurnaceUiCue.Back);
            FurnaceMenuEventBus.PublishRedeem(snapshot);
            if (snapshot.Success)
                FurnaceMenuSmith.Publish();
        }

        private static void Describe(FurnaceRedeemResult result, FurnaceCharacter smith, FurnaceRedeemSnapshot snapshot)
        {
            switch (result.Kind)
            {
                case FurnaceRedeemRewardKind.Coins:
                    snapshot.Headline = "+" + result.Coins.ToString("N0") + " FORGE COINS";
                    snapshot.Detail = "Added to " + smith.Name + "'s wallet. Balance: " + smith.Wallet.ForgeCoins.ToString("N0") + ".";
                    snapshot.AccentColor = "#F2C14E";
                    break;
                case FurnaceRedeemRewardKind.Hammer:
                    FurnaceHammerDefinition hammer = result.Hammers[0];
                    snapshot.Headline = hammer.DisplayName.ToUpperInvariant() + " UNLOCKED";
                    snapshot.Detail = hammer.Rarity.ToString().ToUpperInvariant() + " · " + hammer.Effect +
                                      ". Equip it from the forge SHOP, Hammers tab.";
                    snapshot.AccentColor = hammer.SparkColor;
                    break;
                default:
                    snapshot.Headline = "ALL HAMMERS UNLOCKED";
                    string names = string.Empty;
                    foreach (FurnaceHammerDefinition granted in result.Hammers)
                        names += (names.Length > 0 ? ", " : string.Empty) + granted.DisplayName;
                    snapshot.Detail = result.Hammers.Count + " new: " + names + ".";
                    snapshot.AccentColor = "#FF1F3D";
                    break;
            }
        }

        private static FurnaceCharacter ActiveSmith()
        {
            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            return account != null ? account.ActiveCharacter : null;
        }
    }
}
