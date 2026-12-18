using Ticketing.Notifications.Contracts;

namespace Ticketing.Notification.Handler;

public interface INotificationEmailSender
{
    Task SendAsync(EmailNotificationRequest notification, CancellationToken cancellationToken);
}
