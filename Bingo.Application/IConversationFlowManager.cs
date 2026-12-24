using Bingo.Domain;

namespace Bingo.Application;

public interface IConversationFlowManager
{
    Task SetStepAsync(UserId chatId, string command, BingoId bingoId);
    Task<(string? Command, BingoId BingoId)> GetStepAsync(UserId chatId);
    Task ClearStepAsync(UserId chatId);
}