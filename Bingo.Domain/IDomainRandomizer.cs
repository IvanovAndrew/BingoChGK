namespace Bingo.Domain;

public interface IDomainRandomizer
{
    T Next<T>(IReadOnlyList<T> items);
}

