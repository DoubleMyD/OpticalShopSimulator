using System.Collections.Generic;
using OpticalShop.Domain.Common;

namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Port for dispatching domain events reactively without coupling.
    /// </summary>
    public interface IDomainEventBus
    {
        void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent;
    }

    public static class DomainEventBusExtensions
    {
        public static void PublishAll(this IDomainEventBus bus, IEnumerable<IDomainEvent> events)
        {
            if (bus == null || events == null) return;
            foreach (var evt in events)
            {
                bus.Publish(evt);
            }
        }
    }
}

