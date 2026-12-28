using Bingo.Domain;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Bingo.Infrastructure;

public class BingoRepositoryCacheDecorator(IBingoRepository source, ILogger<BingoRepositoryCacheDecorator> logger)
    : IBingoRepository
{
    private const string AllBingosKey = nameof(AllBingosKey);

    public async Task<IReadOnlyList<Domain.Bingo>> GetAllBingos(CancellationToken cancellationToken)
    {
        if (Cache.Instance.TryGetValue(AllBingosKey, out Dictionary<BingoId, Domain.Bingo>? dictionary))
        {
            logger.LogInformation("Taking all bingos from the cache");
            return dictionary!.Values.ToList();
        }

        var allBingos = await source.GetAllBingos(cancellationToken);
        logger.LogInformation("All bingos are loaded from db");
        Cache.Instance.Set(AllBingosKey, allBingos.ToDictionary(b => b.BingoId, b => b));
        return allBingos;
    }

    // Not cached: the cached list has no questions, and questions change on attach/remove
    public Task<Domain.Bingo?> GetBingoByID(BingoId bingoId, CancellationToken cancellationToken)
        => source.GetBingoByID(bingoId, cancellationToken);

    public async Task<Domain.Bingo?> GetBingoByText(string bingo, CancellationToken cancellationToken)
    {
        if (Cache.Instance.TryGetValue(AllBingosKey, out Dictionary<BingoId, Domain.Bingo>? dictionary))
        {
            var word = BingoWord.Create(bingo);
            var cached = dictionary!.Values.FirstOrDefault(b => b.Word == word);
            if (cached != null)
                return cached;
        }

        var result = await source.GetBingoByText(bingo, cancellationToken);
        if (result == null && !bingo.StartsWith('"'))
        {
            result = await source.GetBingoByText($"\"{bingo}\"", cancellationToken);
        }

        return result;
    }

    public Task<IReadOnlyList<BingoSynonym>> GetBingoSynonyms(BingoId bingoId, CancellationToken cancellationToken)
        => source.GetBingoSynonyms(bingoId, cancellationToken);

    public Task<IReadOnlyList<(BingoId BingoId, string Text)>> GetAllSynonyms(CancellationToken cancellationToken)
        => source.GetAllSynonyms(cancellationToken);

    public async Task SaveBingo(Domain.Bingo bingo, CancellationToken cancellationToken)
    {
        await source.SaveBingo(bingo, cancellationToken);
        Remember(bingo);
    }

    public async Task UpdateBingo(Domain.Bingo bingo, CancellationToken cancellationToken)
    {
        await source.UpdateBingo(bingo, cancellationToken);
        Remember(bingo);
    }

    private static void Remember(Domain.Bingo bingo)
    {
        if (Cache.Instance.TryGetValue(AllBingosKey, out Dictionary<BingoId, Domain.Bingo>? dictionary))
        {
            dictionary![bingo.BingoId] = bingo;
        }
    }
}
