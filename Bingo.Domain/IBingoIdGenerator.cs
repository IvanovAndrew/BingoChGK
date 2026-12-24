namespace Bingo.Domain;

public interface IBingoIdGenerator
{
    Task<BingoId> Next(CancellationToken ct);
}