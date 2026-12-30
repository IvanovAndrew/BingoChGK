using Bingo.Application;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using Bingo.Domain;
using Telegram.Bot.Exceptions;
using MessageEntity = Bingo.Application.MessageEntity;
using TelegramEntity = Telegram.Bot.Types.MessageEntity;

namespace Bingo.Infrastructure;

public class TelegramBotImpl : ITelegramBot
{
    private readonly ITelegramBotClient _telegramBotClient;
    private readonly string? _miniAppUrl = Environment.GetEnvironmentVariable("MINIAPP_URL");

    public TelegramBotImpl(string token)
    {
        if (string.IsNullOrEmpty(token))
            throw new ArgumentNullException(nameof(token));

        _telegramBotClient = new TelegramBotClient(token);
    }

    public async Task<int> SendTextMessageAsync(long chatId, string text, IReadOnlyCollection<MessageEntity>? entities = null,
        IReadOnlyList<Option>? buttons = null, int? replyToMessageId = null, CancellationToken cancellationToken = default)
    {
        var message = await _telegramBotClient.SendMessage(chatId, text,
            replyMarkup: MapButtons(chatId, buttons),
            replyParameters: replyToMessageId != null
                ? new ReplyParameters { ChatId = chatId, MessageId = replyToMessageId.Value }
                : null,
            entities: MapEntities(entities),
            cancellationToken: cancellationToken);
        return message.MessageId;
    }

    public async Task<int> EditTextMessageAsync(long chatId, int messageId, string text,
        IReadOnlyCollection<MessageEntity>? entities = null, IReadOnlyList<Option>? buttons = null,
        CancellationToken cancellationToken = default)
    {
        var message = await _telegramBotClient.EditMessageText(chatId, messageId, text,
            replyMarkup: MapButtons(chatId, buttons),
            entities: MapEntities(entities),
            cancellationToken: cancellationToken);
        return message.MessageId;
    }

    public async Task EditMessageReplyMarkupAsync(long messageChatId, int messageId, IReadOnlyList<Option>? buttons,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _telegramBotClient.EditMessageReplyMarkup(messageChatId, messageId,
                replyMarkup: MapButtons(messageChatId, buttons), cancellationToken: cancellationToken);
        }
        catch (ApiRequestException e) when (e.Message.Contains("message is not modified"))
        {
            // the buttons are already in the requested state
        }
    }

    public Task DeleteMessageAsync(long messageChatId, int messageId, CancellationToken cancellationToken = default)
        => _telegramBotClient.DeleteMessage(messageChatId, messageId, cancellationToken);

    public async Task<int> ForwardMessageAsync(long chatId, Uri message, CancellationToken cancellationToken = default)
    {
        var chatFrom = $"@{message.Segments[^2]}".Replace("/", string.Empty);
        var messageId = int.Parse(message.Segments[^1]);
        var sent = await _telegramBotClient.ForwardMessage(new ChatId(chatId), new ChatId(chatFrom), messageId,
            cancellationToken: cancellationToken);
        return sent.MessageId;
    }

    public async Task<int> SendRichMessageAsync(long chatId, string markdown, IReadOnlyList<RichPhoto>? photos = null,
        IReadOnlyList<Option>? options = null, CancellationToken cancellationToken = default)
    {
        var message = await _telegramBotClient.SendRichMessage(chatId, MapRich(markdown, photos),
            replyMarkup: MapButtons(chatId, options), cancellationToken: cancellationToken);
        return message.MessageId;
    }

    public async Task<int> EditRichMessageAsync(long chatId, int messageId, string markdown,
        IReadOnlyList<RichPhoto>? photos = null, IReadOnlyList<Option>? options = null,
        CancellationToken cancellationToken = default)
    {
        var message = await _telegramBotClient.EditMessageText(chatId, messageId, null,
            replyMarkup: MapButtons(chatId, options), richMessage: MapRich(markdown, photos),
            cancellationToken: cancellationToken);
        return message.MessageId;
    }

    public async Task<int> SendPhotoAsync(long chatId, Uri pictireUri, string? caption = null,
        IReadOnlyCollection<MessageEntity>? entities = null, IReadOnlyList<Option>? buttons = null,
        CancellationToken cancellationToken = default)
    {
        var message = await _telegramBotClient.SendPhoto(chatId, new InputFileUrl(pictireUri),
            caption: caption,
            captionEntities: MapEntities(entities),
            replyMarkup: MapButtons(chatId, buttons),
            cancellationToken: cancellationToken);
        return message.MessageId;
    }

    public Task SetMyCommandsAsync(BotCommand[] botCommands) => _telegramBotClient.SetMyCommands(botCommands);

    private static InputRichMessage MapRich(string markdown, IReadOnlyList<RichPhoto>? photos) => new()
    {
        Markdown = markdown,
        Media = photos?.Select(p => new InputRichMessageMedia
        {
            Id = p.Id,
            Media = new InputMediaPhoto { Media = new InputFileUrl(p.Url) }
        }).ToList()
    };

    private static List<TelegramEntity>? MapEntities(IReadOnlyCollection<MessageEntity>? entities)
    {
        return entities?.SelectMany(e => Types(e.Type).Select(type =>
            new TelegramEntity { Type = type, Offset = e.Offset, Length = e.Length })).ToList();

        static MessageEntityType[] Types(MessageStyle style) => style switch
        {
            MessageStyle.Bold => [MessageEntityType.Bold],
            MessageStyle.Italic => [MessageEntityType.Italic],
            MessageStyle.Spoiler => [MessageEntityType.Spoiler],
            MessageStyle.SpoilerBold => [MessageEntityType.Spoiler, MessageEntityType.Bold],
            _ => throw new ArgumentOutOfRangeException(nameof(style), style, null)
        };
    }

    private InlineKeyboardMarkup? MapButtons(long chatId, IReadOnlyList<Option>? buttons, int buttonsPerRow = 2)
    {
        if (buttons == null || buttons.Count == 0)
            return null;

        return new InlineKeyboardMarkup(
            buttons.Chunk(buttonsPerRow).Select(row => row.Select(b => MapButton(chatId, b))));
    }

    private InlineKeyboardButton MapButton(long chatId, Option button)
    {
        const string question = "/question ";
        var callback = button.Callback ?? "/skip";

        // Telegram allows inline web_app buttons only in private chats (chatId > 0)
        if (chatId > 0 && !string.IsNullOrEmpty(_miniAppUrl) && callback.StartsWith(question))
        {
            var url = $"{_miniAppUrl}?bingoId={callback[question.Length..]}";
            return InlineKeyboardButton.WithWebApp(button.Text, new WebAppInfo { Url = url });
        }

        if (chatId > 0 && !string.IsNullOrEmpty(_miniAppUrl) && callback == "/train")
            return InlineKeyboardButton.WithWebApp(button.Text, new WebAppInfo { Url = _miniAppUrl });

        return InlineKeyboardButton.WithCallbackData(button.Text, callback);
    }
}
