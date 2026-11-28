using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ticketing.Core.Data;
using Ticketing.Core.Model;

namespace Ticketing.Api.IntegrationTests;

[Collection(TicketingApiCollection.CollectionName)]
public sealed class TicketingApiTests(TicketingApiFactory factory)
{
    [Fact]
    public async Task GetVenues_WhenDatabaseIsEmpty_ReturnsOk()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/venues");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CreateVenue_WithSectionsAndSeats_ReturnsCreated()
    {
        // Arrange
        var client = factory.CreateClient();
        var suffix = Guid.NewGuid().ToString("N");
        var request = new
        {
            name = $"Arena {suffix}",
            address = "123 Test Street",
            sections = new[]
            {
                new
                {
                    name = "Section A",
                    seats = new[]
                    {
                        new { seatNumber = "1", seatRow = "A" },
                        new { seatNumber = "2", seatRow = "A" }
                    }
                }
            }
        };

        // Act
        var response = await client.PostAsJsonAsync("/venues", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var content = await response.Content.ReadFromJsonAsync<CreateVenueResponse>();
        content.Should().NotBeNull();
        content!.VenueId.Should().NotBeNullOrWhiteSpace();
        content.Name.Should().Be(request.name);
        content.Sections.Should().ContainSingle();

        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().Be($"/venues/{content.VenueId}");
    }

    [Fact]
    public async Task GetVenueSections_WhenVenueDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/venues/missing/sections");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreatePayment_WhenBookingDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var client = factory.CreateClient();
        var request = new
        {
            userId = "missing-user",
            bookingId = "missing-booking",
            currency = "USD",
            gatewayReference = "test-gateway"
        };

        // Act
        var response = await client.PostAsJsonAsync("/payments", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ReleaseSeat_WhenRemovedFromCart_MakesSeatAvailableAgain()
    {
        // Arrange
        var client = factory.CreateClient();
        var suffix = Guid.NewGuid().ToString("N");
        var venueResponse = await client.PostAsJsonAsync("/venues", new
        {
            name = $"Cart Arena {suffix}",
            address = "456 Cart Street",
            sections = new[]
            {
                new
                {
                    name = "Cart Section",
                    seats = new[] { new { seatNumber = "1", seatRow = "C" } }
                }
            }
        });
        venueResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var venue = await venueResponse.Content.ReadFromJsonAsync<CreateVenueResponse>();
        venue.Should().NotBeNull();
        var seat = venue!.Sections.Single().Seats.Single();

        var eventResponse = await client.PostAsJsonAsync("/events", new
        {
            venueId = venue.VenueId,
            title = $"Cart Event {suffix}",
            description = "Seat release integration test",
            eventDate = DateTime.UtcNow.AddDays(7),
            seats = new[]
            {
                new { seatId = seat.SeatId, name = "Standard", price = 100.00m }
            }
        });
        eventResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var eventCreated = await eventResponse.Content.ReadFromJsonAsync<CreateEventResponse>();
        eventCreated.Should().NotBeNull();

        var availableBefore = await client.GetFromJsonAsync<IReadOnlyList<AvailableSeatResponse>>
            ($"/events/{eventCreated!.EventId}/seats/available");
        availableBefore.Should().ContainSingle();
        var eventSeat = availableBefore!.Single();

        var cartId = $"cart-{suffix}";
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var seededClient = await userManager.FindByNameAsync("client1");
        seededClient.Should().NotBeNull("IdentitySeeder should create the client1 customer");
        var userId = seededClient!.Id;
        var dbContext = scope.ServiceProvider.GetRequiredService<WebIdentityDbContext>();
        (await dbContext.Users.AnyAsync(user => user.Id == userId)).Should().BeTrue();
        var addRequest = new
        {
            userId,
            eventId = eventCreated.EventId,
            seatId = seat.SeatId,
            priceId = eventSeat.Price.PriceId
        };

        // Act: add the seat to the cart
        var addResponse = await client.PostAsJsonAsync($"/orders/carts/{cartId}", addRequest);

        // Assert it is locked and present in the cart
        var addFailureBody = await addResponse.Content.ReadAsStringAsync();
        addResponse.StatusCode.Should().Be(HttpStatusCode.Created, addFailureBody);

        var availableWhileLocked = await client.GetFromJsonAsync<IReadOnlyList<AvailableSeatResponse>>
            ($"/events/{eventCreated.EventId}/seats/available");
        availableWhileLocked.Should().NotContain(s => s.SeatId == seat.SeatId);

        var cartWhileLocked = await client.GetFromJsonAsync<CartResponse>
            ($"/orders/carts/{cartId}?userId={Uri.EscapeDataString(userId)}");
        cartWhileLocked.Should().NotBeNull();
        cartWhileLocked!.Items.Should().ContainSingle();

        // Act: cancel/remove the seat from the cart
        var releaseResponse = await client.DeleteAsync
            ($"/booking/{cartId}/events/{eventCreated.EventId}/seats/{seat.SeatId}?userId={Uri.EscapeDataString(userId)}");

        // Assert the cart no longer contains it and it is available again
        releaseResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var cartAfterRelease = await client.GetFromJsonAsync<CartResponse>
            ($"/orders/carts/{cartId}?userId={Uri.EscapeDataString(userId)}");
        cartAfterRelease.Should().NotBeNull();
        cartAfterRelease!.Items.Should().BeEmpty();

        var availableAfterRelease = await client.GetFromJsonAsync<IReadOnlyList<AvailableSeatResponse>>
            ($"/events/{eventCreated.EventId}/seats/available");
        availableAfterRelease.Should().Contain(s => s.SeatId == seat.SeatId);
    }

    private sealed record CreateVenueResponse(
        string VenueId,
        string Name,
        string Address,
        IReadOnlyList<CreateSectionResponse> Sections);

    private sealed record CreateSectionResponse(
        string SectionId,
        string Name,
        IReadOnlyList<CreateSeatResponse> Seats);

    private sealed record CreateSeatResponse(
        string SeatId,
        string SeatNumber,
        string SeatRow);

    private sealed record CreateEventResponse(
        string EventId,
        string VenueId,
        string Title,
        string Description,
        DateTime EventDate);

    private sealed record AvailableSeatResponse(
        string SectionId,
        string SectionName,
        string SeatRow,
        string SeatNumber,
        string SeatId,
        string Status,
        AvailableSeatPriceResponse Price);

    private sealed record AvailableSeatPriceResponse(Guid PriceId, string Name);

    private sealed record CartResponse(
        string BookingId,
        string UserId,
        string Status,
        IReadOnlyList<CartItemResponse> Items);

    private sealed record CartItemResponse(string ItemId, string EventSeatId, decimal Price);
}
