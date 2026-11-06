using BuildingBlocks.Domain.Common;

namespace BuildingBlocks.Application.Common.Interfaces;

public interface IDomainEventService
{
    Task Publish(IDomainEvent domainEvent);
}
