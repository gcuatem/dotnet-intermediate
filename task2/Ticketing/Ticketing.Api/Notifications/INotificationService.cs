namespace Ticketing.Api.Notifications;

public interface INotificationService
{
    Task TicketAddedToCheckoutAsync(string bookingId, decimal orderAmount, CancellationToken cancellationToken);
    Task TicketSuccessfullyCheckedOutAsync(string bookingId, decimal orderAmount, string currency, CancellationToken cancellationToken);
}
