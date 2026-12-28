namespace Bingo.Domain.Tests;

public class SearchQueryTest
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyTextGivesNull(string? text)
    {
        var query = SearchQuery.FromString(text);

        Assert.True(query is null);
    }

    [Theory]
    [InlineData("Ли", "\"Ли\"")]
    [InlineData("Ипр", "\"Ипр\"")]
    [InlineData("1984", "\"1984\"")]
    [InlineData("  Ипр  ", "\"Ипр\"")]
    public void ShortSingleWordIsQuoted(string text, string expected)
    {
        Assert.Equal(expected, SearchQuery.FromString(text)!.Query);
    }

    [Theory]
    [InlineData("Ходор")]                  // longer than 4 characters
    [InlineData("год*")]                   // wildcard
    [InlineData("я|ты")]                   // OR
    [InlineData("-Ли")]                    // exclusion
    [InlineData("Ли~1")]                   // fuzziness
    [InlineData("я он")]                   // two words
    [InlineData("\"Ли\"")]                 // already quoted
    [InlineData("год* \"без лета\"")]
    public void OtherQueriesStayUnchanged(string text)
    {
        Assert.Equal(text, SearchQuery.FromString(text)!.Query);
    }

    [Theory]
    [InlineData("/add")]
    [InlineData("  /add")]
    public void QueryStartingWithSlashIsRejected(string text)
    {
        Assert.Throws<InvalidQueryException>(() => SearchQuery.FromString(text));
    }

    [Fact]
    public void FromBingoWordAppliesTheSameRules()
    {
        var query = SearchQuery.FromBingoWord(BingoWord.Create("Ипр"));

        Assert.Equal("\"Ипр\"", query.ToString());
    }

    [Fact]
    public void QueriesWithTheSameTextAreEqual()
    {
        var one = SearchQuery.FromString("Ходор")!;
        var two = SearchQuery.FromString(" Ходор ")!;

        Assert.True(one == two);
        Assert.False(one != two);
        Assert.True(one.Equals(two));
        Assert.Equal(one.GetHashCode(), two.GetHashCode());
    }

    [Fact]
    public void QueriesWithDifferentTextAreNotEqual()
    {
        var one = SearchQuery.FromString("Ходор")!;
        var two = SearchQuery.FromString("Бран Старк")!;

        Assert.False(one == two);
        Assert.True(one != two);
    }

    // Assert.True/False on purpose: the operators themselves are under test
    [Fact]
    public void NullEqualsNull()
    {
        SearchQuery? one = null;
        SearchQuery? two = null;

        Assert.True(one == null);
        Assert.False(one != null);
        Assert.True(one == two);
    }

    [Fact]
    public void QueryIsNotEqualToNull()
    {
        var query = SearchQuery.FromString("Ходор");

        Assert.False(query == null);
        Assert.False(null == query);
        Assert.True(query != null);
        Assert.False(query!.Equals(null));
    }
}