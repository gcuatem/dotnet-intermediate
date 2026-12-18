namespace Ticketing.Notifications.Contracts;

public sealed record EmailNotificationRequest(
    Guid TrackingId,
    string BookingId,
    string OperationName,
    DateTimeOffset Timestamp,
    string CustomerEmail,
    string CustomerName,
    decimal OrderAmount,
    string Currency,
    string OrderSummary);

public static class NotificationOperationNames
{
    public const string TicketAddedToCheckout = "TicketAddedToCheckout";
    public const string TicketSuccessfullyCheckedOut = "TicketSuccessfullyCheckedOut";
}

public static class NotificationQueueNames
{
    public const string EmailNotifications = "email-notifications";
    public const string DeadLetter = "email-notifications.dead-letter";
}
