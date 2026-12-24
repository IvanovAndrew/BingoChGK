using Bingo.Domain;

namespace Bingo.Application.Services;

public interface IBingoService
{
    Task<Domain.Bingo?> GetBingoById(BingoId bingoId, CancellationToken cancellationToken = default);
    Task<List<Domain.Bingo>> GetAllBingos(CancellationToken cancellationToken = default);
    Task<Domain.Bingo?> GetBingoByText(string bingoText, CancellationToken cancellationToken = default);
    Task<List<BingoWord>> GetBingoSynonyms(BingoId bingoId, CancellationToken cancellationToken = default);
    Task SaveBingo(Domain.Bingo bingo, CancellationToken cancellationToken = default);
    Task UpdateBingo(Domain.Bingo bingo, CancellationToken cancellationToken = default);
}

public class BingoService(IBingoRepository bingoRepository) : IBingoService
{
    public async Task<Domain.Bingo?> GetBingoById(BingoId bingoId, CancellationToken cancellationToken = default)
    {
        return await bingoRepository.GetBingoByID(bingoId, cancellationToken);
    }

    public Task<List<Domain.Bingo>> GetAllBingos(CancellationToken cancellationToken = default)
    {
        return bingoRepository.GetAllBingos(cancellationToken);
    }

    public Task<Domain.Bingo?> GetBingoByText(string bingoText, CancellationToken cancellationToken = default)
    {
        return bingoRepository.GetBingoByText(bingoText, cancellationToken);
    }

    public Task<List<BingoWord>> GetBingoSynonyms(BingoId bingoId, CancellationToken cancellationToken = default)
    {
        return bingoRepository.GetBingoSynonyms(bingoId, cancellationToken);
    }

    public Task SaveBingo(Domain.Bingo bingo, CancellationToken cancellationToken = default)
    {
        return bingoRepository.SaveBingo(bingo, cancellationToken);
    }

    public Task UpdateBingo(Domain.Bingo bingo, CancellationToken cancellationToken = default)
    {
        return bingoRepository.UpdateBingo(bingo, cancellationToken);
    }
}