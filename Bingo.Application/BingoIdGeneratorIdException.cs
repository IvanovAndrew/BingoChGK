namespace Bingo.Application;

public class BingoIdGeneratorIdException : Exception
{
    public BingoIdGeneratorIdException() : base("Couldn't load bingos")
    {
    }
}