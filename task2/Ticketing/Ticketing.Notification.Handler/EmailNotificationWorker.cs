using System.Text.Json;
using Polly;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Ticketing.Core.Enums;
using Ticketing.Core.Model;
using Ticketing.Notifications.Contracts;

namespace Ticketing.Notification.Handler;

public sealed class EmailNotificationWorker(
    IConfiguration configuration,
    INotificationEmailSender emailSender,
    INotificationRepository notificationRepository,
    ResiliencePipeline retryPipeline,
    ILogger<EmailNotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RABBITMQ_HOST"] ?? "localhost",
            Port = int.TryParse(configuration["RABBITMQ_PORT"], out var port) ? port : 5672,
            UserName = configuration["RABBITMQ_USER"]
                ?? throw new InvalidOperationException("The RABBITMQ_USER environment variable is required."),
            Password = configuration["RABBITMQ_PASSWORD"]
                ?? throw new InvalidOperationException("The RABBITMQ_PASSWORD environment variable is required."),
            DispatchConsumersAsync = true
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        DeclareQueues(channel);
        channel.BasicQos(0, 1, false);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.Received += async (_, delivery) =>
        {
            EmailNotificationRequest? notification = null;
            try
            {
                notification = JsonSerializer.Deserialize<EmailNotificationRequest>(delivery.Body.ToArray())
                    ?? throw new InvalidOperationException("The notification message is empty.");

                // Step 1: Record the notification as InProgress before attempting delivery.
                await notificationRepository.InsertAsync(
                    ToEmailNotification(notification, NotificationStatus.InProgress),
                    stoppingToken);

                // Step 2: Send the email, retrying transient failures through the resilience pipeline.
                try
                {
                    await retryPipeline.ExecuteAsync(
                        async (CancellationToken retryCancellationToken) =>
                            await emailSender.SendAsync(notification, retryCancellationToken),
                        stoppingToken);
                }
                catch (Exception exception)
                {
                    // Step 3: If delivery fails, update the existing notification record to Failed.
                    await notificationRepository.UpdateStatusAsync(
                        notification.TrackingId,
                        NotificationStatus.Failed,
                        stoppingToken);
                    logger.LogError(
                        exception,
                        "Email notification {TrackingId} failed after retries; sending it to the dead-letter queue.",
                        notification.TrackingId);
                    channel.BasicNack(delivery.DeliveryTag, multiple: false, requeue: false);
                    return;
                }

                // Step 4: Acknowledge the message only after the email was sent successfully.
                channel.BasicAck(delivery.DeliveryTag, multiple: false);
                logger.LogInformation($"Email sent to {notification.CustomerEmail}.");
          }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Email notification {TrackingId} failed after retries; sending it to the dead-letter queue.",
                    notification?.TrackingId);
                channel.BasicNack(delivery.DeliveryTag, multiple: false, requeue: false);
            }
        };

        channel.BasicConsume(
            NotificationQueueNames.EmailNotifications,
            autoAck: false,
            consumer);

        logger.LogInformation("Consuming email notifications from {Queue}.", NotificationQueueNames.EmailNotifications);
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private static EmailNotification ToEmailNotification(
        EmailNotificationRequest notification,
        NotificationStatus status) => new()
        {
            TrackingId = notification.TrackingId,
            BookingId = notification.BookingId,
            OperationName = notification.OperationName,
            Timestamp = notification.Timestamp,
            CustomerEmail = notification.CustomerEmail,
            CustomerName = notification.CustomerName,
            OrderAmount = notification.OrderAmount,
            Currency = notification.Currency,
            OrderSummary = notification.OrderSummary,
            Status = status
        };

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
