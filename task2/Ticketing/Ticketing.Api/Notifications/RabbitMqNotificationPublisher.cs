using System.Text.Json;
using RabbitMQ.Client;
using Ticketing.Notifications.Contracts;

namespace Ticketing.Api.Notifications;

public sealed class RabbitMqNotificationPublisher : INotificationPublisher, IDisposable
{
    private readonly IConnection _connection;

    public RabbitMqNotificationPublisher(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RABBITMQ_HOST"] ?? "localhost",
            Port = int.TryParse(configuration["RABBITMQ_PORT"], out var port) ? port : 5672,
            UserName = configuration["RABBITMQ_USER"]
                ?? throw new InvalidOperationException("The RABBITMQ_USER environment variable is required."),
            Password = configuration["RABBITMQ_PASSWORD"]
                ?? throw new InvalidOperationException("The RABBITMQ_PASSWORD environment variable is required.")
        };

        _connection = factory.CreateConnection();
        using var channel = _connection.CreateModel();
        DeclareQueues(channel);
    }

    public Task PublishAsync(EmailNotificationRequest notification, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var channel = _connection.CreateModel();
        DeclareQueues(channel);
        channel.ConfirmSelect();

        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = notification.TrackingId.ToString();

        var body = JsonSerializer.SerializeToUtf8Bytes(notification);
        channel.BasicPublish(
            exchange: string.Empty,
            routingKey: NotificationQueueNames.EmailNotifications,
            mandatory: true,
            basicProperties: properties,
            body: body);
        channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));

        return Task.CompletedTask;
    }

    public void Dispose() => _connection.Dispose();

    private static void DeclareQueues(IModel channel)
    {
        channel.QueueDeclare(
            NotificationQueueNames.DeadLetter,
            durable: true,
            exclusive: false,
            autoDelete: false);

        channel.QueueDeclare(
            NotificationQueueNames.EmailNotifications,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object>
            {
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = NotificationQueueNames.DeadLetter
            });
    }
}
