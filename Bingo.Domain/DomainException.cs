namespace Bingo.Domain;

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {}
}

public class WrongBingoNameException : DomainException
{
    public WrongBingoNameException(string message) : base(message)
    {
        
    }
}