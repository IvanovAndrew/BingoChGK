using System.Diagnostics.CodeAnalysis;
using Bingo.Application;
using Bingo.Domain;
using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace Bingo.Infrastructure;

public interface ITelegramUpdateParser
{
    bool TryParse(Update update, [NotNullWhen(true)] out BotRequest? request);
}


public class TelegramUpdateParser(ILogger<TelegramUpdateParser> logger) : ITelegramUpdateParser
{
    public bool TryParse(Update update, [NotNullWhen(true)] out BotRequest? request)
    {
        long chatId = 0;
        int? messageId = null;
        string text = string.Empty;

        if (update.Type == UpdateType.CallbackQuery)
        {
            var message = update.CallbackQuery!;
            chatId = message.Message.Chat.Id;
            messageId = message.Message?.MessageId;
            text = message.Data;
                
            if (messageId.HasValue)
            {
                logger.LogInformation("Callback pressed. Removing buttons");
            }
        }
        else if (update is { Type: UpdateType.Message, Message: {} message })
        {
            chatId = message.Chat.Id;
            text = message.Text;
        }
        else if (update is { Type: UpdateType.EditedMessage, Message: { } edited })
        {
            chatId = edited.Chat.Id;
            text = edited.Text;
        }
        else
        {
            logger.LogWarning($"Unknown message type: {update.Type}");
            request = null;
            return false;
        }

        if (chatId < 0)
        {
            logger.LogInformation($"This is chat {chatId}");
        }

        request = new BotRequest(new UserId(chatId), messageId, text);
        return true;
    }
}