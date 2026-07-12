using Microsoft.Extensions.Localization;
using SubTrackerPro.Resources;

namespace SubTrackerPro.Tests.TestSupport;

/// <summary>
/// Client-side counterpart of FakeStringLocalizer (SubTrackerPro.Resources.SharedResources
/// lives in the Blazor client project, separate from the server's SharedResources type).
/// </summary>
public class FakeClientStringLocalizer : IStringLocalizer<SharedResources>
{
    public LocalizedString this[string name] => new(name, name);

    public LocalizedString this[string name, params object[] arguments] =>
        new(name, string.Format(name, arguments));

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        Enumerable.Empty<LocalizedString>();
}
