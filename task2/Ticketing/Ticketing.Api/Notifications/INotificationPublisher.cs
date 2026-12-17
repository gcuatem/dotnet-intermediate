using Ticketing.Notifications.Contracts;

namespace Ticketing.Api.Notifications;

public interface INotificationPublisher
{
    Task PublishAsync(EmailNotificationRequest notification, CancellationToken cancellationToken);
}
