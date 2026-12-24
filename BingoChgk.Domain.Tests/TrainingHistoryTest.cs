using Bingo.Domain;

namespace BingoChgk.Domain.Tests;

public class TrainingHistoryTest
{
    [Fact]
    public void When_Bingo_Marked_As_Seen_It_Is_Not_Available()
    {
        var today = new DateOnly(2026, 3, 12);

        var trainingHistory = TrainingHistoryFactory.CreateBingoHistory();
        trainingHistory.MarkAsSeen(new BingoId(1), today);
        
        Assert.False(trainingHistory.IsAvailable(new BingoId(1), today));
    }
    
    [Fact]
    public void When_Bingo_Has_Not_Been_Revisited_More_Than_Seven_Days_It_Is_Available()
    {
        var today = new DateOnly(2026, 3, 12);
        var weekAgo = today.AddDays(-7);

        var trainingHistory = TrainingHistoryFactory.CreateBingoHistory();
        trainingHistory.MarkAsSeen(new BingoId(1), weekAgo);
        
        Assert.True(trainingHistory.IsAvailable(new BingoId(1), today));
    }
    
    [Fact]
    public void New_Bingos_Are_Always_Available()
    {
        var today = new DateOnly(2026, 3, 12);

        var trainingHistory = TrainingHistoryFactory.CreateBingoHistory();
        
        Assert.True(trainingHistory.IsAvailable(new BingoId(1), today));
    }
}