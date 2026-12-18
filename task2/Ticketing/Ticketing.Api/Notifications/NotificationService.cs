using Microsoft.EntityFrameworkCore;
using Ticketing.Core.Data;
using Ticketing.Notifications.Contracts;

namespace Ticketing.Api.Notifications;

public sealed class NotificationService(
    WebIdentityDbContext dbContext,
    INotificationPublisher publisher) : INotificationService
{
    public Task TicketAddedToCheckoutAsync(
        string bookingId,
        decimal orderAmount,
        CancellationToken cancellationToken) =>
        PublishAsync(bookingId, NotificationOperationNames.TicketAddedToCheckout, orderAmount, "USD", cancellationToken);

    public Task TicketSuccessfullyCheckedOutAsync(
        string bookingId,
        decimal orderAmount,
        string currency,
        CancellationToken cancellationToken) =>
        PublishAsync(bookingId, NotificationOperationNames.TicketSuccessfullyCheckedOut, orderAmount, currency, cancellationToken);

    private async Task PublishAsync(
        string bookingId,
        string operationName,
        decimal orderAmount,
        string currency,
        CancellationToken cancellationToken)
    {
        var customer = await (
            from booking in dbContext.Bookings.AsNoTracking()
            join user in dbContext.Users.AsNoTracking()
                on booking.UserId equals user.Id
            where booking.BookingId == bookingId
            select new
            {
                user.Email,
                user.FirstName,
                user.LastName
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (customer is null || string.IsNullOrWhiteSpace(customer.Email))
        {
            throw new InvalidOperationException($"Booking '{bookingId}' does not have a customer email address.");
        }

        var tickets = await dbContext.BookingItems
            .AsNoTracking()
            .Where(item => item.BookingId == bookingId)
            .Select(item => new
            {
                EventTitle = item.EventSeat.Event.Title,
                SeatNumber = item.EventSeat.Seat.SeatNumber,
                PriceName = item.EventSeat.Price.Name
            })
            .ToListAsync(cancellationToken);

        var customerName = string.Join(" ", new[] { customer.FirstName, customer.LastName }
            .Where(name => !string.IsNullOrWhiteSpace(name)));
        var orderSummary = tickets.Count == 0
            ? $"Booking {bookingId}"
            : string.Join("; ", tickets.Select(ticket =>
                $"{ticket.EventTitle} - seat {ticket.SeatNumber} ({ticket.PriceName})"));

        await publisher.PublishAsync(
            new EmailNotificationRequest(
                Guid.NewGuid(),
                bookingId,
                operationName,
                DateTimeOffset.UtcNow,
                customer.Email,
                customerName,
                orderAmount,
                currency,
                orderSummary),
            cancellationToken);
    }
}
