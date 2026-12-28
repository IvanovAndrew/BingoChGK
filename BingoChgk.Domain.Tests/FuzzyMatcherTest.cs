using Bingo.Domain;

namespace BingoChgk.Domain.Tests;

public class FuzzyMatcherTest
{
    [Theory]
    [InlineData("кицунэ")]
    [InlineData("кицуен")]
    [InlineData("Кицуне")]
    [InlineData("кицне")]
    public void FindsWordWithTypo(string query)
    {
        var result = FuzzyMatcher.FindClosest(query, [(new BingoId(1), "кицуне"), (new BingoId(2), "год без лета")]);

        Assert.Equal(1, Assert.Single(result).Id);
    }

    [Fact]
    public void IgnoresUnrelatedWords()
    {
        Assert.Empty(FuzzyMatcher.FindClosest("самурай", [(new BingoId(1), "кицуне")]));
    }
}
