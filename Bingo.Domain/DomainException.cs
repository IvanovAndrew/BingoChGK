namespace Bingo.Domain;

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {}
}

public class InvalidBingoNameException : DomainException
{
    public InvalidBingoNameException(string message) : base(message)
    {
        
    }
}

public class InvalidQueryException : DomainException
{
    public InvalidQueryException(string message) : base(message)
    {

    }
}