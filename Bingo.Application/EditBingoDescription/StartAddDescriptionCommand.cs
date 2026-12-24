using Bingo.Domain;
using MediatR;

namespace Bingo.Application.EditBingoDescription;

public class StartAddDescriptionCommand : IRequest
{
    public UserId ChatId { get; init; }
    public BingoId BingoId { get; init; }
    public int MessageId { get; init; }
}

public class StartAddDescriptionCommandHandler(IConversationFlowManager сonversationFlowManager, IChatUI chatUI) : IRequestHandler<StartAddDescriptionCommand>
{
    public async Task Handle(StartAddDescriptionCommand request, CancellationToken cancellationToken)
    {
        await сonversationFlowManager.SetStepAsync(request.ChatId, "/editdescription", request.BingoId);
        
        await chatUI.Send(request.ChatId, Screen.AskTheDescription(), cancellationToken);
    }
}