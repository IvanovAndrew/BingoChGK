using Bingo.Domain;
using MediatR;

namespace Bingo.Application.Info;

public record SendTrainingCommand : IRequest
{
    public UserId ChatId { get; init; }
}

public class SendTrainingCommandHandler(ITelegramBot telegramBot) : IRequestHandler<SendTrainingCommand>
{
    public async Task Handle(SendTrainingCommand request, CancellationToken cancellationToken)
    {
        // Mini app buttons work only in private chats
        var isPrivate = request.ChatId.Value > 0;

        await telegramBot.SendTextMessageAsync(request.ChatId.Value,
            isPrivate ? "Choose a training mode in the app" : "Training is available in a private chat with the bot",
            buttons: isPrivate ? [Option.OpenTraining()] : null,
            cancellationToken: cancellationToken);
    }
}
