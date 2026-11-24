using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using UnityEngine;

namespace OpticalShop.Adapters.Events
{
    /// <summary>
    /// Unity in-memory event bus adapter implementing IDomainEventBus.
    /// Provides decoupled publish-subscribe mechanics for domain events with support
    /// for typed callbacks and optional Unity logging.
    /// </summary>
    public class UnityDomainEventBus : IDomainEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _subscribers = new Dictionary<Type, List<Delegate>>();
        private readonly bool _logEvents;

        public UnityDomainEventBus(bool logEvents = false)
        {
            _logEvents = logEvents;
        }

        public void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent
        {
            if (domainEvent == null) return;

            var eventType = domainEvent.GetType();

            if (_logEvents)
            {
                Debug.Log($"[DomainEventBus] Published {eventType.Name} at {domainEvent.OccurredOnUtc:HH:mm:ss.fff}");
            }

            if (_subscribers.TryGetValue(eventType, out var handlers))
            {
                var snapshot = new List<Delegate>(handlers);
                foreach (var handler in snapshot)
                {
                    try
                    {
                        if (handler is Action<TEvent> typedHandler)
                        {
                            typedHandler(domainEvent);
                        }
                        else
                        {
                            handler.DynamicInvoke(domainEvent);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[DomainEventBus] Error dispatching event {eventType.Name} to subscriber: {ex}");
                    }
                }
            }
        }

        public void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent
        {
            if (handler == null) return;

            var eventType = typeof(TEvent);
            if (!_subscribers.TryGetValue(eventType, out var list))
            {
                list = new List<Delegate>();
                _subscribers[eventType] = list;
            }

            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : IDomainEvent
        {
            if (handler == null) return;

            var eventType = typeof(TEvent);
            if (_subscribers.TryGetValue(eventType, out var list))
            {
                list.Remove(handler);
                if (list.Count == 0)
                {
                    _subscribers.Remove(eventType);
                }
            }
        }

        public void Clear()
        {
            _subscribers.Clear();
        }
    }
}
