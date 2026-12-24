using Bingo.Domain;
using Bingo.Infrastructure.Database;
using Microsoft.Extensions.Logging;
using Supabase;

namespace Bingo.Infrastructure;

public class QuestionRepository(Client db, ILogger<QuestionRepository> logger) : IQuestionRepository
{
    public async Task<List<QuestionId>> GetQuestions(BingoId bingoId, CancellationToken cancellationToken)
    {
        var id = bingoId.Id;
        var response = await db.From<BingoQuestionLinkDb>().Where(q => q.BingoId == id).Get(cancellationToken);
        return response.Models.Select(m => new QuestionId(m.GotQuestionId)).ToList();
    }

    public async ValueTask InsertQuestionsToBingo(IReadOnlyList<QuestionId> questionsToAdd, BingoId bingoId, CancellationToken cancellationToken)
    {
        var links = questionsToAdd.Distinct()
            .Select(q => new BingoQuestionLinkDb { BingoId = bingoId.Id, GotQuestionId = q.Id })
            .ToList();

        if (links.Count == 0) return;

        // Upsert: an already linked question must not fail the whole batch
        await db.From<BingoQuestionLinkDb>().Upsert(links, cancellationToken: cancellationToken);
    }

    public async ValueTask<bool> DeleteQuestionFromBingo(QuestionId questionId, BingoId bingoId)
    {
        int question = questionId.Id, bingo = bingoId.Id;
        if (question <= 0) return false;

        await db.From<BingoQuestionLinkDb>().Where(q => q.BingoId == bingo && q.GotQuestionId == question).Delete();
        return true;
    }
}
