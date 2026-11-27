using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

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
}
