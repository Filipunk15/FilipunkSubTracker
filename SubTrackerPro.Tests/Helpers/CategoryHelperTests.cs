using SubTrackerPro.Helpers;
using SubTrackerPro.Tests.TestSupport;
using Xunit;

namespace SubTrackerPro.Tests.Helpers;

public class CategoryHelperTests
{
    private readonly FakeClientStringLocalizer _loc = new();

    [Theory]
    [InlineData("Streaming", "CategoryStreaming")]
    [InlineData("Software", "CategorySoftware")]
    [InlineData("Cloud", "CategoryCloud")]
    [InlineData("Gaming", "CategoryGaming")]
    [InlineData("Hudba", "CategoryMusic")]
    [InlineData("Zprávy", "CategoryNews")]
    [InlineData("Fitness", "CategoryFitness")]
    [InlineData("Ostatní", "CategoryOther")]
    public void Label_KnownCategory_ReturnsMatchingResourceKey(string category, string expectedKey)
    {
        var result = CategoryHelper.Label(category, _loc);

        Assert.Equal(expectedKey, result);
    }

    [Fact]
    public void Label_UnknownCategory_ReturnsCategoryUnchanged()
    {
        var result = CategoryHelper.Label("SomeCustomCategory", _loc);

        Assert.Equal("SomeCustomCategory", result);
    }

    [Fact]
    public void AllCategories_ContainsEachCategoryExactlyOnce()
    {
        var distinct = CategoryHelper.AllCategories.Distinct().ToList();

        Assert.Equal(CategoryHelper.AllCategories.Count, distinct.Count);
    }

    [Fact]
    public void AllCategories_EveryEntryHasALabelMapping()
    {
        foreach (var category in CategoryHelper.AllCategories)
        {
            var label = CategoryHelper.Label(category, _loc);
            Assert.NotEqual(category, label); // every known category should map to a resource key, not fall through
        }
    }
}
