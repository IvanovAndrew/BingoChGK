using System.Collections.Concurrent;
using Bingo.Application;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Infrastructure;

public class UnitOfWork(IMediator mediator, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    private readonly ConcurrentBag<AggregateRoot> _tracked = new();

    public void Register(AggregateRoot aggregate)
    {
        logger.LogInformation($"Register aggregate: {aggregate}");

        if (_tracked.Contains(aggregate)) return;
        
        _tracked.Add(aggregate);
        logger.LogInformation($"Registered {aggregate}");
    }

    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        logger.LogInformation($"Running events");
        foreach (var aggregate in _tracked)
        {
            logger.LogInformation($"Events for {aggregate}");

            var events = new List<IDomainEvent>(aggregate.GetEvents());
            aggregate.ClearEvents();

            foreach (var domainEvent in events)
            {
                logger.LogInformation($"Running event: {domainEvent}");
                await mediator.Publish(domainEvent, cancellationToken);
            }
        }
    }
}