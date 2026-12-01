using FurnaceRhythm.Config;
using FurnaceRhythm.EditorTools;
using UnityEditor;

public static class RaceBuild
{
    public static string Catalog()
    {
        FurnaceRaceCatalog catalog = FurnaceRaceAssetBuilder.EnsureAssets();
        string report = "races=" + catalog.Races.Length + ";";
        foreach (FurnaceRaceAsset race in catalog.Races)
            report += " " + race.RaceId + (race.Portrait != null ? "+p" : "-p");
        return report;
    }

}
