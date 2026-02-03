using System;
using System.Threading.Tasks;

namespace KennDev.VideoTools.Core.Mediator
{
    /// <summary>
    /// Mediator Pattern - Interface cho việc giao tiếp giữa các ViewModels
    /// SOLID: Interface Segregation - Tách biệt các chức năng
    /// </summary>
    public interface IMediator
    {
        /// <summary>
        /// Subscribe to a message type
        /// </summary>
        void Subscribe<TMessage>(Action<TMessage> handler) where TMessage : IMessage;

        /// <summary>
        /// Unsubscribe from a message type
        /// </summary>
        void Unsubscribe<TMessage>(Action<TMessage> handler) where TMessage : IMessage;

        /// <summary>
        /// Publish a message to all subscribers
        /// </summary>
        void Publish<TMessage>(TMessage message) where TMessage : IMessage;

        /// <summary>
        /// Publish async message
        /// </summary>
        Task PublishAsync<TMessage>(TMessage message) where TMessage : IMessage;
    }

    /// <summary>
    /// Marker interface cho messages
    /// </summary>
    public interface IMessage { }
}
