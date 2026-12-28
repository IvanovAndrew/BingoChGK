using Bingo.Application;
using Bingo.Domain;
using Bingo.Infrastructure.Database;
using Microsoft.Extensions.Logging;
using Supabase;

namespace Bingo.Infrastructure;

public class BingoRepository(Client db, IUnitOfWork unitOfWork, ILogger<BingoRepository> logger) : IBingoRepository
{
    // Questions are intentionally not loaded here: the list is used only to pick or find a bingo
    public async Task<IReadOnlyList<Domain.Bingo>> GetAllBingos(CancellationToken cancellationToken = default)
    {
        var response = await db.From<BingoDb>().Get(cancellationToken);
        return response.Models.Select(b => BingoMapper.ToDomain(b, [])).ToList();
    }

    public async Task<Domain.Bingo?> GetBingoByID(BingoId bingoId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Repository: getting bingo by id {BingoId}", bingoId.Id);
        var id = bingoId.Id;
        var response = await db.From<BingoDb>().Where(b => b.Id == id).Get(cancellationToken);
        return response.Model is null ? null : await Load(response.Model, cancellationToken);
    }

    public async Task<Domain.Bingo?> GetBingoByText(string bingo, CancellationToken cancellationToken = default)
    {
        var response = await db.From<BingoDb>().Where(b => b.Bingo == bingo).Get(cancellationToken);
        if (response.Model is not null)
            return await Load(response.Model, cancellationToken);

        var synonym = await db.From<BingoSynonymDb>().Where(s => s.Synonym == bingo).Get(cancellationToken);
        return synonym.Model is null
            ? null
            : await GetBingoByID(new BingoId(synonym.Model.BingoId), cancellationToken);
    }

    public async Task<IReadOnlyList<BingoSynonym>> GetBingoSynonyms(BingoId bingoId, CancellationToken cancellationToken = default)
    {
        var id = bingoId.Id;
        var response = await db.From<BingoSynonymDb>().Where(s => s.BingoId == id).Get(cancellationToken);
        return response.Models.Select(BingoSynonymMapper.ToDomain).ToList();
    }

    public async Task<IReadOnlyList<(BingoId BingoId, string Text)>> GetAllSynonyms(CancellationToken cancellationToken = default)
    {
        var response = await db.From<BingoSynonymDb>().Get(cancellationToken);
        return response.Models.Select(s => (new BingoId(s.BingoId), s.Synonym)).ToList();
    }

    public async Task SaveBingo(Domain.Bingo bingo, CancellationToken cancellationToken = default)
    {
        await db.From<BingoDb>().Insert(BingoMapper.ToDbModel(bingo), cancellationToken: cancellationToken);
        unitOfWork.Register(bingo);
    }

    public async Task UpdateBingo(Domain.Bingo bingo, CancellationToken cancellationToken = default)
    {
        await db.From<BingoDb>().Update(BingoMapper.ToDbModel(bingo), cancellationToken: cancellationToken);
        unitOfWork.Register(bingo);
    }

    private async Task<Domain.Bingo> Load(BingoDb model, CancellationToken cancellationToken = default)
    {
        var id = model.Id;
        var links = await db.From<BingoQuestionLinkDb>().Where(q => q.BingoId == id).Get(cancellationToken);
        return BingoMapper.ToDomain(model, links.Models.Select(l => new QuestionId(l.GotQuestionId)).ToList());
    }
}
