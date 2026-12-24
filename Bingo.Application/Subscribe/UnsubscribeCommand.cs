using Bingo.Domain;
using MediatR;

namespace Bingo.Application.Subscribe;

public record UnsubscribeCommand : IRequest
{
    public UserId ChatId { get; init; }
}

public class UnsubscribeCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork) : IRequestHandler<UnsubscribeCommand>
{
    public async Task Handle(UnsubscribeCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetUserById(request.ChatId, cancellationToken);

        if (user == null)
            return;
        
        user.MakeInactive();
        await userRepository.Update(user, cancellationToken);

        await unitOfWork.CommitAsync(cancellationToken);
    }
}