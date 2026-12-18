using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using System.Data;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;
using Ticket.WebApp.Data;
using Ticketing.Api;
using Ticketing.Api.Notifications;
using Ticketing.Core.Data;

namespace Ticketing.Api.IntegrationTests;

public sealed class TicketingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Integration_Test1!")
        .Build();

    private string TicketingConnectionString => new SqlConnectionStringBuilder(_sqlContainer.GetConnectionString())
    {
        InitialCatalog = "TicketingDb",
        TrustServerCertificate = true
    }.ConnectionString;

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebIdentityDbContext>();
        await dbContext.Database.MigrateAsync();
        await IdentitySeeder.SeedAsync(scope.ServiceProvider);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlContainer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TicketingConnectionString
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<INotificationService>();
            services.AddScoped<INotificationService>(_ => new TestNotificationService());

            services.RemoveAll<DbContextOptions<WebIdentityDbContext>>();
            services.AddDbContext<WebIdentityDbContext>(options => options
                .UseSqlServer(TicketingConnectionString, sql =>
                    sql.MigrationsAssembly("Ticketing.WebApp")));

            services.RemoveAll<IDbConnection>();
            services.AddScoped<IDbConnection>(_ =>
            {
                var connection = new SqlConnection(TicketingConnectionString);
                connection.Open();
                return connection;
            });
        });
    }

    private sealed class TestNotificationService : INotificationService
    {
        public Task TicketAddedToCheckoutAsync(string bookingId, decimal orderAmount, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task TicketSuccessfullyCheckedOutAsync(
            string bookingId,
            decimal orderAmount,
            string currency,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}

[CollectionDefinition(CollectionName)]
public sealed class TicketingApiCollection : ICollectionFixture<TicketingApiFactory>
{
    public const string CollectionName = "Ticketing API integration tests";
}
