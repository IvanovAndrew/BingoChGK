namespace Bingo.Domain;

public static class TrainingHistoryFactory
{
    public const int Bingo_IntervalDays = 3; 
    public const int Question_IntervalDays = 1; 
    
    public static TrainingHistory<BingoId> CreateBingoHistory(IReadOnlyDictionary<BingoId, DateOnly>? history = null)
    {
        var training = new TrainingHistory<BingoId>(Bingo_IntervalDays);

        foreach (var (id, date) in history?? new Dictionary<BingoId, DateOnly>())
        {
            training.MarkAsSeen(id, date);
        }
        
        return training;
    }

    public static TrainingHistory<QuestionId> CreateQuestionHistory()
    {
        return new TrainingHistory<QuestionId>(Question_IntervalDays);
    }
}

public class TrainingHistory<T>(int intervalDays)
{
    private readonly Dictionary<T, DateOnly> _history = new();

    public bool IsAvailable(T id, DateOnly now)
    {
        return !_history.TryGetValue(id, out var lastDate) 
               || (now.DayNumber - lastDate.DayNumber) >= intervalDays;
    }

    public void MarkAsSeen(T id, DateOnly now) => _history[id] = now;

    public IReadOnlyList<T> LastShown(DateOnly now)
    {
        return _history.Where(x => x.Value == now).Select(x => x.Key).ToList();
    }
    
    public void Reset() => _history.Clear();
}