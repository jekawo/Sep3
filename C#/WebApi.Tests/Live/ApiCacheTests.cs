using Tagalong.Client.Services;
using Tagalong.Contracts;

namespace WebApi.Tests.Live;

/// <summary>Tests for ApiCache.</summary>
public class ApiCacheTests
{
    private readonly ApiCache cache = new();

    // Fills the key and returns how many times the fetch ran in total for it.
    private static async Task<int> Load(ApiCache cache, string key, int[] counter)
    {
        await cache.GetOrAddAsync(key, () =>
        {
            counter[0]++;
            return Task.FromResult(counter[0]);
        });

        return counter[0];
    }

    [Fact]
    public async Task GetOrAdd_FetchesOnce_AndReturnsTheCachedValueAfter()
    {
        var calls = 0;

        var first = await cache.GetOrAddAsync("k", () => Task.FromResult(++calls));
        var second = await cache.GetOrAddAsync("k", () => Task.FromResult(++calls));

        Assert.Equal(1, first);
        Assert.Equal(1, second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GetOrAdd_ForDifferentKeys_FetchesEach()
    {
        var calls = 0;

        await cache.GetOrAddAsync("a", () => Task.FromResult(++calls));
        await cache.GetOrAddAsync("b", () => Task.FromResult(++calls));

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task GetOrAdd_ForTheSameKeyAtTheSameTime_SharesOneRequest()
    {
        var calls = 0;
        var release = new TaskCompletionSource<int>();

        Task<int> Fetch()
        {
            calls++;
            return release.Task;
        }

        var first = cache.GetOrAddAsync("k", Fetch);
        var second = cache.GetOrAddAsync("k", Fetch);
        release.SetResult(42);

        Assert.Equal(42, await first);
        Assert.Equal(42, await second);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GetOrAdd_AFailedFetch_IsNotCached()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cache.GetOrAddAsync<int>("k", () => Task.FromException<int>(new InvalidOperationException())));

        var value = await cache.GetOrAddAsync("k", () => Task.FromResult(7));

        Assert.Equal(7, value);
    }

    [Fact]
    public async Task Invalidate_DropsOnlyTheScopeOfThatTrip()
    {
        var activities = new[] { 0 };
        var expenses = new[] { 0 };
        var otherTrip = new[] { 0 };
        var key = (long trip, LiveScope scope) => ApiCache.Key(trip, scope);
        await Load(cache, key(1, LiveScope.Activities), activities);
        await Load(cache, key(1, LiveScope.Expenses), expenses);
        await Load(cache, key(2, LiveScope.Activities), otherTrip);

        cache.Invalidate(1, LiveScope.Activities);

        Assert.Equal(2, await Load(cache, key(1, LiveScope.Activities), activities));
        Assert.Equal(1, await Load(cache, key(1, LiveScope.Expenses), expenses));
        Assert.Equal(1, await Load(cache, key(2, LiveScope.Activities), otherTrip));
    }

    [Fact]
    public async Task Invalidate_TripScope_DropsEverythingAboutTheTripAndTheTripList()
    {
        var list = new[] { 0 };
        var activities = new[] { 0 };
        var contacts = new[] { 0 };
        var otherTrip = new[] { 0 };
        await Load(cache, ApiCache.TripListKey, list);
        await Load(cache, ApiCache.Key(1, LiveScope.Activities), activities);
        await Load(cache, ApiCache.Key(1, LiveScope.Contacts), contacts);
        await Load(cache, ApiCache.Key(2, LiveScope.Activities), otherTrip);

        cache.Invalidate(1, LiveScope.Trip);

        Assert.Equal(2, await Load(cache, ApiCache.TripListKey, list));
        Assert.Equal(2, await Load(cache, ApiCache.Key(1, LiveScope.Activities), activities));
        Assert.Equal(2, await Load(cache, ApiCache.Key(1, LiveScope.Contacts), contacts));
        Assert.Equal(1, await Load(cache, ApiCache.Key(2, LiveScope.Activities), otherTrip));
    }

    [Fact]
    public async Task Invalidate_ASimilarTripId_DoesNotDropTheOtherTrip()
    {
        var trip1 = new[] { 0 };
        var trip12 = new[] { 0 };
        await Load(cache, ApiCache.Key(1, LiveScope.Trip), trip1);
        await Load(cache, ApiCache.Key(12, LiveScope.Trip), trip12);

        cache.Invalidate(1, LiveScope.Trip);

        Assert.Equal(1, await Load(cache, ApiCache.Key(12, LiveScope.Trip), trip12));
    }

    [Fact]
    public async Task Invalidate_AScopeTheClientDoesNotKnow_ClearsEverything()
    {
        var a = new[] { 0 };
        var b = new[] { 0 };
        await Load(cache, ApiCache.Key(1, LiveScope.Activities), a);
        await Load(cache, ApiCache.Key(2, LiveScope.Budget), b);

        cache.Invalidate(1, (LiveScope)999);

        Assert.Equal(2, await Load(cache, ApiCache.Key(1, LiveScope.Activities), a));
        Assert.Equal(2, await Load(cache, ApiCache.Key(2, LiveScope.Budget), b));
    }

    [Fact]
    public async Task InvalidateTrips_DropsOnlyTheTripList()
    {
        var list = new[] { 0 };
        var activities = new[] { 0 };
        await Load(cache, ApiCache.TripListKey, list);
        await Load(cache, ApiCache.Key(1, LiveScope.Activities), activities);

        cache.InvalidateTrips();

        Assert.Equal(2, await Load(cache, ApiCache.TripListKey, list));
        Assert.Equal(1, await Load(cache, ApiCache.Key(1, LiveScope.Activities), activities));
    }

    [Fact]
    public async Task InvalidateAll_DropsTheTripAndTheTripListButNotOtherTrips()
    {
        var list = new[] { 0 };
        var mine = new[] { 0 };
        var other = new[] { 0 };
        await Load(cache, ApiCache.TripListKey, list);
        await Load(cache, ApiCache.Key(1, LiveScope.Expenses), mine);
        await Load(cache, ApiCache.Key(2, LiveScope.Expenses), other);

        cache.InvalidateAll(1);

        Assert.Equal(2, await Load(cache, ApiCache.TripListKey, list));
        Assert.Equal(2, await Load(cache, ApiCache.Key(1, LiveScope.Expenses), mine));
        Assert.Equal(1, await Load(cache, ApiCache.Key(2, LiveScope.Expenses), other));
    }

    [Fact]
    public async Task Clear_DropsEverything()
    {
        var a = new[] { 0 };
        await Load(cache, "a", a);

        cache.Clear();

        Assert.Equal(2, await Load(cache, "a", a));
    }

    [Fact]
    public async Task AFetchStartedBeforeAnInvalidation_DoesNotRefillTheCache()
    {
        var release = new TaskCompletionSource<int>();
        var key = ApiCache.Key(1, LiveScope.Activities);
        var inFlight = cache.GetOrAddAsync(key, () => release.Task);

        cache.Invalidate(1, LiveScope.Activities);
        release.SetResult(1);
        await inFlight;

        var calls = 0;
        await cache.GetOrAddAsync(key, () => Task.FromResult(++calls));

        Assert.Equal(1, calls);
    }
}
