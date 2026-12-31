namespace Bingo.Domain;

public class SearchQuery : ValueObject<SearchQuery>
{
    internal static readonly SearchQuery Empty = new SearchQuery("");
    public string Query { get; }
    private SearchQuery(string query) => Query = query;

    public static SearchQuery? FromString(string? text, bool exactText = false)
    {
        var query = text?.Trim();
        if (string.IsNullOrWhiteSpace(query))
            return null;
        
        if (query.StartsWith("/"))
            throw new InvalidQueryException("Query can not start with /");

        if (exactText || query.Length <= 4 && query.All(char.IsLetterOrDigit))
        {
            query = $"\"{query}\"";
        }

        return new SearchQuery(query);
    }
    
    // Without the exact-form quoting of short words: the caller filters the results itself
    public static SearchQuery Inflected(string text) =>
        new(text.Contains(' ') ? $"\"{text}\"" : text);

    public static SearchQuery FromBingoWord(BingoWord bingoWord) => FromString(bingoWord.Text)!;

    public override bool Equals(object? obj)
    {
        var other = obj as SearchQuery;
        if (ReferenceEquals(other, null)) return false;
        
        return Query.Equals(other.Query);
    }
    
    public override int GetHashCode() => Query.GetHashCode();
    protected override bool EqualsCore(SearchQuery other)
    {
        return Query.Equals(other.Query);
    }

    protected override int GetHashCodeCore()
    {
        return HashCode.Combine(Query);
    }

    public static bool operator ==(SearchQuery one, SearchQuery two)
    {
        if (ReferenceEquals(one, null) && ReferenceEquals(two, null))
            return true;
        
        if (ReferenceEquals(one, null) || ReferenceEquals(two, null))
            return false;
        
        return one.Equals(two);
    }

    public static bool operator !=(SearchQuery one, SearchQuery two)
    {
        return !(one == two);
    }

    public override string ToString() => Query;
}