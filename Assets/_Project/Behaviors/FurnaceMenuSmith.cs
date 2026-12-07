using FurnaceRhythm.Domain;
using FurnaceRhythm.Events;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>Publishes the active smith's summary for the main menu. Read-only: it never changes player data.</summary>
    public static class FurnaceMenuSmith
    {
        private static readonly FurnaceHammerCatalog Hammers = FurnaceDefaultWorkshop.CreateHammers();

        /// <summary>Publishes the current active smith, or "no smith".</summary>
        public static void Publish()
        {
            FurnacePlayerAccount account = FurnacePlayerStore.Account;
            FurnaceCharacter smith = account != null ? account.ActiveCharacter : null;
            FurnaceMenuEventBus.PublishSmith(smith == null
                ? new FurnaceMenuSmithSnapshot()
                : new FurnaceMenuSmithSnapshot
                {
                    HasSmith = true,
                    Name = smith.Name,
                    Rank = smith.Progression.Rank,
                    ForgeCoins = smith.Wallet.ForgeCoins,
                    HammerColor = Hammers.EquippedOf(smith).SparkColor,
                });
        }
    }
}
