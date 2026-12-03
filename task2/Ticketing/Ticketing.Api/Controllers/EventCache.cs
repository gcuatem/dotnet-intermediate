using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Caching.Memory;

namespace Ticketing.Api.Controllers;

internal static class EventCache
{
    private static readonly ConditionalWeakTable<IMemoryCache, ConcurrentDictionary<string, byte>> TrackedKeys = new();

    internal static readonly MemoryCacheEntryOptions DefaultEntryOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
    };

    internal static string AvailableSeatsKey(string eventId) => $"events:{eventId}:available-seats";

    internal static string SectionSeatsKey(string eventId, string sectionId) =>
        $"events:{eventId}:sections:{sectionId}:seats";

    internal static void Track(IMemoryCache cache, string key)
    {
        TrackedKeys.GetOrCreateValue(cache).TryAdd(key, 0);
    }

    internal static void InvalidateAll(IMemoryCache? cache)
    {
        if (cache is null)
            return;

        cache.Remove("events");
        cache.Remove("Events");
        cache.Remove("events:all");

        if (TrackedKeys.TryGetValue(cache, out var keys))
        {
            foreach (var key in keys.Keys)
                cache.Remove(key);
            keys.Clear();
        }
    }
}
