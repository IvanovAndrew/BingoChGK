namespace Bingo.Domain;

public class BingoSynonym : ValueObject<BingoSynonym>
{
    public BingoWord Word { get; init; }
    public SearchQuery? SearchQuery { get; init; }
    
    public SearchQuery EffectiveQuery => SearchQuery ?? SearchQuery.FromBingoWord(Word);
    protected override bool EqualsCore(BingoSynonym other)
    {
        return Word.Equals(other.Word);
    }

    protected override int GetHashCodeCore()
    {
        return HashCode.Combine(Word);
    }
}