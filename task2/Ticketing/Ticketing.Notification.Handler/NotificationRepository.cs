using Dapper;
using Microsoft.Data.SqlClient;
using Ticketing.Core.Model;

namespace Ticketing.Notification.Handler;

public interface INotificationRepository
{
    Task InsertAsync(EmailNotification notification, CancellationToken cancellationToken);
}

public sealed class NotificationRepository(IConfiguration configuration) : INotificationRepository
{
    private const string InsertSql = """
        INSERT INTO EmailNotifications
            (TrackingId, BookingId, OperationName, Timestamp, CustomerEmail, CustomerName,
             OrderAmount, Currency, OrderSummary, Status)
        VALUES
            (@TrackingId, @BookingId, @OperationName, @Timestamp, @CustomerEmail, @CustomerName,
             @OrderAmount, @Currency, @OrderSummary, @Status);
        """;

    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("The DefaultConnection connection string is missing.");

    public async Task InsertAsync(EmailNotification notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            InsertSql,
            notification,
            cancellationToken: cancellationToken));
    }
}
