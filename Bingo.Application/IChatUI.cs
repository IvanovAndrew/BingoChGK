using Bingo.Domain;
using Microsoft.Extensions.Logging;

namespace Bingo.Application;

public interface IChatUI
{
    Task Send(UserId chatId, Screen screen, CancellationToken cancellationToken = default);
    Task Finish(UserId requestChatId, CancellationToken cancellationToken);
}

public class ChatUi(ITelegramBot telegram, IBingoActiveMessageRepository activeMessageRepository, ILogger<ChatUi> logger) : IChatUI
{
    public async Task Send(UserId chatId, Screen screen, CancellationToken cancellationToken = default)
    {
        try
        {
            var (lastSentMessageId, action) = await activeMessageRepository.GetLastMessageIdAsync(chatId, cancellationToken);
            logger.LogInformation($"{nameof(Send)} Found message {lastSentMessageId} for chat {chatId} with action {action}");

            int? messageId;
            if (lastSentMessageId == null)
            {
                messageId = await SendMessage(chatId.Value, screen, cancellationToken);
            }
            else
            {
                messageId = lastSentMessageId.Value;
                switch (action)
                {
                    case MessageAction.None:
                        messageId = await telegram.SendTextMessageAsync(chatId.Value, screen.Text, screen.Entities, screen.Options, cancellationToken: cancellationToken);
                        break;
            
                    case MessageAction.RemoveButtons:
                        await telegram.EditMessageReplyMarkupAsync(chatId.Value, lastSentMessageId.Value, [], cancellationToken);
                        messageId = await SendMessage(chatId.Value, screen, cancellationToken);
                        break;
            
                    case MessageAction.Edit:
                        messageId = await telegram.EditTextMessageAsync(chatId.Value, lastSentMessageId.Value, screen.Text, screen.Entities, screen.Options, cancellationToken);
                        break;
            
                    case MessageAction.Delete:
                        await telegram.DeleteMessageAsync(chatId.Value, lastSentMessageId.Value, cancellationToken);
                        messageId = await SendMessage(chatId.Value, screen, cancellationToken);
                        break;
                }
            }
        
            logger.LogInformation($"{nameof(Send)}Saving message {messageId} for chat {chatId} with action {action}");
            await activeMessageRepository.SaveLastMessageIdAsync(chatId, messageId.Value, screen.Action, cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogError(e.ToString());
        }
    }

    public async Task Finish(UserId chatId, CancellationToken cancellationToken)
    {
        var (lastSentMessageId, action) = await activeMessageRepository.RemoveLastMessageIdAsync(chatId, cancellationToken);
        
        if (lastSentMessageId is null)
        {
            logger.LogInformation($"History for chat {chatId} not found");
            return;
        }
        
        var messageId = lastSentMessageId.Value;
        
        logger.LogInformation($"History for chat {chatId} found: {action} {messageId}");
        
        try
        {
            switch (action)
            {
                case MessageAction.RemoveButtons:
                case MessageAction.Edit:
                    await telegram.EditMessageReplyMarkupAsync(chatId.Value, messageId, [], cancellationToken);
                    break;
        
                case MessageAction.Delete:
                    await telegram.DeleteMessageAsync(chatId.Value, messageId, cancellationToken);
                    break;

                case MessageAction.None:
                default: break;
            }
        }
        catch (Exception e)
        {
            logger.LogError(e.ToString());
        } 
    }

    private async Task<int> SendMessage(long chatId, Screen screen, CancellationToken cancellationToken = default)
    {
        if (screen.IsRichMessage)
        {
            return await telegram.SendRichMessageAsync(chatId, screen.Text, screen.RichPhotos, screen.Options, cancellationToken: cancellationToken);
        }

        if (screen.PictureUri is { } pictureUri)
        {
            return await telegram.SendPhotoAsync(chatId, pictureUri, screen.Text, screen.Entities, screen.Options, cancellationToken: cancellationToken);
        }
        
        
        
        return await telegram.SendTextMessageAsync(chatId, screen.Text, screen.Entities, screen.Options, cancellationToken: cancellationToken);
    }
}