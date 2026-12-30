using System.Linq;
using Xunit;

namespace ChestOrganizerPerish.Tests;

public class ManualOrderTests {
    private static string[] Split(string s) => s.Select(x => x.ToString()).ToArray();
    private static string Merge(string saved, string current) => string.Concat(ManualOrder.Merge(Split(saved), Split(current)));

    // Ranks by letter.
    private static string Arrange(string saved, string items) 
        => string.Concat(ManualOrder.Arrange(Split(saved), Split(items), x => x,
            (others, added) => others.TakeWhile(x => string.CompareOrdinal(x, added) <= 0).Count()));

    [Theory]
    [InlineData("", "cab", "cab")]
    [InlineData("abc", "cab", "cab")]
    [InlineData("axbyc", "cba", "cxbya")]    // x and y are not open
    [InlineData("xaby", "bna", "xbnay")]     // n is new
    [InlineData("xaby", "nab", "xnaby")]
    [InlineData("xy", "ba", "xyba")]         // Another place entirely
    public void Merge_KeepsCurrentOrder_AndPlaceOfOthers(string saved, string current, string expected) {
        Assert.Equal(expected, Merge(saved, current));
    }

    [Theory]
    [InlineData("", "cab", "abc")]
    [InlineData("cab", "abc", "cab")]
    [InlineData("cxab", "bca", "cab")]
    [InlineData("db", "bcad", "acdb")]       // a and c have never been arranged
    public void Arrange_UsesSavedOrder_AndRankForTheRest(string saved, string items, string expected) {
        Assert.Equal(expected, Arrange(saved, items));
    }

    [Fact]
    public void Arrange_AddingOneAtATime_EndsInTheSavedOrder() {
        string open = "";
        foreach (char x in "abcde") open = Arrange("ecadb", open + x);
        Assert.Equal("ecadb", open);
    }
}
