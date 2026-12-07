using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Ticketing.Core.Model;

namespace Ticketing.Api.IntegrationTests;

public sealed class PessimisticTicketingApiFactory : TicketingApiFactory
{
    protected override string ConcurrencyStrategy => "Pessimistic";
}

public sealed class OptimisticTicketingApiFactory : TicketingApiFactory
{
    protected override string ConcurrencyStrategy => "Optimistic";
}

public sealed class PessimisticBookingConcurrencyTests(PessimisticTicketingApiFactory fixture)
    : BookingConcurrencyTestsBase<PessimisticTicketingApiFactory>(fixture),
        IClassFixture<PessimisticTicketingApiFactory>
{
    [Fact]
    public Task PostCart_WithPessimisticConcurrency_AllowsOnlyOneRequest()
        => AssertOnlyOneRequestSucceedsAsync();
}

public sealed class OptimisticBookingConcurrencyTests(OptimisticTicketingApiFactory fixture)
    : BookingConcurrencyTestsBase<OptimisticTicketingApiFactory>(fixture),
        IClassFixture<OptimisticTicketingApiFactory>
{
    [Fact]
    public Task PostCart_WithOptimisticConcurrency_AllowsOnlyOneRequest()
        => AssertOnlyOneRequestSucceedsAsync();
}

public abstract class BookingConcurrencyTestsBase<TFactory>(TFactory factory)
    where TFactory : TicketingApiFactory
{
    protected async Task AssertOnlyOneRequestSucceedsAsync()
    {
        using var client = factory.CreateClient();
        var testData = await CreateAvailableSeatAsync(client);
        var startGate = new ManualResetEventSlim(false);
        using var concurrencyGate = new SemaphoreSlim(100);

        var requests = Enumerable.Range(0, 1000)
            .Select(index => SendRequestAsync(client, testData, index, startGate, concurrencyGate))
            .ToArray();

        startGate.Set();
        var statuses = await Task.WhenAll(requests);

        statuses.Count(status => status == HttpStatusCode.Created).Should().Be(1);
        statuses.Count(status => status == HttpStatusCode.Conflict).Should().Be(999);
    }

    private static async Task<HttpStatusCode> SendRequestAsync(
        HttpClient client,
        BookingTestData testData,
        int index,
        ManualResetEventSlim startGate,
        SemaphoreSlim concurrencyGate)
    {
        await Task.Run(startGate.Wait);
        await concurrencyGate.WaitAsync();
        try
        {
            using var response = await client.PostAsJsonAsync(
                $"/orders/carts/concurrency-cart-{index}",
                new
                {
                    testData.UserId,
                    testData.EventId,
                    testData.SeatId,
                    testData.PriceId
                });

            return response.StatusCode;
        }
        finally
        {
            concurrencyGate.Release();
        }
    }

    private async Task<BookingTestData> CreateAvailableSeatAsync(HttpClient client)
    {
        var suffix = Guid.NewGuid().ToString("N");
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByNameAsync("client1");
        user.Should().NotBeNull();

        using var venueResponse = await client.PostAsJsonAsync("/venues", new
        {
            name = $"Concurrency Venue {suffix}",
            address = "Concurrency Test Street",
            sections = new[]
            {
                new
                {
                    name = "Concurrency Section",
                    seats = new[] { new { seatNumber = "1", seatRow = "A" } }
                }
            }
        });
        venueResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var venueJson = JsonDocument.Parse(await venueResponse.Content.ReadAsStringAsync());
        var venueId = venueJson.RootElement.GetProperty("venueId").GetString()!;
        var seatId = venueJson.RootElement.GetProperty("sections")[0]
            .GetProperty("seats")[0].GetProperty("seatId").GetString()!;

        using var eventResponse = await client.PostAsJsonAsync("/events", new
        {
            venueId,
            title = $"Concurrency Event {suffix}",
            description = "Concurrency test",
            eventDate = DateTime.UtcNow.AddDays(7),
            seats = new[] { new { seatId, name = "Standard", price = 100.00m } }
        });
        eventResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        using var eventJson = JsonDocument.Parse(await eventResponse.Content.ReadAsStringAsync());
        var eventId = eventJson.RootElement.GetProperty("eventId").GetString()!;

        using var availableResponse = await client.GetAsync($"/events/{eventId}/seats/available");
        availableResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var availableJson = JsonDocument.Parse(await availableResponse.Content.ReadAsStringAsync());
        var priceId = availableJson.RootElement[0].GetProperty("price")
            .GetProperty("priceId").GetGuid();

        return new BookingTestData(user!.Id, eventId, seatId, priceId);
    }

    private sealed record BookingTestData(string UserId, string EventId, string SeatId, Guid PriceId);
}
