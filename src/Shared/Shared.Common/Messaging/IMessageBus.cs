namespace Shared.Common.Messaging;

public interface IMessageBus
{
    Task PublishAsync<T>(T message, string routingKey) where T : class;
    Task SubscribeAsync<T>(string queueName, Func<T, Task> handler) where T : class;
    void Dispose();
}
