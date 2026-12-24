namespace Bingo.Domain;

public class DomainRandomizer : IDomainRandomizer
{
    public T Next<T>(IReadOnlyList<T> items)
    {
        return Randomizer.GetRandomElement(items);
    }
}

internal static class Randomizer
{
    private static readonly Random Random = new();
    
    public static T GetRandomElement<T>(IReadOnlyList<T> items)
    {
        var index = Random.Next(0, items.Count);
        return items[index];
    }
}