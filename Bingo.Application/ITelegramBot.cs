namespace Bingo.Application;

public interface ITelegramBot
{
    Task<int> SendTextMessageAsync(long chatId, string text, IReadOnlyCollection<MessageEntity>? entities = null, IReadOnlyList<Option>? buttons = null,
        int? replyToMessageId = null,
        CancellationToken cancellationToken = default);
    
    Task<int> EditTextMessageAsync(long chatId, int messageId, string text, IReadOnlyCollection<MessageEntity>? entities = null, IReadOnlyList<Option>? buttons = null,
        CancellationToken cancellationToken = default);

    Task EditMessageReplyMarkupAsync(long messageChatId, int messageId, IReadOnlyList<Option>? buttons,
        CancellationToken cancellationToken = default);

    Task DeleteMessageAsync(long messageChatId, int messageId, CancellationToken cancellationToken = default);
    Task<int> ForwardMessageAsync(long chatId, Uri message, CancellationToken cancellationToken = default);
    //Task SetMyCommandsAsync(BotCommand[] botCommands);
    
    Task<int> SendRichMessageAsync(long chatId, string markdown, IReadOnlyList<RichPhoto>? photos = null,
        IReadOnlyList<Option>? options = null, CancellationToken cancellationToken = default);

    Task<int> EditRichMessageAsync(long chatId, int messageId, string markdown, IReadOnlyList<RichPhoto>? photos = null,
        IReadOnlyList<Option>? options = null, CancellationToken cancellationToken = default);

    Task<int> SendPhotoAsync(long chatId, Uri pictireUri, string? caption = null, IReadOnlyCollection<MessageEntity>? entities = null,
        IReadOnlyList<Option>? buttons = null, CancellationToken cancellationToken = default);
}

public enum MessageStyle
{
    Bold,
    Italic,
    Spoiler, SpoilerBold
}

public class MessageEntity
{
    public MessageStyle Type { get; set; }
    public int Offset { get; set; }
    public int Length { get; set; }
}

public class RichPhoto
{
    public string Id { get; init; }
    public Uri Url { get; init; }
}