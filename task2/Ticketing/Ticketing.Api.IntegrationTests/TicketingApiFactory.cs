using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;
using Ticketing.Api;
using Ticketing.Core.Data;

namespace Ticketing.Api.IntegrationTests;

public sealed class TicketingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlContainer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .WithPassword("Integration_Test1!")
        .Build();

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();
        _ = Server;

        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WebIdentityDbContext>();
        await dbContext.Database.MigrateAsync();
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
                ["ConnectionStrings:DefaultConnection"] = _sqlContainer.GetConnectionString()
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<WebIdentityDbContext>>();
            services.AddDbContext<WebIdentityDbContext>(options => options
                .UseSqlServer(_sqlContainer.GetConnectionString(), sql =>
                    sql.MigrationsAssembly("Ticketing.WebApp")));
        });
    }
}

[CollectionDefinition(CollectionName)]
public sealed class TicketingApiCollection : ICollectionFixture<TicketingApiFactory>
{
    public const string CollectionName = "Ticketing API integration tests";
}
