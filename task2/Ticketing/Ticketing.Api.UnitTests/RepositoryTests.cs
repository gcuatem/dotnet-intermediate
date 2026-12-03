using System.Data;
using Moq;
using Ticketing.Core.Model;
using Ticketing.Core.Repositories;

namespace Ticketing.Api.UnitTests;

public sealed class RepositoryTests
{
    [Fact]
    public void VenueRepositoryConstructor_WhenConnectionMissing_ThrowsArgumentNullException()
    {
        // Arrange
        IDbConnection connection = null!;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new VenueRepository(connection));

        // Assert
        Assert.Equal("connection", exception.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task EventRepositoryGetById_WhenEventIdInvalid_ThrowsArgumentException(string eventId)
    {
        // Arrange
        var repository = new EventRepository(Mock.Of<IDbConnection>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => repository.GetByIdAsync(eventId));

        // Assert
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public async Task EventRepositoryGetById_WhenEventIdNull_ThrowsArgumentNullException()
    {
        // Arrange
        var repository = new EventRepository(Mock.Of<IDbConnection>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(() => repository.GetByIdAsync(null!));

        // Assert
        Assert.Equal("eventId", exception.ParamName);
    }

    [Fact]
    public void PaymentRepositoryConstructor_WhenConnectionMissing_ThrowsArgumentNullException()
    {
        // Arrange
        IDbConnection connection = null!;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new PaymentRepository(connection));

        // Assert
        Assert.Equal("connection", exception.ParamName);
    }

    [Fact]
    public async Task PaymentRepositoryCreate_WhenBookingIdMissing_ThrowsInvalidOperationException()
    {
        // Arrange
        var repository = new PaymentRepository(Mock.Of<IDbConnection>());
        var payment = new Payment { BookingId = string.Empty };

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => repository.CreateAsync(payment));

        // Assert
        Assert.Equal("A payment must belong to a booking.", exception.Message);
    }

    [Fact]
    public async Task BookingRepositoryGetItems_WhenBookingIdMissing_ThrowsArgumentException()
    {
        // Arrange
        var repository = new BookingRepository(Mock.Of<IDbConnection>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => repository.GetItemsByBookingIdAsync(""));

        // Assert
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public async Task BookingRepositoryAddItem_WhenPriceIdMissing_ThrowsArgumentException()
    {
        // Arrange
        var repository = new BookingRepository(Mock.Of<IDbConnection>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            repository.AddItemAsync("booking-1", "user-1", "event-1", "seat-1", Guid.Empty));

        // Assert
        Assert.Equal("priceId", exception.ParamName);
    }
}
