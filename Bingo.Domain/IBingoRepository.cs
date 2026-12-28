namespace Bingo.Domain;

public interface IBingoRepository
{
    Task<IReadOnlyList<Bingo>> GetAllBingos(CancellationToken cancellationToken = default);
    Task<Bingo?> GetBingoByID(BingoId bingoId, CancellationToken cancellationToken = default);
    Task<Bingo?> GetBingoByText(string bingo, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BingoSynonym>> GetBingoSynonyms(BingoId bingoId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(BingoId BingoId, string Text)>> GetAllSynonyms(CancellationToken cancellationToken = default);
    Task SaveBingo(Bingo bingo, CancellationToken cancellationToken = default);
    Task UpdateBingo(Bingo bingo, CancellationToken cancellationToken = default);
}