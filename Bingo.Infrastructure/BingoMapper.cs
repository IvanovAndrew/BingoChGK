using Bingo.Domain;
using Bingo.Infrastructure.Database;

namespace Bingo.Infrastructure;

public static class BingoMapper
{
    public static Domain.Bingo ToDomain(BingoDb bingoDb, List<QuestionId> questions)
    {
        var bingo = Domain.Bingo.Create(new BingoId(bingoDb.Id), BingoWord.Create(bingoDb.Bingo), questions: questions);
        bingo.Url(bingoDb.InstantViewUrl);
        bingo.OverrideSearchQuery(SearchQuery.FromString(bingoDb.SearchQuery));
        
        return bingo;
    }

    public static BingoDb ToDbModel(Domain.Bingo bingo)
    {
        return new BingoDb()
        {
            Id = bingo.Id,
            Bingo = bingo.Word.Text,
            InstantViewUrl = bingo.InstantViewUrl?.ToString(),
            SearchQuery = bingo.SearchQuery?.Query
        };
    }
}

public static class BingoSynonymMapper
{
    public static BingoSynonym ToDomain(BingoSynonymDb bingoSynonymDb)
    {
        return new BingoSynonym
        {
            Word = BingoWord.Create(bingoSynonymDb.Synonym),
            SearchQuery = SearchQuery.FromString(bingoSynonymDb.SearchQuery)
        };
    }
    
    public static BingoSynonymDb ToDbModel(BingoId bingoId, BingoSynonym bingoSynonym)
    {
        return new BingoSynonymDb()
        {
            BingoId = bingoId.Id,
            Synonym = bingoSynonym.Word.Text,
            SearchQuery = bingoSynonym.SearchQuery?.Query
        };
    }
}