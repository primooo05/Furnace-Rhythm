using UnityEngine;

namespace FurnaceRhythm.Behaviors
{
    /// <summary>Where the forge scene should open when it is reached from another scene, for example the main menu's SHOP.</summary>
    public enum FurnaceForgeEntryPage
    {
        /// <summary>The forge's own idle screen.</summary>
        Forge = 0,
        /// <summary>The workshop shop.</summary>
        Shop = 1
    }

    /// <summary>
    /// Carries a one-time "open this page" request across a scene load. The requester sets it before loading the forge; the forge takes
    /// it once on start. It holds no player data.
    /// </summary>
    public static class FurnaceForgeEntry
    {
        private static FurnaceForgeEntryPage _pending;

        /// <summary>Requests a page for the next forge visit.</summary>
        /// <param name="page">Page.</param>
        public static void Request(FurnaceForgeEntryPage page) => _pending = page;

        /// <summary>Takes the pending request, leaving none.</summary>
        /// <returns>The requested page, or <see cref="FurnaceForgeEntryPage.Forge"/>.</returns>
        public static FurnaceForgeEntryPage Take()
        {
            FurnaceForgeEntryPage page = _pending;
            _pending = FurnaceForgeEntryPage.Forge;
            return page;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState() => _pending = FurnaceForgeEntryPage.Forge;
    }
}
