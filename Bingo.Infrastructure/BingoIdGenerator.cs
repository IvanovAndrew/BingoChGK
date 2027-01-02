using Bingo.Application;
using Bingo.Domain;
using Bingo.Infrastructure.Database;
using Supabase.Postgrest;

namespace Bingo.Infrastructure;

public class BingoIdGenerator(Supabase.Client db) : IBingoIdGenerator
{
    public async Task<BingoId> Next(CancellationToken ct)
    {
        var bingoWithMaximumId = await db.From<BingoDb>()
            .Order(x => x.Id, Constants.Ordering.Descending)
            .Limit(1)
            .Get(ct);

        if (bingoWithMaximumId.Model is { })
        {
            return new BingoId(bingoWithMaximumId.Model.Id + 1);
        }

        throw new BingoIdGeneratorIdException();
    }
}