using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

using Ticketing.Api.Notifications;
using Ticketing.Core.Repositories;

namespace Ticketing.Api.Controllers;

[Route("booking")]
[ApiController]
public sealed class BookingController : ControllerBase
{
    private readonly IBookingRepository _repository;
    private readonly IMemoryCache? _cache;
    private readonly INotificationService _notifications;

    public BookingController(
        IBookingRepository repository,
        INotificationService notifications,
        IMemoryCache? cache = null)
    {
        _repository = repository;
        _notifications = notifications;
        _cache = cache;
    }

    [HttpGet("/orders/carts/{bookingId}")]
    public async Task<IActionResult> Get(string bookingId, [FromQuery] string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest("UserId is required.");

        var booking = await _repository.GetByIdAsync(bookingId, userId);
        return booking is null ? NotFound() : Ok(booking);
    }

    [HttpPost("/orders/carts/{cart_id}")]
    public async Task<ActionResult<BookingStateResponse>> Create(
        [FromRoute(Name = "cart_id")] string cartId,
        [FromBody] AddBookingItemRequest request, CancellationToken cancellationToken)
    {
        var booking = await _repository.AddItemAsync(
            cartId, request.UserId, request.EventId, request.SeatId, request.PriceId);
        EventCache.InvalidateAll(_cache);
        var total = booking.Items.Sum(item => item.Price);
        await _notifications.TicketAddedToCheckoutAsync(booking.BookingId, total, cancellationToken);
        return Created($"/orders/carts/{booking.BookingId}",
            new BookingStateResponse(booking.BookingId, booking.Status.ToString(), total));
    }

    [HttpPost("{bookingId}")]
    public async Task<ActionResult<BookingStateResponse>> AddItem(
        string bookingId, [FromBody] AddBookingItemRequest request, CancellationToken cancellationToken)
    {
        var booking = await _repository.AddItemAsync(bookingId, request.UserId, request.EventId, request.SeatId, request.PriceId);
        EventCache.InvalidateAll(_cache);
        var total = booking.Items.Sum(item => item.Price);
        await _notifications.TicketAddedToCheckoutAsync(booking.BookingId, total, cancellationToken);
        return Ok(new BookingStateResponse(bookingId, booking.Status.ToString(), total));
    }

    [HttpDelete("/orders/{bookingId}/events/{eventId}/seats/{seatId}")]
    public async Task<IActionResult> RemoveItem(
        string bookingId, string eventId, string seatId, [FromQuery] string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest("UserId is required.");

        var removed = await _repository.RemoveItemAsync(bookingId, userId, eventId, seatId);
        var count = await _repository.CountItemsById(bookingId);
        if (count == 0)
        {
            await _repository.DeleteBookingAsync(bookingId);
        }
        return removed ? NoContent() : NotFound();
    }

    [HttpPut("/orders/carts/{cart_id}")]
    public async Task<ActionResult<PaymentReferenceResponse>> Book(
        [FromRoute(Name = "cart_id")] string cartId,
        [FromQuery] string userId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest("UserId is required.");

        var paymentId = await _repository.MarkBookedAsync(cartId, userId);
        EventCache.InvalidateAll(_cache);
        return Ok(new PaymentReferenceResponse(paymentId));
    }
}

/// <summary>Payload for adding an event seat to a client-generated booking.</summary>
public sealed record AddBookingItemRequest
{
    [System.ComponentModel.DataAnnotations.Required] public required string UserId { get; init; }
    [System.ComponentModel.DataAnnotations.Required] public required string EventId { get; init; }
    [System.ComponentModel.DataAnnotations.Required] public required string SeatId { get; init; }
    [System.ComponentModel.DataAnnotations.Required] public Guid PriceId { get; init; }
}
public sealed record BookingStateResponse(string BookingId, string Status, decimal TotalAmount);
public sealed record PaymentReferenceResponse(string PaymentId);
