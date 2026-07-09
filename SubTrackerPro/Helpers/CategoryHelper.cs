using Microsoft.Extensions.Localization;
using SubTrackerPro.Resources;

namespace SubTrackerPro.Helpers;

public static class CategoryHelper
{
    public static readonly List<string> AllCategories = new()
    {
        "Streaming", "Software", "Cloud", "Gaming", "Hudba", "Zprávy", "Fitness", "Ostatní"
    };

    public static string Label(string category, IStringLocalizer<SharedResources> loc) => category switch
    {
        "Streaming" => loc["CategoryStreaming"],
        "Software" => loc["CategorySoftware"],
        "Cloud" => loc["CategoryCloud"],
        "Gaming" => loc["CategoryGaming"],
        "Hudba" => loc["CategoryMusic"],
        "Zprávy" => loc["CategoryNews"],
        "Fitness" => loc["CategoryFitness"],
        "Ostatní" => loc["CategoryOther"],
        _ => category
    };
}