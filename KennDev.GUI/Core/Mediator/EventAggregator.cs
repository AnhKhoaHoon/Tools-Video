using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Core.Mediator
{
    /// <summary>
    /// Event Aggregator / Messenger - Singleton pattern
    /// Cho phép các ViewModels giao tiếp mà không cần reference trực tiếp
    /// SOLID: Dependency Inversion - Các class phụ thuộc vào abstraction (IMediator)
    /// </summary>
    public class EventAggregator : IMediator
    {
        private static readonly Lazy<EventAggregator> _instance = new(() => new EventAggregator());
        public static EventAggregator Instance => _instance.Value;

        private readonly ConcurrentDictionary<Type, List<Delegate>> _handlers = new();
        private readonly object _lock = new();

        private EventAggregator() { }

        public void Subscribe<TMessage>(Action<TMessage> handler) where TMessage : IMessage
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            var messageType = typeof(TMessage);
            
            lock (_lock)
            {
                if (!_handlers.TryGetValue(messageType, out var handlers))
                {
                    handlers = new List<Delegate>();
                    _handlers[messageType] = handlers;
                }
                
                if (!handlers.Contains(handler))
                {
                    handlers.Add(handler);
                }
            }
        }

        public void Unsubscribe<TMessage>(Action<TMessage> handler) where TMessage : IMessage
        {
            if (handler == null) return;

            var messageType = typeof(TMessage);
            
            lock (_lock)
            {
                if (_handlers.TryGetValue(messageType, out var handlers))
                {
                    handlers.Remove(handler);
                }
            }
        }

        public void Publish<TMessage>(TMessage message) where TMessage : IMessage
        {
            if (message == null) throw new ArgumentNullException(nameof(message));

            var messageType = typeof(TMessage);
            List<Delegate>? handlersCopy;

            lock (_lock)
            {
                if (!_handlers.TryGetValue(messageType, out var handlers))
                    return;

                handlersCopy = handlers.ToList();
            }

            foreach (var handler in handlersCopy)
            {
                try
                {
                    ((Action<TMessage>)handler)(message);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"EventAggregator error: {ex.Message}");
                }
            }
        }

        public async Task PublishAsync<TMessage>(TMessage message) where TMessage : IMessage
        {
            await Task.Run(() => Publish(message));
        }

        /// <summary>
        /// Clear all handlers - dùng khi cleanup
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                _handlers.Clear();
            }
        }
    }
}
