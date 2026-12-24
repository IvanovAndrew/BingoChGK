using Bingo.Application;
using Bingo.Domain;
using Microsoft.Extensions.Caching.Memory;

namespace Bingo.Infrastructure;

public class QuestionTrainingSessionRepository(IMemoryCache cache, IUnitOfWork unitOfWork) : IQuestionTrainingRepository
{
    private static string GetKey(UserId chatId, BingoId bingoId) => $"question_session_{chatId.Value}_{bingoId.Id}";
    private static string GetKey(UserId chatId, AdditionalMaterialType materialType) => $"question_session_{chatId.Value}_{materialType.ToString()}";
    private static string GetKey(UserId chatId, string keyword) => $"question_session_{chatId.Value}_{keyword}";
    
    private static readonly TimeSpan _sessionTimeout = TimeSpan.FromHours(1);

    private static readonly MemoryCacheEntryOptions _cacheOptions = new MemoryCacheEntryOptions()
        .SetSlidingExpiration(_sessionTimeout)
        .SetSize(4);
    
    public QuestionTrainingSession? GetQuestionTrainingSession(UserId chatId, BingoId bingoId)
    {
        return GetQuestionTrainingSession(GetKey(chatId, bingoId));
    }

    public QuestionTrainingSession? GetQuestionTrainingSession(UserId chatId, AdditionalMaterialType materialType)
    {
        return GetQuestionTrainingSession(GetKey(chatId, materialType));
    }

    public QuestionTrainingSession? GetQuestionWithKeyword(UserId chatId, string keyword)
    {
        return GetQuestionTrainingSession(GetKey(chatId, keyword));
    }

    private QuestionTrainingSession? GetQuestionTrainingSession(string key)
    {
        if (cache.TryGetValue(key, out QuestionTrainingSession? session))
        {
            return session;
        }

        return null;
    }
    
    public void SaveQuestionTrainingSession(QuestionTrainingSession session, BingoId bingoId)
    {
        SaveQuestionTrainingSession(session, GetKey(session.UserId, bingoId));
    }
    
    public void SaveQuestionTrainingSession(QuestionTrainingSession session, AdditionalMaterialType materialType)
    {
        SaveQuestionTrainingSession(session, GetKey(session.UserId, materialType));
    }

    public void SaveQuestionWithKeyword(QuestionTrainingSession session, string keyword)
    {
        SaveQuestionTrainingSession(session, GetKey(session.UserId, keyword));
    }

    private void SaveQuestionTrainingSession(QuestionTrainingSession session, string key)
    {
        cache.Set(key, session, _cacheOptions);
        unitOfWork.Register(session);
    }
}