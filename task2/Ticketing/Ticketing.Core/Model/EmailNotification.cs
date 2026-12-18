using Ticketing.Core.Enums;

namespace Ticketing.Core.Model;

public sealed class EmailNotification
{
    public Guid TrackingId { get; set; }
    public string BookingId { get; set; } = string.Empty;
    public string OperationName { get; set; } = string.Empty;
    public DateTimeOffset Timestamp { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal OrderAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string OrderSummary { get; set; } = string.Empty;
    public NotificationStatus Status { get; set; }
}
