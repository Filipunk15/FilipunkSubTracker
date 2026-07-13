using Microsoft.Extensions.Localization;
using SubTrackerPro.Server.Resources;

namespace SubTrackerPro.Tests.TestSupport;

/// <summary>
/// Returns the resource key itself as the value, so assertions can key off
/// the same string constants the controllers use without depending on .resx content.
/// </summary>
public class FakeStringLocalizer : IStringLocalizer<SharedResources>
{
    public LocalizedString this[string name] => new(name, name);

    public LocalizedString this[string name, params object[] arguments] =>
        new(name, string.Format(name, arguments));

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        Enumerable.Empty<LocalizedString>();
}
