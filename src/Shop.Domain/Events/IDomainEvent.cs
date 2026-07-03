using MediatR;
namespace Shop.Domain.Events
{
    // Interface rỗng để đánh dấu các sự kiện trong Domain
    public interface IDomainEvent : INotification { }

    public record OrderPlacedEvent(Guid OrderId, string CustomerName) : IDomainEvent;

    public record OrderCancelledEvent(Guid OrderId, string CustomerName, decimal TotalAmount) : IDomainEvent;

    public record OrderCancelledIntegrationEvent(Guid OrderId, string CustomerName, decimal TotalAmount) : IDomainEvent;
}
