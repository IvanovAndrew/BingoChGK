namespace Bingo.Domain;

public record UserId(long Value)
{
    public bool IsChat => Value < 0;
};

public record BingoId(int Id)
{
    public static readonly BingoId NotFound = new BingoId(-1);
};

public class BingoWord
{
    public string Text { get; private init; }

    public static BingoWord Create(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidBingoNameException("Missing bingo text");
        
        if (text.StartsWith("/"))
            throw new InvalidBingoNameException("Bingo can not start with /");

        return new BingoWord() { Text = text.Trim() };
    }

    public override bool Equals(object? obj)
    {
        var other = obj as BingoWord;
        if (ReferenceEquals(other, null)) return false;
        
        return Text.Trim('"').Equals(other.Text.Trim('"'));
    }
    
    public override int GetHashCode() => Text.Trim('"').GetHashCode();

    public static bool operator ==(BingoWord one, BingoWord two)
    {
        return one.Equals(two);
    }

    public static bool operator !=(BingoWord one, BingoWord two)
    {
        return !(one == two);
    }

    public override string ToString() => Text;
}

public record QuestionId(int Id);