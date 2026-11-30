namespace FurnaceRhythm.Domain
{
    /// <summary>Stores player settings without tying the rules to a particular save mechanism.</summary>
    public interface IFurnaceSettingsRepository
    {
        /// <summary>Reads stored settings, falling back to safe defaults for missing or corrupt data.</summary>
        /// <returns>Validated settings.</returns>
        FurnaceSettings Load();

        /// <summary>Persists settings.</summary>
        /// <param name="settings">Validated settings to store.</param>
        void Save(FurnaceSettings settings);
    }
}
