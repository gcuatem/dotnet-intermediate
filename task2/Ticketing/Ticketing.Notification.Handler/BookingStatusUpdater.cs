using Dapper;
using Microsoft.Data.SqlClient;
using Ticketing.Core.Enums;

namespace Ticketing.Notification.Handler;

public interface IBookingStatusUpdater
{
    Task MarkInProgressAsync(string bookingId, CancellationToken cancellationToken);
}

public sealed class BookingStatusUpdater(IConfiguration configuration) : IBookingStatusUpdater
{
    private const string MarkInProgressSql = """
        UPDATE Bookings
        SET Status = @InProgress
        WHERE BookingId = @BookingId
          AND Status = @Pending;
        """;

    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");

    public async Task MarkInProgressAsync(string bookingId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bookingId);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            MarkInProgressSql,
            new
            {
                BookingId = bookingId,
                Pending = BookingStatus.Pending,
                InProgress = BookingStatus.InProgress
            },
            cancellationToken: cancellationToken));
    }
}