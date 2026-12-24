using Bingo.Domain;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Bingo.Application;

/// <summary>
/// Хранит "текущий шаг диалога" пользователя (например, ожидание текста описания после /editdescription).
/// Состояние живёт в IMemoryCache, как и QuestionTrainingSessionRepository.
/// </summary>
public class ConversationFlowManager(IMemoryCache cache, ILogger<ConversationFlowManager> logger) : IConversationFlowManager
{
    private static readonly TimeSpan StepTimeout = TimeSpan.FromMinutes(30);

    private sealed record FlowStep(string Command, BingoId BingoId);

    private static string GetKey(UserId chatId) => $"conversation_step_{chatId.Value}";

    public Task SetStepAsync(UserId chatId, string command, BingoId bingoId)
    {
        ArgumentNullException.ThrowIfNull(chatId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command);
        ArgumentNullException.ThrowIfNull(bingoId);

        cache.Set(GetKey(chatId), new FlowStep(command, bingoId), StepTimeout);

        logger.LogInformation("Step set for {chatId}: {command}, bingo {bingoId}", chatId.Value, command, bingoId.Id);

        return Task.CompletedTask;
    }

    public Task<(string? Command, BingoId BingoId)> GetStepAsync(UserId chatId)
    {
        ArgumentNullException.ThrowIfNull(chatId);

        if (cache.TryGetValue(GetKey(chatId), out FlowStep? step) && step is not null)
        {
            return Task.FromResult<(string?, BingoId)>((step.Command, step.BingoId));
        }

        return Task.FromResult<(string?, BingoId)>((null, BingoId.NotFound));
    }

    public Task ClearStepAsync(UserId chatId)
    {
        ArgumentNullException.ThrowIfNull(chatId);

        cache.Remove(GetKey(chatId));

        logger.LogInformation("Step cleared for {chatId}", chatId.Value);

        return Task.CompletedTask;
    }
}