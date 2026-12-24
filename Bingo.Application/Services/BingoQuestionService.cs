using Bingo.Domain;
using Microsoft.Extensions.Caching.Memory;

namespace Bingo.Application.Services;

public class BingoQuestionService(IQuestionService questionService, IMemoryCache cache)
{
    private static string CacheKey(BingoId bingoId) => $"bingo-questions:{bingoId.Id}";
    
    public async Task<IReadOnlyList<Question>> GetQuestionsForBingoAsync(BingoId bingoId, CancellationToken cancellationToken = default)
    {
        return await cache.GetOrCreateAsync(
                   CacheKey(bingoId),
                   async entry =>
                   {
                       entry.AbsoluteExpirationRelativeToNow =
                           TimeSpan.FromMinutes(15);

                       return await questionService.GetQuestions(bingoId, cancellationToken);
                   })
               ?? [];
    }
    
    public void Invalidate(BingoId bingoId) => cache.Remove(CacheKey(bingoId));
}