using Bingo.Domain;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.Services;

public interface IBingoLookupService
{
    Task<BingoLookupResult> LookupAsync(
        BingoId? bingoId, 
        string? text,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Domain.Bingo>> Suggest(string text, CancellationToken cancellationToken);
}

public record BingoLookupResult(Domain.Bingo? Bingo)
{
    public bool NotFound => Bingo == null;
}

public class BingoLookupService(
    IBingoRepository bingoRepository,
    ILogger<BingoLookupService> logger)
    : IBingoLookupService
{
    public async Task<BingoLookupResult> LookupAsync(
        BingoId? bingoId,
        string? text,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Lookup started: id={id}, text={text}", bingoId, text);

        Domain.Bingo? bingo = null;

        if (bingoId is not null)
        {
            bingo = await bingoRepository.GetBingoByID(bingoId, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(text))
        {
            bingo = await bingoRepository.GetBingoByText(text, cancellationToken);
        }

        return new BingoLookupResult(bingo);
    }

    public async Task<IReadOnlyList<Domain.Bingo>> Suggest(string text, CancellationToken cancellationToken)
    {
        var bingos = await bingoRepository.GetAllBingos(cancellationToken);
        var synonyms = await bingoRepository.GetAllSynonyms(cancellationToken);
        var byId = bingos.ToDictionary(b => b.BingoId);

        var candidates = bingos.Select(b => (b.BingoId, b.Word.Text)).Concat(synonyms);

        return FuzzyMatcher.FindClosest(text, candidates)
            .Where(byId.ContainsKey)
            .Select(id => byId[id])
            .ToList();
    }
}
