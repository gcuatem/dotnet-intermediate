using Microsoft.AspNetCore.Mvc;
using Moq;
using Ticketing.Api.Notifications;
using Ticketing.Api.Controllers;
using Ticketing.Core.Enums;
using Ticketing.Core.Model;
using Ticketing.Core.Repositories;

namespace Ticketing.Api.UnitTests;

public sealed class ApiEndpointTests
{
    [Fact]
    public async Task VenuesGet_ReturnsOkWithVenues()
    {
        // Arrange
        var venues = new[] { new Venue { VenueId = "venue-1", Name = "Arena" } };
        var repository = new Mock<IVenueRepository>();
        repository.Setup(r => r.GetAllAsync()).ReturnsAsync(venues);
        var controller = new VenuesController(repository.Object);

        // Act
        var result = await controller.Get(CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(venues, ok.Value);
        repository.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task VenuesGetSections_WhenVenueMissing_ReturnsNotFound()
    {
        // Arrange
        var repository = new Mock<IVenueRepository>();
        repository.Setup(r => r.GetByIdAsync("missing")).ReturnsAsync((Venue?)null);
        var controller = new VenuesController(repository.Object);

        // Act
        var result = await controller.GetSections("missing", CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task EventsCreate_ReturnsCreatedAndMapsResponse()
    {
        // Arrange
        var repository = new Mock<IEventRepository>();
        repository.Setup(r => r.AddAsync(It.IsAny<Event>())).ReturnsAsync(1);
        var controller = new EventsController(repository.Object);
        var request = new CreateEventRequest
        {
            VenueId = "venue-1",
            Title = "Concert",
            Description = "Live show",
            EventDate = DateTime.UtcNow.AddDays(1),
            Seats = new[] { new CreateEventSeatRequest { SeatId = "seat-1", Name = "VIP", Price = 100m } }
        };

        // Act
        var result = await controller.Create(request, CancellationToken.None);

        // Assert
        var created = Assert.IsType<CreatedResult>(result.Result);
        var response = Assert.IsType<CreateEventResponse>(created.Value);
        Assert.Equal(request.Title, response.Title);
        Assert.NotEmpty(response.EventId);
        repository.Verify(r => r.AddAsync(It.Is<Event>(e => e.VenueId == "venue-1" && e.EventSeats.Count == 1)), Times.Once);
    }

    [Fact]
    public async Task EventsGetAvailableSeats_WhenEventMissing_ReturnsNotFound()
    {
        // Arrange
        var repository = new Mock<IEventRepository>();
        repository.Setup(r => r.GetByIdAsync("missing")).ReturnsAsync((Event?)null);
        var controller = new EventsController(repository.Object);

        // Act
        var result = await controller.GetAvailableSeats("missing", CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task BookingGet_WhenUserIdMissing_ReturnsBadRequest()
    {
        // Arrange
        var repository = new Mock<IBookingRepository>();
        var controller = new BookingController(repository.Object, Mock.Of<INotificationService>());

        // Act
        var result = await controller.Get("cart-1", "", CancellationToken.None);

        // Assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("UserId is required.", badRequest.Value);
        repository.Verify(r => r.GetByIdAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task BookingRemove_WhenFound_ReturnsNoContent()
    {
        // Arrange
        var repository = new Mock<IBookingRepository>();
        repository.Setup(r => r.RemoveItemAsync("cart-1", "user-1", "event-1", "seat-1")).ReturnsAsync(true);
        var controller = new BookingController(repository.Object, Mock.Of<INotificationService>());

        // Act
        var result = await controller.RemoveItem("cart-1", "event-1", "seat-1", "user-1", CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task BookingAddItem_PublishesCheckoutNotification()
    {
        var priceId = Guid.NewGuid();
        var booking = new Booking
        {
            BookingId = "cart-1",
            UserId = "user-1",
            Items = [new BookingItem { Price = 75m }]
        };
        var repository = new Mock<IBookingRepository>();
        repository.Setup(r => r.AddItemAsync("cart-1", "user-1", "event-1", "seat-1", priceId))
            .ReturnsAsync(booking);
        var notifications = new Mock<INotificationService>();
        var controller = new BookingController(repository.Object, notifications.Object);

        await controller.AddItem(
            "cart-1",
            new AddBookingItemRequest
            {
                UserId = "user-1",
                EventId = "event-1",
                SeatId = "seat-1",
                PriceId = priceId
            },
            CancellationToken.None);

        notifications.Verify(
            service => service.TicketAddedToCheckoutAsync("cart-1", 75m, CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task PaymentsCreate_WhenBookingMissing_ReturnsNotFound()
    {
        // Arrange
        var paymentRepository = new Mock<IPaymentRepository>();
        var bookingRepository = new Mock<IBookingRepository>();
        bookingRepository.Setup(r => r.GetByIdAsync("booking-1", "user-1")).ReturnsAsync((Booking?)null);
        var controller = new PaymentsController(
            paymentRepository.Object,
            bookingRepository.Object,
            Mock.Of<INotificationService>());
        var request = new CreatePaymentRequest { UserId = "user-1", BookingId = "booking-1", Currency = "USD" };

        // Act
        var result = await controller.Create(request, CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task PaymentsComplete_WhenPaymentMissing_ReturnsNotFound()
    {
        // Arrange
        var paymentRepository = new Mock<IPaymentRepository>();
        paymentRepository.Setup(r => r.GetByIdAsync("missing")).ReturnsAsync((Payment?)null);
        var controller = new PaymentsController(
            paymentRepository.Object,
            Mock.Of<IBookingRepository>(),
            Mock.Of<INotificationService>());

        // Act
        var result = await controller.Complete("missing", CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task PaymentsComplete_WhenOperationSucceeds_ReturnsOk()
    {
        // Arrange
        var payment = new Payment { PaymentId = "payment-1", BookingId = "booking-1", Amount = 75m, Currency = "USD", Status = PaymentStatus.Success };
        var paymentRepository = new Mock<IPaymentRepository>();
        var notifications = new Mock<INotificationService>();
        paymentRepository.Setup(r => r.GetByIdAsync("payment-1")).ReturnsAsync(payment);
        paymentRepository.Setup(r => r.CompleteAsync("payment-1")).ReturnsAsync(true);
        var controller = new PaymentsController(
            paymentRepository.Object,
            Mock.Of<IBookingRepository>(),
            notifications.Object);

        // Act
        var result = await controller.Complete("payment-1", CancellationToken.None);

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PaymentResponse>(ok.Value);
        Assert.Equal(PaymentStatus.Success, response.Status);
        notifications.Verify(
            service => service.TicketSuccessfullyCheckedOutAsync("booking-1", 75m, "USD", CancellationToken.None),
            Times.Once);
    }
}
