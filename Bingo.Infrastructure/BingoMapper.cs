using Bingo.Domain;
using Bingo.Infrastructure.Database;

namespace Bingo.Infrastructure;

public static class BingoMapper
{
    public static Domain.Bingo ToDomain(BingoDb bingoDb, List<QuestionId> questions)
    {
        var bingo = Domain.Bingo.Create(new BingoId(bingoDb.Id), BingoWord.Create(bingoDb.Bingo), questions: questions);
        bingo.Url(bingoDb.InstantViewUrl);
        
        return bingo;
    }

    public static BingoDb ToDbModel(Domain.Bingo bingo)
    {
        return new BingoDb()
        {
            Id = bingo.Id,
            Bingo = bingo.Word.Text,
            InstantViewUrl = bingo.InstantViewUrl?.ToString()
        };
    }
}