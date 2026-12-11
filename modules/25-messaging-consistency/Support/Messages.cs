using System;

namespace M25.Messaging.Support
{
    /// <summary>One message: an id that never changes, a type, and a payload.</summary>
    public sealed class Message
    {
        public Message(string id, string type, string body)
        {
            Id = id;
            Type = type;
            Body = body;
        }

        public string Id { get; }

        public string Type { get; }

        public string Body { get; }

        public override string ToString()
        {
            return Type + " " + Id;
        }
    }

    /// <summary>The broker (RabbitMQ, Azure Service Bus, MSMQ ...) cannot be reached right now.</summary>
    public sealed class BrokerUnavailableException : Exception
    {
        public BrokerUnavailableException()
            : base("The message broker is not reachable.")
        {
        }
    }

    /// <summary>This message can never be processed, however often it is delivered.</summary>
    public sealed class InvalidMessageException : Exception
    {
        public InvalidMessageException(string message)
            : base(message)
        {
        }
    }

    public interface IBroker
    {
        /// <summary>Sends a message to the broker. Throws BrokerUnavailableException when it is down.</summary>
        void Publish(Message message);
    }
}
