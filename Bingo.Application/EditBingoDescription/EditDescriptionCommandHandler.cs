using Bingo.Application.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.EditBingoDescription;

public class EditBingoDescriptionCommandHandler(
    IBingoService bingoService,
    IUnitOfWork unitOfWork,
    ILogger<EditBingoDescriptionCommand> logger)
    : IRequestHandler<EditBingoDescriptionCommand>
{
    public async Task Handle(EditBingoDescriptionCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation(nameof(EditBingoDescriptionCommand));
        logger.LogInformation($"Chat id {request.ChatId}");
        
        var bingo = await bingoService.GetBingoById(request.BingoId, cancellationToken);
        bingo.Url(request.Description, request.ChatId);
        
        await bingoService.UpdateBingo(bingo, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}