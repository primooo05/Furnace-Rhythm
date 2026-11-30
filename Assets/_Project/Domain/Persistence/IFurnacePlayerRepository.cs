namespace FurnaceRhythm.Domain
{
    /// <summary>Stores the player's account (slots, characters, pending awakening) without tying rules to a storage mechanism.</summary>
    public interface IFurnacePlayerRepository
    {
        /// <summary>Reads the stored account.</summary>
        /// <param name="status">What happened while loading.</param>
        /// <returns>The validated account, or null when no save exists or it could not be read.</returns>
        FurnacePlayerAccount Load(out FurnacePlayerLoadStatus status);

        /// <summary>Persists the account so that a crash during the write cannot corrupt the previous save.</summary>
        /// <param name="account">The account to store.</param>
        /// <returns>True when the save was written.</returns>
        bool Save(FurnacePlayerAccount account);
    }
}
