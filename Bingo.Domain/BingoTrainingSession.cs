namespace Bingo.Domain;

public class BingoTrainingSession : AggregateRoot
{
    public User User { get; }
    public TrainingHistory<BingoId> History { get; }

    public BingoTrainingSession(User user, TrainingHistory<BingoId> history)
    {
        User = user;
        History = history;
    }
    
    public Bingo? GetRandomBingo(IReadOnlyList<Bingo> allBingos, DateOnly today)
    {
        var available = allBingos
            .Where(b => History.IsAvailable(b.BingoId, today))
            .ToList();

        if (!available.Any()) return null;

        var chosen = Randomizer.GetRandomElement(available);
        History.MarkAsSeen(chosen.BingoId, today);
        
        return chosen;
    }
}